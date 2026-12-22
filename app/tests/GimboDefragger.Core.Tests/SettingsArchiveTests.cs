using System.IO.Compression;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Tests;

/// <summary>Einstellungen sichern und wiederherstellen. Nur temporäre Ordner.</summary>
public class SettingsArchiveTests
{
    private static string NewDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gimbo-archive-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void Export_stage_and_apply_round_trip()
    {
        string a = NewDir(), b = NewDir();
        try
        {
            File.WriteAllText(Path.Combine(a, "settings.json"), "{\"ReportRunDays\": 7}");
            File.WriteAllText(Path.Combine(a, "history.json"), "[]");
            string zip = Path.Combine(a, "sicherung.zip");
            SettingsArchive.Export(zip, a);

            File.WriteAllText(Path.Combine(b, "settings.json"), "{\"ReportRunDays\": 30}");
            File.WriteAllText(Path.Combine(b, "health-history.json"), "{}");
            SettingsArchive.Stage(zip, b);
            Assert.Equal("{\"ReportRunDays\": 30}", File.ReadAllText(Path.Combine(b, "settings.json"))); // erst beim Start

            Assert.True(SettingsArchive.ApplyPending(b, out _));
            Assert.Equal("{\"ReportRunDays\": 7}", File.ReadAllText(Path.Combine(b, "settings.json")));
            Assert.Equal("[]", File.ReadAllText(Path.Combine(b, "history.json")));
            Assert.Equal("{}", File.ReadAllText(Path.Combine(b, "health-history.json"))); // fehlte in der Sicherung: bleibt
            Assert.False(SettingsArchive.ApplyPending(b, out _));
        }
        finally
        {
            Directory.Delete(a, true);
            Directory.Delete(b, true);
        }
    }

    [Fact]
    public void Stage_rejects_foreign_or_broken_archives_and_ignores_other_entries()
    {
        string dir = NewDir();
        try
        {
            string zip = Path.Combine(dir, "x.zip");
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
                using (var w = new StreamWriter(z.CreateEntry("history.json").Open())) w.Write("[]");
            Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir)); // ohne settings.json

