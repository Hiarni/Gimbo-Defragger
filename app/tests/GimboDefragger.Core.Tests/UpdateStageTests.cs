using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

public class UpdateStageTests
{
    [Theory]
    [InlineData("0.9.1-alpha", AppUpdate.Alpha)]
    [InlineData("v0.9.1-beta", AppUpdate.Beta)]
    [InlineData("0.9.1-beta+3f2a1c", AppUpdate.Beta)]
    [InlineData("1.0.0-rc", AppUpdate.Rc)]
    [InlineData("v1.0.0", AppUpdate.Final)]
    public void Stage_is_read_from_version_text(string text, int stage) =>
        Assert.Equal(stage, AppUpdate.ParseStage(text));

    [Fact]
    public void Same_number_with_later_stage_is_newer()
    {
        var v = new Version(0, 9, 1);
        Assert.True(AppUpdate.IsNewer(v, AppUpdate.Beta, v, AppUpdate.Alpha));
        Assert.True(AppUpdate.IsNewer(v, AppUpdate.Final, v, AppUpdate.Beta));
        Assert.False(AppUpdate.IsNewer(v, AppUpdate.Alpha, v, AppUpdate.Beta));
        Assert.False(AppUpdate.IsNewer(v, AppUpdate.Beta, v, AppUpdate.Beta));
        Assert.True(AppUpdate.IsNewer(new Version(0, 9, 2), AppUpdate.Alpha, v, AppUpdate.Final));

        var best = AppUpdate.NewerThan(v, AppUpdate.Alpha,
            new AppRelease(v, "a", Stage: AppUpdate.Alpha), new AppRelease(v, "b", Stage: AppUpdate.Beta));
        Assert.Equal("0.9.1-beta", best!.VersionText);
    }
}
