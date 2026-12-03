using System.Management;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Health;

public enum HealthState
{
    Unknown,
    Good,
    Warning,
    Bad,
}

/// <summary>SMART- und Zuverlässigkeitswerte eines physischen Laufwerks.</summary>
public sealed record DriveHealth
{
    public HealthState State { get; init; }
    public int? Temperature { get; init; }
    public int? TemperatureMax { get; init; }
    public long? PowerOnHours { get; init; }
    /// <summary>Verschleiß in Prozent (SSD, 0 = neu).</summary>
    public int? Wear { get; init; }
    public long? ReadErrors { get; init; }
    public long? ReadErrorsUncorrected { get; init; }
    public long? WriteErrorsUncorrected { get; init; }
    public long? StartStopCycles { get; init; }
    public int? SpindleRpm { get; init; }
    /// <summary>Laufwerk meldet selbst einen bevorstehenden Ausfall (SMART).</summary>
    public bool PredictFailure { get; init; }
    public List<string> Notes { get; init; } = new();

    /// <summary>SMART-Attribute (SATA/ATA), leer bei NVMe oder wenn nicht lesbar.</summary>
    public List<SmartAttribute> Attributes { get; init; } = new();

    /// <summary>Werte aus dem NVMe-Health-Protokoll.</summary>
    public List<SmartValue> NvmeValues { get; init; } = new();

    /// <summary>Geschrieben insgesamt (Bytes), wenn bekannt.</summary>
    public long? BytesWritten { get; init; }

    public long? PowerCycles { get; init; }

    public long? Reallocated { get; init; }

    public long? Pending { get; init; }

    public long? UnsafeShutdowns { get; init; }

    /// <summary>Seriennummer (für den Verlauf je Platte), leer wenn unbekannt.</summary>
    public string Serial { get; init; } = "";

    /// <summary>ATA 198: nicht korrigierbare Sektoren.</summary>
    public long? Uncorrectable { get; init; }

    /// <summary>NVMe: Medien- und Integritätsfehler.</summary>
    public long? MediaErrors { get; init; }

    /// <summary>NVMe: Minuten über der Warn- bzw. kritischen Temperatur (zählt die SSD selbst, über ihr ganzes Leben).</summary>
    public long? WarnTempMinutes { get; init; }

    public long? CritTempMinutes { get; init; }

    public bool HasDetails => Attributes.Count > 0 || NvmeValues.Count > 0;

    public string Summary => State switch
    {
        HealthState.Good => L.T("Gesund", "Healthy"),
        HealthState.Warning => L.T("Auffällig", "Needs attention"),
        HealthState.Bad => L.T("Kritisch: erst Daten sichern", "Critical: back up first"),
        _ => L.T("Keine SMART-Werte", "No SMART data"),
    };

    /// <summary>Vor dem Defragmentieren warnen: viel Schreiben auf einem angeschlagenen Laufwerk ist riskant.</summary>
    public bool WarnBeforeWriting => State is HealthState.Warning or HealthState.Bad;
}

