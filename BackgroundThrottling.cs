namespace MessengerDesktop;

// Chromium freezes a hidden or occluded renderer and slows its timers.
// These switches are not enough when the WebView2 controller is invisible
// or collapsed to 0x0. Form.Hide() sets IsVisible to false. A minimized
// WinForms form shrinks the docked WebView2 to 0x0, and the control copies
// that size into controller Bounds. Close still parks the form off-screen.
// Minimize stays native, and AppWebView keeps the last non-zero bounds.
internal static class BackgroundThrottling
{
    public const string BrowserArguments =
        "--disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion";

    // Chat notifications play Messenger's own tone before any click in the page.
    // The X overlay keeps BrowserArguments so its videos do not autoplay.
    public const string ChatBrowserArguments =
        BrowserArguments + " --autoplay-policy=no-user-gesture-required";
}
