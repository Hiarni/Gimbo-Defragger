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

            Assert.True(SettingsArchive.ApplyPending(b));
            Assert.Equal("{\"ReportRunDays\": 7}", File.ReadAllText(Path.Combine(b, "settings.json")));
            Assert.Equal("[]", File.ReadAllText(Path.Combine(b, "history.json")));
            Assert.Equal("{}", File.ReadAllText(Path.Combine(b, "health-history.json"))); // fehlte in der Sicherung: bleibt
            Assert.False(SettingsArchive.ApplyPending(b));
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
            {
                using (var w = new StreamWriter(z.CreateEntry("..\\evil.json").Open())) w.Write("{}");
                using (var w = new StreamWriter(z.CreateEntry("history.json").Open())) w.Write("[]");
            }
            Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir)); // ohne settings.json

            File.Delete(zip);
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
                using (var w = new StreamWriter(z.CreateEntry("settings.json").Open())) w.Write("{kaputt");
            Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir));

            File.WriteAllText(zip, "keine zip");
            Assert.Throws<InvalidDataException>(() => SettingsArchive.Stage(zip, dir));
            Assert.False(SettingsArchive.ApplyPending(dir));
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(dir)!, "evil.json")));
        }
        finally { Directory.Delete(dir, true); }
    }
}