/// <summary>Liest den Zustand über die Speicherverwaltung von Windows (MSFT_PhysicalDisk, Zuverlässigkeitszähler, SMART-Vorhersage).</summary>
public static class HealthProbe
{
    public static DriveHealth Query(int diskNumber)
    {
        if (diskNumber < 0) return new DriveHealth();
        var notes = new List<string>();
        var state = HealthState.Unknown;
        int? temp = null, tempMax = null, wear = null, rpm = null;
        long? hours = null, readErr = null, readUnc = null, writeUnc = null, cycles = null;
        bool predict = false;
        string serial = "";
        try
        {
            var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
            scope.Connect();
            using var disks = new ManagementObjectSearcher(scope, new ObjectQuery($"SELECT * FROM MSFT_PhysicalDisk WHERE DeviceId = '{diskNumber}'"));
            disks.Options.Timeout = TimeSpan.FromSeconds(10);
            foreach (ManagementObject disk in disks.Get())
            {
                using (disk)
                {
                    state = Convert.ToInt32(disk["HealthStatus"] ?? 5) switch
                    {
                        0 => HealthState.Good,
                        1 => HealthState.Warning,
                        2 => HealthState.Bad,
                        _ => HealthState.Unknown,
                    };
                    if (disk["SpindleSpeed"] is uint s && s is > 0 and < 100000) rpm = (int)s;
                    try { serial = (disk["SerialNumber"] as string ?? "").Trim(); } catch { }
                    try
                    {
                        foreach (ManagementObject rc in disk.GetRelated("MSFT_StorageReliabilityCounter"))
                        {
                            using (rc)
                            {
                                temp = Int(rc["Temperature"]);
                                tempMax = Int(rc["TemperatureMax"]);
                                wear = Int(rc["Wear"]);
                                hours = Long(rc["PowerOnHours"]);
                                readErr = Long(rc["ReadErrorsTotal"]);
                                readUnc = Long(rc["ReadErrorsUncorrected"]);
                                writeUnc = Long(rc["WriteErrorsUncorrected"]);
                                cycles = Long(rc["StartStopCycleCount"]);
                            }
                        }
                    }
                    catch
                    {
                        // Zähler brauchen Administratorrechte und werden nicht von jedem Treiber geliefert
                    }
                }
            }
        }
        catch
        {
            // Speicherverwaltung nicht verfügbar (z. B. USB-Gehäuse ohne Durchreichung)
        }

        try
        {
            predict = SmartReader.PredictFailure(diskNumber) == true;
        }
        catch
        {
            // ohne SMART-Vorhersage
        }

        // Bewertung aus den Zählern verschärfen
        if (predict)
        {
            state = HealthState.Bad;
            notes.Add(L.T("Das Laufwerk sagt selbst einen Ausfall voraus (SMART).", "The drive itself predicts a failure (SMART)."));
        }
        if (readUnc is > 0 || writeUnc is > 0)
        {
            state = Worse(state, HealthState.Warning);
            notes.Add(L.T($"Nicht korrigierbare Fehler: {readUnc ?? 0} beim Lesen, {writeUnc ?? 0} beim Schreiben.", $"Uncorrectable errors: {readUnc ?? 0} reading, {writeUnc ?? 0} writing."));
        }
        // Direkt von der Platte: ATA-Attribute oder NVMe-Health-Protokoll (genauer als die Windows-Zähler)
        var attrs = new List<SmartAttribute>();
        var nvme = new List<SmartValue>();
        long? written = null, cyclesPower = null, realloc = null, pending = null, unsafeShut = null, uncorrectable = null;
        long? media = null, warnMin = null, critMin = null;
        try
        {
            var log = SmartReader.ReadNvmeLog(diskNumber);
            if (log != null)
            {
                (media, warnMin, critMin) = SmartReader.NvmeCounters(log);
                nvme = SmartReader.ParseNvme(log, out var nt, out var nh, out var nu, out var ns);
                temp ??= nt;
                hours ??= nh;
                wear ??= nu;
                state = Worse(state, ns);
                if (state == HealthState.Unknown) state = ns;
                written = SmartReader.NvmeWritten(log);
                cyclesPower = ParseNum(nvme, L.T("Einschaltvorgänge", "Power cycles"));
                unsafeShut = ParseNum(nvme, L.T("Unsichere Abschaltungen", "Unsafe shutdowns"));
            }
            else
            {
                attrs = SmartReader.ReadAta(diskNumber);
            }
        }
        catch
        {
            // ohne Detailwerte
        }
        if (attrs.Count > 0)
        {
            long? Raw(int id) => attrs.FirstOrDefault(a => a.Id == id)?.Raw;
            temp ??= Raw(194) is { } t194 ? (int)(t194 & 0xFF) : Raw(190) is { } t190 ? (int)(t190 & 0xFF) : null;
            hours ??= Raw(9) is { } h9 ? h9 & 0xFFFFFFFF : null;
            cyclesPower = Raw(12);
            realloc = Raw(5);
            pending = Raw(197);
            uncorrectable = Raw(198) is { } u198 ? u198 & 0xFFFFFFFF : null;
            if (realloc is { } r5) realloc = r5 & 0xFFFFFFFF;
            if (pending is { } p197) pending = p197 & 0xFFFFFFFF;
            // 241: viele Hersteller zählen Sektoren, SanDisk/WD/Kingston-SSDs dagegen GiB (kleiner Rohwert)
            if (Raw(241) is { } lba && lba > 0) written = lba < 50_000_000 ? lba * (1L << 30) : lba * 512;
            if (attrs.FirstOrDefault(a => a.Id is 231 or 202 or 233 or 177) is { } life && wear == null && life.Current is > 0 and <= 100) wear = 100 - life.Current;
            if (attrs.Any(a => a.Status == SmartStatus.Bad))
            {
                state = HealthState.Bad;
                notes.Add(L.T("SMART-Werte unter der Herstellergrenze: " + string.Join(", ", attrs.Where(a => a.Status == SmartStatus.Bad).Select(a => a.Name)), "SMART values below threshold: " + string.Join(", ", attrs.Where(a => a.Status == SmartStatus.Bad).Select(a => a.Name))));
            }
            else if (attrs.Any(a => a.Status == SmartStatus.Warn))
            {
                state = Worse(state == HealthState.Unknown ? HealthState.Good : state, HealthState.Warning);
                notes.Add(L.T("Auffällig: ", "Attention: ") + string.Join(", ", attrs.Where(a => a.Status == SmartStatus.Warn).Select(a => $"{a.Name} {a.RawText}")));
            }
            else if (state == HealthState.Unknown) state = HealthState.Good;
        }
        // erst nach dem Zusammenführen prüfen: Verschleiß und Temperatur kommen oft nur aus SMART/NVMe
        if (wear is >= 90)
        {
            state = Worse(state, HealthState.Warning);
            notes.Add(L.T($"Verschleiß {wear} %.", $"Wear {wear} %."));
        }
        if (temp is >= 60)
        {
            state = Worse(state, HealthState.Warning);
            notes.Add(L.T($"Sehr warm: {temp} °C.", $"Very warm: {temp} °C."));
        }
        if (state == HealthState.Unknown && (temp != null || hours != null)) state = HealthState.Good;

        return new DriveHealth
        {
            State = state,
            Temperature = temp is > 0 and < 150 ? temp : null,
            TemperatureMax = tempMax is > 0 and < 150 ? tempMax : null,
            PowerOnHours = hours,
            Wear = wear,
            ReadErrors = readErr,
            ReadErrorsUncorrected = readUnc,
            WriteErrorsUncorrected = writeUnc,
            StartStopCycles = cycles,
            SpindleRpm = rpm,
            PredictFailure = predict,
            Notes = notes,
            Attributes = attrs,
            NvmeValues = nvme,
            BytesWritten = written,
            PowerCycles = cyclesPower ?? cycles,
            Reallocated = realloc,
            Pending = pending,
            UnsafeShutdowns = unsafeShut,
            Serial = serial,
            Uncorrectable = uncorrectable,
            MediaErrors = media,
            WarnTempMinutes = warnMin,
            CritTempMinutes = critMin,
        };
    }

    // Zahlen aus den aufbereiteten NVMe-Werten zurückgewinnen (nur für die Übersicht)
    private static long? ParseNum(List<SmartValue> v, string name)
    {
        var x = v.FirstOrDefault(i => i.Name == name)?.Value;
        if (x == null) return null;
        var digits = new string(x.Where(char.IsDigit).ToArray());
        return long.TryParse(digits, out long n) ? n : null;
    }


    private static HealthState Worse(HealthState a, HealthState b) => (HealthState)Math.Max((int)a, (int)b);

    private static int? Int(object? o) => o == null ? null : Convert.ToInt32(o);

    private static long? Long(object? o) => o == null ? null : Convert.ToInt64(o);
}
