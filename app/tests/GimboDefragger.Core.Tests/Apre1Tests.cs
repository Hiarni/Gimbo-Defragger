using GimboDefragger.App.Services;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using Xunit;

namespace GimboDefragger.Core.Tests;

/// <summary>Ändert Umgebungsvariablen des ganzen Testprozesses: nie neben anderen Tests.</summary>
[CollectionDefinition("Umgebung", DisableParallelization = true)]
public class EnvironmentCollection;

[Collection("Umgebung")]
public class Apre1EnvironmentTests
{
    [Fact]
    public void Folder_variables_of_the_user_are_reset()
    {
        // Windows merkt sich die Ordner je Prozess beim ersten Zugriff: hier deshalb nur die Variablen selbst
        string[] names = ["SystemDrive", "ProgramData", "ALLUSERSPROFILE", "PUBLIC"];
        var real = names.Select(Environment.GetEnvironmentVariable).ToList();
        try
        {
            foreach (string n in names) Environment.SetEnvironmentVariable(n, @"C:\Fremd");
            ProcessGuard.ResetFolderEnvironment();
            Assert.Equal(real, names.Select(Environment.GetEnvironmentVariable));
        }
        finally
        {
            for (int i = 0; i < names.Length; i++) Environment.SetEnvironmentVariable(names[i], real[i]);
        }
    }
}

/// <summary>Regeln aus der Prüfung vom 2026-12-27.</summary>
public class Apre1Tests
{
    [Theory]
    // die Pflege endet mit dem gespeicherten „Programm beenden“, das vorher gewählte Herunterfahren steht noch aus
    [InlineData(AfterRunAction.CloseApp, null, AfterRunAction.Shutdown, AfterRunAction.Nothing)]
    [InlineData(AfterRunAction.CloseApp, null, null, AfterRunAction.CloseApp)]
    // ausdrücklich gewählt ersetzt, was noch aussteht
    [InlineData(AfterRunAction.CloseApp, AfterRunAction.CloseApp, AfterRunAction.Shutdown, AfterRunAction.CloseApp)]
    [InlineData(AfterRunAction.Sleep, null, AfterRunAction.Shutdown, AfterRunAction.Sleep)]
    public void Saved_close_does_not_drop_a_pending_shutdown(AfterRunAction planned, AfterRunAction? chosen, AfterRunAction? held, AfterRunAction expected) =>
        Assert.Equal(expected, AfterRunLogic.KeepHeld(planned, chosen, held));

    [Theory]
    [InlineData(false, true, false, true)] // Menü bei Lauf oder Warten geöffnet, inzwischen ist alles vorbei
    [InlineData(false, false, true, true)]
    [InlineData(true, true, false, false)] // gilt für den laufenden Durchgang
    [InlineData(true, false, true, false)]
    [InlineData(false, false, false, false)] // nichts läuft oder wartet: bewusst die Einstellung ändern
    public void Tray_choice_does_not_become_the_default_by_accident(bool running, bool forRun, bool waiting, bool expected) =>
        Assert.Equal(expected, AfterRunLogic.HeldOnly(running, forRun, waiting));

    [Fact]
    public void Two_waiting_actions_keep_their_plans_and_share_a_new_choice()
    {
        var now = new DateTime(2026, 12, 27, 3, 0, 0);
        var waits = new AfterWaits();
        Assert.Null(waits.Current);
        var a = waits.Begin(AfterRunAction.Shutdown);
        var b = waits.Begin(AfterRunAction.Nothing); // ein kurzer Lauf ohne eigene Aktion verdrängt sie nicht
        Assert.Equal(AfterRunAction.Shutdown, waits.Current);
        Assert.Equal(AfterRunAction.Shutdown, waits.Power);
        waits.End(b);
        Assert.Null(b.Picked);
        Assert.Equal(AfterRunAction.Shutdown, waits.Current);

        // „Programm beenden“ eines zweiten Laufs verdeckt das wartende Herunterfahren nicht
        var quit = waits.Begin(AfterRunAction.CloseApp);
        Assert.Equal(AfterRunAction.Shutdown, waits.Current);
        waits.End(quit);

        waits.Pick(AfterRunAction.Nothing, now);
        var c = waits.Begin(AfterRunAction.CloseApp); // die Abwahl überlebt den nächsten Durchgang
        Assert.Null(waits.Power);
        waits.End(c);
        Assert.Equal(AfterRunAction.Nothing, waits.Current); // abgewählt, noch änderbar
        waits.End(a);
        Assert.Equal((AfterRunAction.Nothing, now), (a.Action, a.PickedAt));
        Assert.Null(waits.Current);
    }

