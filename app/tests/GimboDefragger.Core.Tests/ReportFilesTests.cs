using GimboDefragger.Core.Automation;
using Xunit;

namespace GimboDefragger.Core.Tests;

public class ReportFilesTests
{
    [Fact]
    public void Meta_tags_round_trip()
    {
        string head = "<!DOCTYPE html><html><head><meta charset=\"utf-8\">" + ReportFiles.MetaTags(ReportKind.Runs, "Läufe, \"30\" Tage & mehr") + "<title>x</title>";
        var (kind, subject) = ReportFiles.ParseHead(head);
        Assert.Equal(ReportKind.Runs, kind);
        Assert.Equal("Läufe, \"30\" Tage & mehr", subject);
    }

    [Fact]
    public void Foreign_html_is_unknown()
    {
        var (kind, subject) = ReportFiles.ParseHead("<html><head><title>Fremd</title></head>");
        Assert.Equal(ReportKind.Unknown, kind);
        Assert.Equal("", subject);
    }

    [Fact]
    public void List_reads_folder_newest_first_and_ignores_other_files()
    {
        string dir = Path.Combine(Path.GetTempPath(), "gimbo-reports-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string a = Path.Combine(dir, "a.html"), b = Path.Combine(dir, "b.html");
            File.WriteAllText(a, "<html><head>" + ReportFiles.MetaTags(ReportKind.Drive, "C: System") + "</head></html>");
            File.WriteAllText(b, "<html><head><title>ohne Meta</title></head></html>");
            File.WriteAllText(Path.Combine(dir, "notiz.txt"), "x");
            File.SetLastWriteTime(a, DateTime.Now.AddHours(-1));
            File.SetLastWriteTime(b, DateTime.Now);

            var list = ReportFiles.List(dir);
            // b.html ist neuer, aber ohne Meta-Angabe eine fremde Datei: nicht in der Liste (sonst ein Klick bis zum Papierkorb)
            Assert.Single(list);
            Assert.Equal("a.html", list[0].FileName);
            Assert.Equal(ReportKind.Drive, list[0].Kind);
            Assert.Equal("C: System", list[0].Subject);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Missing_folder_gives_empty_list() =>
        Assert.Empty(ReportFiles.List(Path.Combine(Path.GetTempPath(), "gibt-es-nicht-" + Guid.NewGuid().ToString("N"))));

    [Fact]
    public void Safe_name_removes_invalid_characters() =>
        Assert.Equal("Laufwerk C 2026-12-02", ReportFiles.SafeName("Laufwerk C: 2026-12-02"));

    [Fact]
    public void Write_numbers_same_names_and_MoveOld_never_overwrites()
    {
        string root = Path.Combine(Path.GetTempPath(), "gimbo-reports-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            string target = Path.Combine(root, "neu");
            string first = ReportFiles.Write(target, "Läufe: 7", "<html>a</html>");
            string second = ReportFiles.Write(target, "Läufe: 7", "<html>b</html>");
            Assert.Equal("Läufe 7.html", Path.GetFileName(first));
            Assert.Equal("Läufe 7 (2).html", Path.GetFileName(second));
            Assert.Equal("<html>b</html>", File.ReadAllText(second));

            string old = Path.Combine(root, "alt");
            Directory.CreateDirectory(Path.Combine(old, "Berichte"));
            Directory.CreateDirectory(Path.Combine(old, "Reports"));
            File.WriteAllText(Path.Combine(old, "Berichte", "Läufe 7.html"), "alt"); // gibt es im Ziel schon
            File.WriteAllText(Path.Combine(old, "Berichte", "Gesamt.html"), "g");
            File.WriteAllText(Path.Combine(old, "Reports", "Runs.html"), "r");
            File.WriteAllText(Path.Combine(old, "Reports", "notiz.txt"), "n");

            Assert.Equal(2, ReportFiles.MoveOld(old, target));
            Assert.Equal("<html>a</html>", File.ReadAllText(first)); // nicht überschrieben
            Assert.True(File.Exists(Path.Combine(old, "Berichte", "Läufe 7.html"))); // bleibt liegen
            Assert.True(File.Exists(Path.Combine(target, "Gesamt.html")));
            Assert.True(File.Exists(Path.Combine(old, "Reports", "notiz.txt"))); // Fremdes bleibt, Ordner darum auch
            Assert.Equal(0, ReportFiles.MoveOld(Path.Combine(root, "fehlt"), target));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public void A_report_folder_only_admins_may_write_to_is_refused()
    {
        string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        Assert.False(ReportFiles.UserMayWrite(Path.Combine(win, "System32", "gimbo-neu", "tiefer")));
        Assert.False(ReportFiles.UserMayWrite(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "x")));
        Assert.False(ReportFiles.UserMayWrite(@"\\localhost\C$\Windows"));
        Assert.False(ReportFiles.UserMayWrite(@"\\?\UNC\127.0.0.1\ADMIN$\x"));
        Assert.False(ReportFiles.UserMayWrite(@"\\?\GLOBALROOT\Device\HarddiskVolume1\Windows"));
        Assert.True(ReportFiles.UserMayWrite(Path.Combine(Path.GetTempPath(), "gimbo-neu", "tiefer")));
        Assert.True(ReportFiles.UserMayWrite(@"\\nas\berichte\gimbo"));
    }
}
