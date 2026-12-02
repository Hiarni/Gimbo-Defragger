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
            Assert.Equal(2, list.Count);
            Assert.Equal("b.html", list[0].FileName);
            Assert.Equal(ReportKind.Unknown, list[0].Kind);
            Assert.Equal("b", list[0].Subject);
            Assert.Equal(ReportKind.Drive, list[1].Kind);
            Assert.Equal("C: System", list[1].Subject);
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
}