            // bekannter Name mit Pfad davor: nie auspacken, auch nicht ein Stück darüber
            string outside = Path.Combine(Path.GetDirectoryName(dir)!, "history.json");
            Assert.False(File.Exists(outside));
            File.Delete(zip);
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(z.CreateEntry("settings.json").Open())) w.Write("{}");
                using (var w = new StreamWriter(z.CreateEntry("..\\history.json").Open())) w.Write("[1]");
                using (var w = new StreamWriter(z.CreateEntry("sub/history.json").Open())) w.Write("[2]");
            }
            SettingsArchive.Stage(zip, dir);
            Assert.True(SettingsArchive.ApplyPending(dir, out _));
            Assert.False(File.Exists(Path.Combine(dir, "history.json")));
            Assert.False(File.Exists(outside));

            File.Delete(zip);
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
                using (var w = new StreamWriter(z.CreateEntry("settings.json").Open())) w.Write("{kaputt");
            Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir));

            File.WriteAllText(zip, "keine zip");
            Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir));
            Assert.False(SettingsArchive.ApplyPending(dir, out _));
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(dir)!, "evil.json")));
        }
        finally { Directory.Delete(dir, true); }
    }

    private static void Zip(string zip, params (string Name, string Text)[] entries)
    {
        if (File.Exists(zip)) File.Delete(zip);
        using var z = ZipFile.Open(zip, ZipArchiveMode.Create);
        foreach (var (name, text) in entries)
            using (var w = new StreamWriter(z.CreateEntry(name).Open())) w.Write(text);
    }

    [Fact]
    public void Stage_never_unpacks_oversized_entries()
    {
        string dir = NewDir();
        try
        {
            string zip = Path.Combine(dir, "x.zip");
            Zip(zip, ("settings.json", "{}"), ("history.json", new string(' ', 65 * 1024 * 1024)));
            Assert.Equal("history.json", Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir)).Message);

            // dieselbe Datei, im ZIP aber als 100 Byte ausgegeben: es kommen nie mehr als die angegebenen Bytes heraus (.NET begrenzt
            // selbst, Stage zusätzlich), der abgeschnittene Verlauf ist unlesbar und wird übersprungen
            var bytes = File.ReadAllBytes(zip);
            var name = System.Text.Encoding.ASCII.GetBytes("history.json");
            int patched = 0;
            for (int i = 0; i + 46 < bytes.Length; i++)
            {
                uint sig = BitConverter.ToUInt32(bytes, i);
                int nameAt = sig == 0x04034b50 ? i + 30 : sig == 0x02014b50 ? i + 46 : -1;
                if (nameAt < 0 || nameAt + name.Length > bytes.Length || !bytes.AsSpan(nameAt, name.Length).SequenceEqual(name)) continue;
                BitConverter.GetBytes(100u).CopyTo(bytes, sig == 0x04034b50 ? i + 22 : i + 24);
                patched++;
            }
            Assert.Equal(2, patched);
            File.WriteAllBytes(zip, bytes);
            SettingsArchive.Stage(zip, dir);
            Assert.True(SettingsArchive.ApplyPending(dir, out _));
            Assert.False(File.Exists(Path.Combine(dir, "history.json")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Stage_clears_an_earlier_restore_first()
    {
        string dir = NewDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "health-history.json"), "{}");
            // ein früher bereitgelegter Stand mit Gesundheitsverlauf, der nie eingespielt wurde
            var pending = Directory.CreateDirectory(Path.Combine(dir, "restore-pending")).FullName;
            File.WriteAllText(Path.Combine(pending, "health-history.json"), "{\"alt\":1}");
            string zip = Path.Combine(dir, "x.zip");
            Zip(zip, ("settings.json", "{}"));
            SettingsArchive.Stage(zip, dir);
            Assert.True(SettingsArchive.ApplyPending(dir, out _));
            Assert.Equal("{}", File.ReadAllText(Path.Combine(dir, "health-history.json")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Stage_rejects_settings_the_next_start_could_not_read_but_skips_a_broken_history()
    {
        string dir = NewDir();
        try
        {
            string zip = Path.Combine(dir, "x.zip");
            File.WriteAllText(Path.Combine(dir, "settings.json"), "{\"ReportRunDays\": 30}");
            File.WriteAllText(Path.Combine(dir, "history.json"), "[1]");

            Zip(zip, ("settings.json", "{\"ReportRunDays\": \"viele\"}"));
            Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir)); // gültiges JSON, falscher Typ

            Zip(zip, ("settings.json", "{\"ReportRunDays\": 7}"), ("history.json", "\0\0\0"));
            SettingsArchive.Stage(zip, dir);
            Assert.True(SettingsArchive.ApplyPending(dir, out _));
            Assert.Equal("{\"ReportRunDays\": 7}", File.ReadAllText(Path.Combine(dir, "settings.json")));
            Assert.Equal("[1]", File.ReadAllText(Path.Combine(dir, "history.json"))); // kaputter Verlauf übersprungen

            // gültiges JSON, aber nicht in der Form, in der Gimbo liest: ebenso übersprungen
            Zip(zip, ("settings.json", "{}"), ("history.json", "{}"), ("frag-history.json", "{\"C:|1\": null}"));
            SettingsArchive.Stage(zip, dir);
            Assert.True(SettingsArchive.ApplyPending(dir, out _));
            Assert.Equal("[1]", File.ReadAllText(Path.Combine(dir, "history.json")));
            Assert.False(File.Exists(Path.Combine(dir, "frag-history.json")));

            SettingsArchive.Stage(zip, dir);
            SettingsArchive.DiscardPending(dir); // Neustart gescheitert: nichts bleibt für später liegen
            Assert.False(SettingsArchive.ApplyPending(dir, out _));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Apply_reports_a_locked_file_and_still_applies_the_others()
    {
        string dir = NewDir();
        try
        {
            string zip = Path.Combine(dir, "x.zip");
            File.WriteAllText(Path.Combine(dir, "history.json"), "[1]");
            Zip(zip, ("settings.json", "{\"ReportRunDays\": 7}"), ("history.json", "[2]"));
            SettingsArchive.Stage(zip, dir);
            List<string> failed;
            using (new FileStream(Path.Combine(dir, "history.json"), FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.True(SettingsArchive.ApplyPending(dir, out failed));
            Assert.Equal(["history.json"], failed);
            Assert.Equal("{\"ReportRunDays\": 7}", File.ReadAllText(Path.Combine(dir, "settings.json")));
            Assert.Equal("[1]", File.ReadAllText(Path.Combine(dir, "history.json")));
            Assert.False(SettingsArchive.ApplyPending(dir, out _)); // auch nach einem Teilfehler nichts liegen gelassen
        }
        finally { Directory.Delete(dir, true); }
    }
}
