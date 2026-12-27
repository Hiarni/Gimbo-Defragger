using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

public class RunLockTests
{
    [Fact]
    public async Task Second_account_waits_until_the_drive_is_free()
    {
        string dir = Directory.CreateTempSubdirectory("gimbo-sperre-").FullName;
        try
        {
            const string volume = @"\\?\Volume{1b2c}\";
            var first = await RunLock.TakeAsync(volume, null, default, dir, 20);
            Assert.NotNull(first);
            using (var other = await RunLock.TakeAsync(@"\\?\Volume{9f}\", () => Assert.Fail("anderes Laufwerk"), default, dir, 20)) Assert.NotNull(other);

            int told = 0;
            using var stop = new CancellationTokenSource(200);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunLock.TakeAsync(volume, () => told++, stop.Token, dir, 20));
            Assert.Equal(1, told);

            var second = RunLock.TakeAsync(volume, null, default, dir, 20);
            Assert.False(second.IsCompleted);
            first.Dispose();
            using var got = await second.WaitAsync(TimeSpan.FromSeconds(20));
            Assert.NotNull(got);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Without_a_usable_folder_it_runs_without_a_lock() =>
        Assert.Null(await RunLock.TakeAsync("x", null, default, Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "fehlt")));
}
