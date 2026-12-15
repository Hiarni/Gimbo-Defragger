using GimboDefragger.App.Services;

namespace GimboDefragger.Core.Tests;

/// <summary>Symbol im Infobereich: neu versuchen, bis es da ist, nach Explorer-Neustart neu anlegen, am Ende entfernen.</summary>
public class TrayLogicTests
{
    private sealed class FakeShell : IShellIconCalls
    {
        public bool AddOk;
        public int Adds, Deletes;
        public bool Add() { Adds++; return AddOk; }
        public bool Modify() => false;
        public bool Delete() { Deletes++; return true; }
        public void SetVersion() { }
    }

    [Fact]
    public void Keeper_retries_until_the_icon_is_there_and_removes_it_at_the_end()
    {
        var shell = new FakeShell();
        var now = TimeSpan.Zero;
        TimeSpan? next = null;
        var keeper = new TrayIconKeeper(shell, () => now, t => next = t);

        keeper.SetWanted(true); // Explorer antwortet noch nicht
        Assert.False(keeper.Added);
        Assert.Equal(TrayIconKeeper.FastRetry, next);
        now = TimeSpan.FromMinutes(3);
        keeper.Retry(); // nach zwei Minuten nur noch selten
        Assert.Equal(TrayIconKeeper.SlowRetry, next);

        shell.AddOk = true;
        keeper.Retry();
        Assert.True(keeper.Added);
        Assert.Null(next);

        keeper.TaskbarCreated(); // Explorer neu gestartet: neu anlegen
        Assert.True(keeper.Added);
        Assert.Equal(4, shell.Adds);

        keeper.Dispose(); // kein Geistersymbol
        Assert.False(keeper.Added);
        Assert.Equal(2, shell.Deletes);
    }
}
