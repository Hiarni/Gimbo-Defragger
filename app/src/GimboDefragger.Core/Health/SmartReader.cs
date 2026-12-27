using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using GimboDefragger.Core.Util;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.Core.Health;

public enum SmartStatus
{
    Ok,
    Info,
    Warn,
    Bad,
}

public sealed record SmartAttribute(int Id, string Name, int Current, int Worst, int Threshold, long Raw, string RawText, SmartStatus Status, string Hint)
{
    public string Explain => SmartExplain.Ata(Id) + (Hint.Length > 0 ? "\n\n" + Hint : "");

    public string IdText => Id.ToString("X2") + "  " + Id;
}

/// <summary>Wert aus dem NVMe-Health-Protokoll oder zusammengefasste Kennzahl.</summary>
public sealed record SmartValue(string Name, string Value, SmartStatus Status = SmartStatus.Ok, string Hint = "", string Explain = "");

/// <summary>Direkt von der Platte: ATA-Attribute (SMART_RCV_DRIVE_DATA) bzw. NVMe-Health-Protokoll (Log-Seite 2).</summary>
public static unsafe class SmartReader
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr sa, uint disposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle h, uint code, void* inBuf, int inSize, void* outBuf, int outSize, out int returned, IntPtr overlapped);

    private const uint SMART_RCV_DRIVE_DATA = 0x0007C088;
    private const uint IOCTL_STORAGE_QUERY_PROPERTY = 0x002D1400;

    private static SafeFileHandle Open(int disk) =>
        CreateFileW(@"\\.\PhysicalDrive" + disk, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);

    private const uint IOCTL_STORAGE_PREDICT_FAILURE = 0x002D1100;

    /// <summary>null = nicht verfügbar. Direkt statt über WMI, dessen Instanznamen sich keiner Laufwerksnummer sicher zuordnen lassen.</summary>
    public static bool? PredictFailure(int disk)
    {
        using var h = CreateFileW(@"\\.\PhysicalDrive" + disk, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (h.IsInvalid) return null;
        byte* buf = stackalloc byte[4 + 512];
        if (!DeviceIoControl(h, IOCTL_STORAGE_PREDICT_FAILURE, null, 0, buf, 4 + 512, out int ret, IntPtr.Zero) || ret < 4) return null;
        return *(uint*)buf != 0;
    }

    /// <summary>Leer bei NVMe und vielen USB-Gehäusen; model für Attribute, die je Hersteller etwas anderes bedeuten.</summary>
    public static List<SmartAttribute> ReadAta(int disk, string model = "")
    {
        var list = new List<SmartAttribute>();
        using var h = Open(disk);
        if (h.IsInvalid) return list;
        var values = AtaCommand(h, 0xD0);
        if (values == null) return list;
        var thresholds = AtaCommand(h, 0xD1);
        for (int i = 0; i < 30; i++)
        {
            int o = 2 + i * 12;
            int id = values[o];
            if (id == 0) continue;
            int cur = values[o + 3], worst = values[o + 4];
            long raw = 0;
            for (int b = 0; b < 6; b++) raw |= (long)values[o + 5 + b] << (8 * b);
            int thr = 0;
            if (thresholds != null)
                for (int t = 0; t < 30; t++)
                    if (thresholds[2 + t * 12] == id) { thr = thresholds[2 + t * 12 + 1]; break; }
            list.Add(Describe(id, cur, worst, thr, raw, model));
        }
        return list;
    }

    private static byte[]? AtaCommand(SafeFileHandle h, byte feature)
    {
        // SENDCMDINPARAMS (gepackt, 33 Byte) → SENDCMDOUTPARAMS (16 + 512 Byte)
        byte* inBuf = stackalloc byte[33];
        new Span<byte>(inBuf, 33).Clear();
        *(int*)inBuf = 512;
        inBuf[4] = feature;     // Features
        inBuf[5] = 1;           // Sektoranzahl
        inBuf[6] = 1;           // Sektornummer
        inBuf[7] = 0x4F;        // Zylinder low
        inBuf[8] = 0xC2;        // Zylinder high
        inBuf[9] = 0xA0;        // Laufwerk/Kopf
        inBuf[10] = 0xB0;       // Befehl SMART
        byte* outBuf = stackalloc byte[16 + 512];
        if (!DeviceIoControl(h, SMART_RCV_DRIVE_DATA, inBuf, 32, outBuf, 16 + 512, out int ret, IntPtr.Zero) || ret < 16 + 362) return null;
        return new ReadOnlySpan<byte>(outBuf + 16, 512).ToArray();
    }

    // SK hynix für Endkunden; die Server-Modelle (HFS…FEH, SE5110) zählen unter 181 echte Programmierfehler
    private static readonly Regex HynixClient = new(@"^(SK ?hynix (SC\d|SH920)|HFS\d+G3([29A]MN|[29]TN)|SHGS31-)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Hynix = new(@"^(SK ?hynix |HFS\w+G3|SHGS31-)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Barracuda25 = new(@"^ST(5000LM000|[34]000LM024|2000LM015|1000LM048|500LM030)-", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Barefoot3 = new(@"^(OCZ-(VECTOR|VERTEX4[56]0|SABER1000|ARC100)|Radeon R7)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Laut smartmontools harmlos: 183 bei Intel, Crucial, Micron, SK hynix und Seagate Barracuda 2.5 = SATA-Herabschaltungen,
    /// 181 bei Crucial C300/m4 und SK hynix = nicht 4K-ausgerichtete Zugriffe, 175 bei Intel = Test des Stromausfallschutzes,
    /// 171/198/199 bei OCZ Barefoot 3 = Reserveblöcke und gelesene/geschriebene GiB.
    /// </summary>
    internal static string? VendorName(int id, string model)
    {
        string m = model.Trim();
        bool Starts(string p) => m.StartsWith(p, StringComparison.OrdinalIgnoreCase);
        if (id == 183 && (Starts("INTEL SSD") || Starts("Crucial") || Starts("Micron") || Starts("MTFD")
                          || (Starts("CT") && (m.Contains("MX", StringComparison.OrdinalIgnoreCase) || m.Contains("SSD", StringComparison.OrdinalIgnoreCase)))
                          || Hynix.IsMatch(m) || Barracuda25.IsMatch(m)))
            return L.T("SATA-Herabschaltungen", "SATA downshifts");
        if (id == 175 && Starts("INTEL"))
            return L.T("Test des Stromausfallschutzes", "Power loss protection test");
        if (id == 181 && (Starts("C300") || Starts("M4-CT") || HynixClient.IsMatch(m)))
            return L.T("Nicht 4K-ausgerichtete Zugriffe", "Non-4K-aligned accesses");
        if (id is 171 or 198 or 199 && Barefoot3.IsMatch(m))
            return id == 171 ? L.T("Reserveblöcke verfügbar", "Available reserved space")
                : id == 198 ? L.T("Gelesen (GiB)", "Host reads (GiB)") : L.T("Geschrieben (GiB)", "Host writes (GiB)");
        return null;
    }

    /// <summary>Crucial MX500: 197 springt laut smartmontools (Ticket 1227) ohne Defekt auf 1; ab 2 zählt es wie überall.</summary>
    internal static bool PendingFlips(int id, long raw, string model) =>
        id == 197 && raw == 1 && model.Contains("MX500SSD", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 0 heißt sonst „kein Wert“; bei der Restlebensdauer mit Herstellergrenze ist es das Ende (202 bei Crucial/Micron: 100 minus
    /// verbrauchte Prozent, die im Rohwert stehen).
    /// </summary>
    internal static bool UsedUp(int id, int cur, int thr, long raw) => cur == 0 && thr > 0 && (id == 231 || id == 202 && raw is >= 100 and <= 255);

    internal static SmartAttribute Describe(int id, int cur, int worst, int thr, long raw, string model = "")
    {
        var (name, critical) = Name(id);
        string? vendor = VendorName(id, model);
        if (vendor != null)
        {
            name = vendor;
            critical = false;
        }
        long rawLow = raw & 0xFFFFFFFF;
        string rawText = id switch
        {
            194 or 190 => $"{raw & 0xFF} °C",
            9 => Fmt.Number(raw & 0xFFFFFFFF) + " h",
            _ => Fmt.Number(raw),
        };
        var status = SmartStatus.Ok;
        string hint = "";
        bool usedUp = UsedUp(id, cur, thr, raw);
        if (thr > 0 && cur <= thr && cur != 0 && id is 190 or 194)
        {
            // bei Seagate ist 190 „100 − °C“; Hitze ist vorübergehend, kein Defekt
            status = SmartStatus.Warn;
            hint = L.T("Wärmer als vom Hersteller vorgesehen", "Warmer than the manufacturer allows");
        }
        else if (thr > 0 && cur <= thr && (cur != 0 || usedUp))
        {
            status = SmartStatus.Bad;
            hint = L.T("Wert unter der Herstellergrenze", "Value below the manufacturer threshold");
        }
        else if (PendingFlips(id, rawLow, model))
        {
            status = SmartStatus.Info;
            hint = L.T("Springt bei diesem Modell grundlos zwischen 0 und 1", "Flips between 0 and 1 for no reason on this model");
        }
        else if (critical && rawLow > 0)
        {
            status = id == 199 ? SmartStatus.Info : SmartStatus.Warn;
            hint = id == 199
                ? L.T("Übertragungsfehler: meist Kabel oder Anschluss", "Transfer errors: usually cable or port")
                : L.T("Sollte 0 sein", "Should be 0");
        }
        else if (vendor != null && rawLow > 0)
        {
            status = SmartStatus.Info;
            hint = L.T("Bei diesem Modell kein Defekt", "Not a defect on this model");
        }
        return new SmartAttribute(id, name, cur, worst, thr, raw, rawText, status, hint);
    }

    public static string NameOf(int id) => Name(id).Name;

    private static (string Name, bool Critical) Name(int id) => id switch
    {
        1 => (L.T("Lesefehlerrate", "Raw read error rate"), false),
        2 => (L.T("Durchsatzleistung", "Throughput performance"), false),
        3 => (L.T("Anlaufzeit", "Spin-up time"), false),
        4 => (L.T("Start/Stopp-Zyklen", "Start/stop count"), false),
        5 => (L.T("Neu zugewiesene Sektoren", "Reallocated sectors"), true),
        7 => (L.T("Suchfehlerrate", "Seek error rate"), false),
        8 => (L.T("Suchzeit-Leistung", "Seek time performance"), false),
        9 => (L.T("Betriebsstunden", "Power-on hours"), false),
        10 => (L.T("Anlauf-Wiederholungen", "Spin retry count"), true),
        11 => (L.T("Kalibrier-Wiederholungen", "Calibration retry count"), false),
        12 => (L.T("Einschaltvorgänge", "Power cycle count"), false),
        170 => (L.T("Reserveblöcke verfügbar", "Available reserved space"), false),
        171 => (L.T("Programmierfehler", "Program fail count"), true),
        172 => (L.T("Löschfehler", "Erase fail count"), true),
        173 => (L.T("Verschleißausgleich", "Wear leveling count"), false),
        174 => (L.T("Unerwartete Stromausfälle", "Unexpected power loss"), false),
        175 => (L.T("Programmierfehler (Chip)", "Program fail count (chip)"), false), // bei vielen Herstellern kein Fehlerzähler; Samsung meldet ihn auch unter 181
        177 => (L.T("Verschleißausgleich", "Wear leveling count"), false),
        179 => (L.T("Benutzte Reserveblöcke", "Used reserved blocks"), true),
        180 => (L.T("Unbenutzte Reserveblöcke", "Unused reserved blocks"), false),
        181 => (L.T("Programmierfehler", "Program fail count"), true),
        182 => (L.T("Löschfehler", "Erase fail count"), true),
        183 => (L.T("Defekte Blöcke zur Laufzeit", "Runtime bad blocks"), true),
        184 => (L.T("Ende-zu-Ende-Fehler", "End-to-end errors"), true),
        187 => (L.T("Gemeldete unkorrigierbare Fehler", "Reported uncorrectable errors"), true),
        188 => (L.T("Befehls-Zeitüberschreitungen", "Command timeouts"), false),
        189 => (L.T("Schreibkopf zu hoch", "High fly writes"), false),
        190 => (L.T("Luftstrom-Temperatur", "Airflow temperature"), false),
        191 => (L.T("Erschütterungen", "G-sense error rate"), false),
        192 => (L.T("Notparkvorgänge", "Power-off retract count"), false),
        193 => (L.T("Lade-/Entladezyklen", "Load/unload cycles"), false),
        194 => (L.T("Temperatur", "Temperature"), false),
        195 => (L.T("ECC-korrigierte Fehler", "Hardware ECC recovered"), false),
        196 => (L.T("Neuzuweisungs-Ereignisse", "Reallocation events"), true),
        197 => (L.T("Schwebende Sektoren", "Current pending sectors"), true),
        198 => (L.T("Nicht korrigierbare Sektoren", "Offline uncorrectable"), true),
        199 => (L.T("UDMA-CRC-Fehler", "UDMA CRC errors"), true),
        200 => (L.T("Schreibfehlerrate", "Write error rate"), false),
        202 => (L.T("Restlebensdauer", "Percent lifetime remaining"), false),
        220 => (L.T("Plattenverschiebung", "Disk shift"), false),
        222 => (L.T("Stunden mit geladenen Köpfen", "Loaded hours"), false),
        223 => (L.T("Lade-Wiederholungen", "Load/unload retries"), false),
        225 => (L.T("Lade-/Entladezyklen", "Load/unload cycles"), false),
        226 => (L.T("Ladezeit", "Load-in time"), false),
        230 => (L.T("Lebensdauerschutz", "Drive life protection"), false),
        231 => (L.T("Restlebensdauer SSD", "SSD life left"), false),
        232 => (L.T("Ausdauer verbleibend", "Endurance remaining"), false),
        233 => (L.T("Verschleißanzeige", "Media wearout indicator"), false),
        234 => (L.T("Durchschnittliche Löschvorgänge", "Average erase count"), false),
        235 => (L.T("Gute Blöcke", "Good block count"), false),
        240 => (L.T("Kopf-Flugstunden", "Head flying hours"), false),
        241 => (L.T("Geschrieben (LBA)", "Total LBAs written"), false),
        242 => (L.T("Gelesen (LBA)", "Total LBAs read"), false),
        246 => (L.T("Geschriebene Sektoren", "Total host sector writes"), false),
        247 => (L.T("Seiten geschrieben (Host)", "Host program page count"), false),
        248 => (L.T("Seiten geschrieben (intern)", "Background program page count"), false),
        254 => (L.T("Fallschutz", "Free fall protection"), false),
        _ => (L.T("Herstellerspezifisch", "Vendor specific"), false),
    };

    /// <summary>Log-Seite 2; null wenn nicht verfügbar.</summary>
    public static byte[]? ReadNvmeLog(int disk)
    {
        using var h = Open(disk);
        if (h.IsInvalid) return null;
        // STORAGE_PROPERTY_QUERY (8) + STORAGE_PROTOCOL_SPECIFIC_DATA (40) + 512 Byte Daten
        const int specOffset = 8, dataLen = 512;
        int size = 8 + 40 + dataLen;
        byte* buf = stackalloc byte[size];
        new Span<byte>(buf, size).Clear();
        *(int*)buf = 50;                  // StorageDeviceProtocolSpecificProperty
        *(int*)(buf + 4) = 0;             // PropertyStandardQuery
        int* spec = (int*)(buf + specOffset);
        spec[0] = 3;                      // ProtocolTypeNvme
        spec[1] = 2;                      // NVMeDataTypeLogPage
        spec[2] = 2;                      // Log-Seite 2: SMART/Health
        spec[3] = 0;                      // ProtocolDataRequestSubValue
        spec[4] = 40;                     // ProtocolDataOffset (ab Beginn dieser Struktur)
        spec[5] = dataLen;                // ProtocolDataLength
        if (!DeviceIoControl(h, IOCTL_STORAGE_QUERY_PROPERTY, buf, size, buf, size, out int ret, IntPtr.Zero) || ret < 8 + 40 + 200) return null;
        // Antwort: STORAGE_PROTOCOL_DATA_DESCRIPTOR (Version, Size, dann STORAGE_PROTOCOL_SPECIFIC_DATA)
        int dataOfs = *(int*)(buf + 8 + 16);
        if (dataOfs <= 0 || 8 + dataOfs + dataLen > size) dataOfs = 40;
        var log = new ReadOnlySpan<byte>(buf + 8 + dataOfs, dataLen).ToArray();
        return Blank(log) ? null : log;
    }

    /// <summary>Nur Nullen: eine USB-Brücke hat die Anfrage nicht durchgereicht, das sind keine Messwerte.</summary>
    internal static bool Blank(byte[] log) => !log.AsSpan().ContainsAnyExcept((byte)0);

    /// <summary>Für den Verlauf (Offsets 160, 192, 196).</summary>
    public static (long Media, long WarnMinutes, long CritMinutes) NvmeCounters(byte[] log) =>
        ((long)Math.Min(BitConverter.ToUInt64(log, 160), long.MaxValue), BitConverter.ToUInt32(log, 192), BitConverter.ToUInt32(log, 196));

    /// <summary>Dateneinheiten zu 512 000 Byte.</summary>
    public static long NvmeWritten(byte[] log) => (long)Math.Min((decimal)BitConverter.ToUInt64(log, 48) * 512000m, long.MaxValue);

    /// <summary>
    /// Byte 0: Bits 0, 2, 3, 4, 5 (Reserve, Zuverlässigkeit, nur lesbar, Kondensator, PMR nur lesbar) sind ernst (Bad);
    /// Bit 1 Temperatur ist vorübergehend (Warn), unbekannte Bits 6–7 vorsichtshalber auch Warn.
    /// </summary>
    internal static (SmartStatus Status, string Text) NvmeWarning(int warn)
    {
        if (warn == 0) return (SmartStatus.Ok, L.T("keine", "none"));
        var parts = new List<string>();
        if ((warn & 0x01) != 0) parts.Add(L.T("Reserve unter der Grenze", "Spare below threshold"));
        if ((warn & 0x02) != 0) parts.Add(L.T("Temperatur über/unter der Grenze", "Temperature outside threshold"));
        if ((warn & 0x04) != 0) parts.Add(L.T("Zuverlässigkeit verschlechtert", "Reliability degraded"));
        if ((warn & 0x08) != 0) parts.Add(L.T("nur noch lesbar", "read-only"));
        if ((warn & 0x10) != 0) parts.Add(L.T("Sicherungskondensator ausgefallen", "Volatile memory backup failed"));
        if ((warn & 0x20) != 0) parts.Add(L.T("Persistenter Speicherbereich nur lesbar", "Persistent memory region read-only"));
        if ((warn & 0xC0) != 0) parts.Add(L.T("unbekannte Warnung", "unknown warning"));
        var status = (warn & 0x3D) != 0 ? SmartStatus.Bad : SmartStatus.Warn;
        return (status, $"{string.Join(", ", parts)} (0x{warn:X2})");
    }

    /// <summary>Warum <see cref="ParseNvme"/> den Zustand anhebt, für Rückfrage und Bericht (Hitze und Verschleiß nennt HealthProbe selbst).</summary>
    internal static List<string> NvmeNotes(byte[] log)
    {
        var notes = new List<string>();
        int warn = log[0] & ~0x02, spare = log[3], spareThr = log[4];
        if (warn != 0) notes.Add(L.T("Die SSD meldet: ", "The SSD reports: ") + NvmeWarning(warn).Text + ".");
        if (spare < spareThr) notes.Add(L.T($"Reserve nur noch {spare} % (Grenze {spareThr} %).", $"Only {spare} % spare left (threshold {spareThr} %)."));
        long media = NvmeCounters(log).Media;
        if (media > 0) notes.Add(L.T($"Medien- und Integritätsfehler: {Fmt.Number(media)}.", $"Media and integrity errors: {Fmt.Number(media)}."));
        return notes;
    }

    public static List<SmartValue> ParseNvme(byte[] log, out int? temperature, out long? hours, out int? used, out HealthState state)
    {
        static decimal U128(byte[] b, int o)
        {
            ulong lo = BitConverter.ToUInt64(b, o), hi = BitConverter.ToUInt64(b, o + 8);
            return hi == 0 ? lo : (decimal)hi * 18446744073709551616m + lo;
        }
        var list = new List<SmartValue>();
        state = HealthState.Good;
        int warn = log[0];
        int tempK = BitConverter.ToUInt16(log, 1);
        temperature = tempK > 200 ? tempK - 273 : null;
        int spare = log[3], spareThr = log[4];
        used = log[5];
        decimal read = U128(log, 32) * 512000m, written = U128(log, 48) * 512000m;
        hours = (long)Math.Min(U128(log, 128), long.MaxValue);
        decimal cycles = U128(log, 112), unsafeShut = U128(log, 144), media = U128(log, 160), errLog = U128(log, 176);
        var (_, warnTime, critTime) = NvmeCounters(log);

        // Bit 1 (Temperatur) allein hebt den Zustand nicht an: HealthProbe bewertet es wie Hitze
        var (warnStatus, warnText) = NvmeWarning(warn);
        if (warnStatus == SmartStatus.Bad) state = HealthState.Bad;
        else if (warnStatus == SmartStatus.Warn && (warn & ~0x02) != 0 && state == HealthState.Good) state = HealthState.Warning;
        list.Add(new SmartValue(L.T("Kritische Warnung", "Critical warning"), warnText, warnStatus,
            warnStatus == SmartStatus.Bad ? L.T("Die SSD meldet einen kritischen Zustand", "The SSD reports a critical state")
            : warnStatus == SmartStatus.Warn ? L.T("Die SSD meldet eine Warnung", "The SSD reports a warning") : "",
            SmartExplain.Nvme("warning")));
        if (temperature is { } t) list.Add(new SmartValue(L.T("Temperatur", "Temperature"), $"{t} °C", t >= 70 ? SmartStatus.Warn : SmartStatus.Ok, "", SmartExplain.Nvme("temp")));
        // laut NVMe-Norm erst unter der Grenze ein Fehler (manche Brücken melden 0 % / 0 %)
        var spareStatus = spare < spareThr ? SmartStatus.Bad : spare < 50 ? SmartStatus.Warn : SmartStatus.Ok;
        if (spareStatus == SmartStatus.Bad) state = HealthState.Bad;
        list.Add(new SmartValue(L.T("Reserve verfügbar", "Available spare"), $"{spare} %", spareStatus, L.T($"Grenze {spareThr} %", $"threshold {spareThr} %"), SmartExplain.Nvme("spare")));
        var usedStatus = used >= 100 ? SmartStatus.Bad : used >= 90 ? SmartStatus.Warn : SmartStatus.Ok;
        if (usedStatus != SmartStatus.Ok && state == HealthState.Good) state = HealthState.Warning; // ab 100 % ist die zugesicherte Haltbarkeit aufgebraucht
        list.Add(new SmartValue(L.T("Lebensdauer verbraucht", "Percentage used"), $"{used} %", usedStatus, "", SmartExplain.Nvme("used")));
        list.Add(new SmartValue(L.T("Gelesen", "Data read"), Fmt.Bytes((long)Math.Min(read, long.MaxValue)), SmartStatus.Ok, "", SmartExplain.Nvme("read")));
        list.Add(new SmartValue(L.T("Geschrieben", "Data written"), Fmt.Bytes((long)Math.Min(written, long.MaxValue)), SmartStatus.Ok, "", SmartExplain.Nvme("written")));
        list.Add(new SmartValue(L.T("Betriebsstunden", "Power-on hours"), Fmt.Number(hours.Value) + " h", SmartStatus.Ok, "", SmartExplain.Nvme("hours")));
        list.Add(new SmartValue(L.T("Einschaltvorgänge", "Power cycles"), Fmt.Number((long)Math.Min(cycles, long.MaxValue)), SmartStatus.Ok, "", SmartExplain.Nvme("cycles")));
        list.Add(new SmartValue(L.T("Unsichere Abschaltungen", "Unsafe shutdowns"), Fmt.Number((long)Math.Min(unsafeShut, long.MaxValue)), SmartStatus.Ok,
            L.T("Strom weg ohne Herunterfahren", "Power lost without shutdown"), SmartExplain.Nvme("unsafe")));
        var mediaStatus = media > 0 ? SmartStatus.Warn : SmartStatus.Ok;
        if (media > 0 && state == HealthState.Good) state = HealthState.Warning;
        list.Add(new SmartValue(L.T("Medien- und Integritätsfehler", "Media and integrity errors"), Fmt.Number((long)Math.Min(media, long.MaxValue)), mediaStatus, "", SmartExplain.Nvme("media")));
        list.Add(new SmartValue(L.T("Fehlerprotokoll-Einträge", "Error log entries"), Fmt.Number((long)Math.Min(errLog, long.MaxValue)), SmartStatus.Ok, "", SmartExplain.Nvme("errlog")));
        list.Add(new SmartValue(L.T("Zeit über Warntemperatur", "Time above warning temperature"), $"{warnTime} min", warnTime > 0 ? SmartStatus.Info : SmartStatus.Ok, "", SmartExplain.Nvme("warntime")));
        list.Add(new SmartValue(L.T("Zeit über kritischer Temperatur", "Time above critical temperature"), $"{critTime} min", critTime > 0 ? SmartStatus.Warn : SmartStatus.Ok, "", SmartExplain.Nvme("crittime")));
        return list;
    }
}