    [Fact]
    public void Chosen_automation_drives_survive_unplugging()
    {
        // E: (USB) war gewählt und ist gerade abgezogen, sein Haken steht noch da: nicht zu „alle“ zusammenfassen
        Assert.Equal(["C:", "D:", "E:"], AutoPlan.Chosen([("C:", true, false), ("D:", true, false), ("E:", true, true)], ["C:", "E:"]));
        // USB nicht angehakt, alle festen an: „alle“
        Assert.Equal([], AutoPlan.Chosen([("C:", true, false), ("D:", true, false), ("E:", false, true)], ["C:"]));
        Assert.Equal(["C:"], AutoPlan.Chosen([("C:", true, false), ("D:", false, false)], []));
        // gewähltes Laufwerk nicht angeschlossen: die übrigen Haken lassen sich alle entfernen
        Assert.Equal([@"E:\"], AutoPlan.Chosen([("C:", false, false)], ["C:", @"E:\"]));
        Assert.Null(AutoPlan.Chosen([("C:", false, false)], ["C:"]));
        // einziger fester Datenträger aus, nur USB an
        Assert.Equal(["E:"], AutoPlan.Chosen([("C:", false, false), ("E:", true, true)], []));
    }

    [Fact]
    public void Task_of_a_deleted_or_plain_account_is_not_mine()
    {
        using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
        static string Task(string user) => $"<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Principals><Principal id=\"Author\"><UserId>{user}</UserId></Principal></Principals></Task>";
        Assert.True(WindowsTasks.RunsAs(Task(id.User!.Value), id.User));
        Assert.True(WindowsTasks.RunsAs(Task(id.Name), id.User));
        Assert.False(WindowsTasks.RunsAs(Task("S-1-5-21-1-2-3-9999"), id.User));
        Assert.False(WindowsTasks.RunsAs(Task("gibt-es-nicht-4711"), id.User));
        Assert.False(WindowsTasks.RunsAs(Task(@"NT AUTHORITY\LOCAL SERVICE"), id.User));
        Assert.False(WindowsTasks.RunsAs("kaputt", id.User));

        // Sitzung eines anderen Kontos; ein nicht auflösbares sperrt nicht
        Assert.True(WindowsTasks.OtherAccount(@"NT AUTHORITY\SYSTEM", id.User));
        Assert.False(WindowsTasks.OtherAccount(id.Name, id.User));
        Assert.False(WindowsTasks.OtherAccount("gibt-es-nicht-4711", id.User));
    }

    [Fact]
    public void Check_tells_repaired_from_found()
    {
        var de = DiskCheck.Interpret(0, "Phase 1: ...\nWindows hat Probleme erkannt, und alle diese Probleme wurden online behoben.\nKeine weiteren Aktionen erforderlich.");
        var en = DiskCheck.Interpret(0, "Windows has found problems and they were all fixed online.\nNo further action is required.");
        foreach (var r in new[] { de, en })
        {
            Assert.True(r is { Ok: true, Problems: false, Repaired: true }, r.Summary);
            Assert.NotEqual(DiskCheck.Interpret(0, "Windows has scanned the file system and found no problems.").Summary, r.Summary);
        }
        // ein Teil bleibt für den Neustart
        Assert.True(DiskCheck.Interpret(3, "Found corruption, repaired online.\nFound corruption, queued for offline repair.").Problems);
        Assert.True(DiskCheck.Interpret(0, "Volumebitmapbeschädigung in Cluster 0x1234.").Problems);
        // „online behoben“, aber Windows verlangt trotzdem /F; „/spotfix“ genannt: dann reicht das
        Assert.True(DiskCheck.Interpret(3, "Windows has found problems, some were fixed online.\nRun CHKDSK with the /F (fix) option to correct the rest.") is { Ok: false, Repaired: false, Problems: true });
        Assert.False(DiskCheck.Interpret(3, "Windows has found problems.\nRun \"chkdsk /spotfix\" or CHKDSK with the /F (fix) option.").NeedsFullRepair);
        // exFAT kennt kein /spotfix
        var fat = DiskCheck.Interpret(3, "Windows hat Probleme im Dateisystem gefunden.\nFühren Sie CHKDSK mit der Option /F aus, um sie zu beheben.");
        Assert.True(fat.NeedsFullRepair);
        Assert.Contains("chkdsk E: /f", DiskCheck.RepairHint("E:", false, fat.NeedsFullRepair));
        Assert.False(DiskCheck.Interpret(3, "Windows hat Probleme gefunden.\nFühren Sie \"chkdsk /spotfix\" aus.").NeedsFullRepair);
    }

    [Fact]
    public void Update_search_is_due_after_20_hours_and_after_a_wrong_clock()
    {
        var now = new DateTime(2026, 12, 27, 3, 0, 0);
        Assert.True(AppUpdate.SearchDue(default, now));
        Assert.True(AppUpdate.SearchDue(now.AddHours(-21), now));
        Assert.False(AppUpdate.SearchDue(now.AddHours(-5), now));
        Assert.False(AppUpdate.SearchDue(now.AddMinutes(30), now)); // Winterzeit, kleine Korrektur
        Assert.True(AppUpdate.SearchDue(now.AddYears(1), now));
    }
}
