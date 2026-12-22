using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

/// <summary>Audit 2026-12-22: Funde dieser Runde.</summary>
public class Audit_round24Tests
{
    [Fact]
    public void WebView2_variables_from_the_user_environment_are_cleared()
    {
        Environment.SetEnvironmentVariable("WEBVIEW2_BROWSER_EXECUTABLE_FOLDER", @"C:\Users\x\fake");
        Environment.SetEnvironmentVariable("webview2_additional_browser_arguments", "--utility-cmd-prefix=evil");
        Environment.SetEnvironmentVariable("GIMBO_TEST_KEEP", "1");
        try
        {
            Assert.True(ProcessGuard.ClearWebView2Environment() >= 2);
            Assert.Null(Environment.GetEnvironmentVariable("WEBVIEW2_BROWSER_EXECUTABLE_FOLDER"));
            Assert.Null(Environment.GetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS"));
            Assert.Equal("1", Environment.GetEnvironmentVariable("GIMBO_TEST_KEEP"));
        }
        finally { Environment.SetEnvironmentVariable("GIMBO_TEST_KEEP", null); }
    }

    [Fact]
    public void Uninstall_leaves_a_data_folder_that_another_program_created()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-del-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(dir, "WebView2"));
        try
        {
            Assert.False(AdminFolder.DeleteIfSafe(dir));
            Assert.True(Directory.Exists(Path.Combine(dir, "WebView2")));
            Assert.False(AdminFolder.DeleteIfSafe(Path.Combine(dir, "fehlt")));
        }
        finally { Directory.Delete(dir, true); }
    }
}
