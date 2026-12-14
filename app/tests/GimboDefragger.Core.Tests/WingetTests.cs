using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

public class WingetTests
{
    [Theory]
    [InlineData(@"C:\Users\x\AppData\Local\Microsoft\WinGet\Packages\Hiarni.GimboDefragger_Microsoft.Winget.Source_8wekyb3d8bbwe\Gimbo Defragger.exe", true)]
    [InlineData(@"C:\Program Files\WinGet\Packages\Hiarni.GimboDefragger_Microsoft.Winget.Source_8wekyb3d8bbwe\Gimbo Defragger.exe", true)]
    [InlineData(@"C:\Users\x\AppData\Local\Microsoft\WinGet\Packages\Hiarni.GimboConverter_Microsoft.Winget.Source_8wekyb3d8bbwe\Gimbo Converter.exe", false)]
    [InlineData(@"C:\Users\x\AppData\Local\Microsoft\WinGet\Packages\Hiarni.GimboDefraggerPlus_x\Gimbo Defragger.exe", false)]
    [InlineData(@"D:\Tools\Gimbo Defragger\Gimbo Defragger.exe", false)]
    [InlineData(null, false)]
    public void Detects_the_winget_package_folder(string? path, bool expected) =>
        Assert.Equal(expected, WingetPackage.IsWingetInstall(path));

    [Fact]
    public void Newest_version_includes_prereleases_and_skips_other_folders()
    {
        const string json = """
        [
          {"name": "0.9.0-alpha", "type": "dir"},
          {"name": "0.9.1-alpha", "type": "dir"},
          {"name": ".validation", "type": "dir"},
          {"name": "readme.md", "type": "file"},
          {"name": "0.10", "type": "file"}
        ]
        """;
        Assert.Equal(new Version(0, 9, 1), WingetPackage.NewestFromContents(json));
        Assert.Null(WingetPackage.NewestFromContents("[]"));
    }

    [Theory]
    [InlineData(0, WingetUpgradeResult.Updated)]
    [InlineData(unchecked((int)0x8A15002B), WingetUpgradeResult.NotYetAvailable)]
    [InlineData(unchecked((int)0x8A150014), WingetUpgradeResult.NotYetAvailable)]
    [InlineData(9009, WingetUpgradeResult.WingetMissing)]
    [InlineData(1, WingetUpgradeResult.Failed)]
    public void Interprets_winget_exit_codes(int code, WingetUpgradeResult expected) =>
        Assert.Equal(expected, WingetPackage.Interpret(code));

    [Fact]
    public void Upgrade_script_targets_this_package_and_restarts()
    {
        var s = WingetPackage.UpgradeScript();
        Assert.Contains("winget upgrade --id Hiarni.GimboDefragger --exact", s);
        Assert.Contains("'--nach-winget-update', $code", s);
        Assert.Contains("$env:GIMBO_PID", s);
        var args = WingetPackage.UpgradeArguments();
        Assert.Equal(s, System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(args[(args.LastIndexOf(' ') + 1)..])));
    }
}
