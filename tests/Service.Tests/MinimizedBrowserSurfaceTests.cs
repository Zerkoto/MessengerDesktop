using Xunit;

namespace MessengerDesktop.Tests;

public class MinimizedBrowserSurfaceTests
{
    [Theory]
    [InlineData(true, 0, 0, true)]
    [InlineData(true, 0, 800, true)]
    [InlineData(true, 1200, 0, true)]
    [InlineData(true, 1200, 800, false)]
    [InlineData(false, 0, 0, false)]
    [InlineData(false, 1200, 800, false)]
    public void A_minimized_host_keeps_the_last_size_only_when_the_control_collapses(
        bool hostMinimized,
        int width,
        int height,
        bool keep)
    {
        Assert.Equal(keep, MinimizedBrowserSurface.ShouldKeepLastSize(hostMinimized, width, height));
    }

    [Fact]
    public void Minimized_zero_bounds_reuse_the_last_non_zero_controller_size()
    {
        (int width, int height) = MinimizedBrowserSurface.ControllerSize(
            hostMinimized: true,
            width: 0,
            height: 0,
            lastWidth: 1184,
            lastHeight: 761);

        Assert.Equal(1184, width);
        Assert.Equal(761, height);
    }

    [Fact]
    public void A_restored_or_visible_control_uses_the_current_size()
    {
        Assert.Equal(
            (1200, 800),
            MinimizedBrowserSurface.ControllerSize(true, 1200, 800, 1184, 761));
        Assert.Equal(
            (0, 0),
            MinimizedBrowserSurface.ControllerSize(false, 0, 0, 1184, 761));
        Assert.Equal(
            (0, 0),
            MinimizedBrowserSurface.ControllerSize(true, 0, 0, 0, 0));
    }

    [Fact]
    public void Native_minimize_is_not_intercepted_or_parked_off_screen()
    {
        string root = RepoRoot();
        string program = File.ReadAllText(Path.Combine(root, "Program.cs"));
        string parking = File.ReadAllText(Path.Combine(root, "TrayParking.cs"));
        string webView = File.ReadAllText(Path.Combine(root, "AppWebView.cs"));

        Assert.DoesNotContain("SC_MINIMIZE", program, StringComparison.Ordinal);
        Assert.DoesNotContain("ParkMinimized", program, StringComparison.Ordinal);
        Assert.DoesNotContain("MinimizeToTaskbar", program, StringComparison.Ordinal);
        Assert.DoesNotContain("YieldToNextWindow", program, StringComparison.Ordinal);
        Assert.DoesNotContain("ParkMinimized", parking, StringComparison.Ordinal);
        Assert.Contains("MinimizedBrowserSurface.ControllerSize", webView, StringComparison.Ordinal);
        Assert.Contains("KeepControllerSurface", webView, StringComparison.Ordinal);
        Assert.Contains("AlertAudioLog.Line", program, StringComparison.Ordinal);
        Assert.Contains("alert-audio", File.ReadAllText(Path.Combine(root, "AlertLog.cs")), StringComparison.Ordinal);
        Assert.Contains("ctrlVisible=", File.ReadAllText(Path.Combine(root, "AlertLog.cs")), StringComparison.Ordinal);
        Assert.Contains("isPlayingAudio=", File.ReadAllText(Path.Combine(root, "AlertLog.cs")), StringComparison.Ordinal);
        Assert.Contains("IsDocumentPlayingAudio", program, StringComparison.Ordinal);
    }

    private static string RepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OsToast.cs"))
                && File.Exists(Path.Combine(directory.FullName, "Program.cs")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("MessengerDesktop sources were not found above the test output.");
    }
}
