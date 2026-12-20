using GimboDefragger.Core.Util;
using Xunit;

namespace GimboDefragger.Core.Tests;

public class ReleaseNotesTests
{
    // Aufbau wie die Notizen, die build.yml schreibt (gekürzt)
    private const string Body = """
        ### <img src="x/1f1e9-1f1ea.svg" width="18" alt="DE"> Deutsch

        * **Signierte Updates:** Gimbo prüft die Signatur
        * Zweiter Punkt mit [Link](https://x)

        <details><summary>2 Fehlerbehebungen</summary>

        | Bereich | Was jetzt besser ist |
        |---|---|
        | <picture><img alt="Automatik"></picture> | Fix eins |
        | <picture><img alt="Karte"></picture> | Fix zwei |
        </details>

        **Setup** (empfohlen): `Setup.exe` ausführen.

        ### <img src="x/1f1ec-1f1e7.svg" width="18" alt="GB"> English

        * **Signed updates:** Gimbo checks the signature

        ---

        | Datei / File | SHA-256 |
        |---|---|
        | `a.zip` | `abc` |

        <!-- gimbo-signature
        a.zip sig
        -->
        """;

    [Fact]
    public void Peek_takes_the_main_points_of_the_chosen_language()
    {
        Assert.Equal(["Signierte Updates: Gimbo prüft die Signatur", "Zweiter Punkt mit Link"], ReleaseNotes.Peek(Body, german: true));
        Assert.Equal(["Signed updates: Gimbo checks the signature"], ReleaseNotes.Peek(Body, german: false));
        Assert.Equal(2, ReleaseNotes.FixCount(Body, german: true));
        Assert.Equal(0, ReleaseNotes.FixCount(Body, german: false));
        Assert.Empty(ReleaseNotes.Peek(null, true));
        Assert.Equal("unter Einstellungen → Daten: Sichern", ReleaseNotes.Clean("unter *Einstellungen → Daten*: Sichern"));
        Assert.Equal("Muster wie *.bak", ReleaseNotes.Clean("Muster wie *.bak"));
        Assert.Empty(ReleaseNotes.Peek("**Setup**: nur Text", true));
    }

    [Fact]
    public void Notes_with_only_fixes_still_count_them()
    {
        const string fixesOnly = """
            ### <img alt="DE"> Deutsch

            <details><summary>2 Fehlerbehebungen</summary>

            | Bereich | Was jetzt besser ist |
            |---|---|
            | <picture><img alt="Engine"></picture> | Fix eins |
            | <picture><img alt="Karte"></picture> | Fix zwei |
            </details>
            """;
        Assert.Empty(ReleaseNotes.Peek(fixesOnly, german: true));
        Assert.Equal(2, ReleaseNotes.FixCount(fixesOnly, german: true));
    }

    [Fact]
    public void Built_in_changelog_reads_every_version_in_both_languages()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CHANGELOG.md"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var de = ReleaseNotes.ParseChangelog(File.ReadAllText(Path.Combine(dir!.FullName, "CHANGELOG.md")));
        var en = ReleaseNotes.ParseChangelog(File.ReadAllText(Path.Combine(dir.FullName, "CHANGELOG.en.md")));
        Assert.True(de.Count > 20);
        Assert.Equal(de.Select(e => e.Version), en.Select(e => e.Version));
        Assert.All(de, e => Assert.True(e.Points.Length + e.Fixes.Length > 0, e.Version));
        var v215 = de.Single(e => e.Version == "2.1.5"); // nur Fehlerbehebungen: Kurztext ist deren Anzahl
        Assert.Equal((24, v215.FixTitle), (v215.Fixes.Length, v215.Teaser));
        var v300 = de.Single(e => e.Version == "3.0.0");
        Assert.Equal(6, v300.Points.Length);
        Assert.Equal(30, v300.Fixes.Length);
        Assert.Equal(30, en.Single(e => e.Version == "3.0.0").Fixes.Length);
        Assert.DoesNotContain(v300.Points.Concat(v300.Fixes), p => p.Contains("**") || p.Contains('|') || p.Contains("<"));
    }
}
