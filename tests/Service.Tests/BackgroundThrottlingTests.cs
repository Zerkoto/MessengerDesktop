using Xunit;

namespace MessengerDesktop.Tests;

public class BackgroundThrottlingTests
{
    [Fact]
    public void Chat_browser_arguments_allow_notification_audio_without_a_click()
    {
        string args = BackgroundThrottling.ChatBrowserArguments;

        Assert.Contains("--disable-background-timer-throttling", args, StringComparison.Ordinal);
        Assert.Contains("--disable-renderer-backgrounding", args, StringComparison.Ordinal);
        Assert.Contains("--disable-backgrounding-occluded-windows", args, StringComparison.Ordinal);
        Assert.Contains("--disable-features=CalculateNativeWinOcclusion", args, StringComparison.Ordinal);
        Assert.Contains("--autoplay-policy=no-user-gesture-required", args, StringComparison.Ordinal);
        Assert.StartsWith(BackgroundThrottling.BrowserArguments, args, StringComparison.Ordinal);
    }

    [Fact]
    public void Browser_arguments_stay_the_shared_background_throttling_switches()
    {
        Assert.Equal(
            "--disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion",
            BackgroundThrottling.BrowserArguments);
        Assert.DoesNotContain("--autoplay-policy=no-user-gesture-required", BackgroundThrottling.BrowserArguments, StringComparison.Ordinal);
    }
}
