namespace MessengerDesktop;

// A minimized WinForms form reports ClientSize 0x0. A Dock.Fill WebView2
// then shrinks to 0x0, and Microsoft.Web.WebView2.WinForms copies that size
// into CoreWebView2Controller.Bounds. Chromium treats the 0x0 surface as
// hidden and holds HTML5 audio until the window is restored. Chrome and
// Edge keep the last layout size while the browser window is minimized.
internal static class MinimizedBrowserSurface
{
    public static bool ShouldKeepLastSize(bool hostMinimized, int width, int height) =>
        hostMinimized && (width <= 0 || height <= 0);

    public static (int Width, int Height) ControllerSize(
        bool hostMinimized,
        int width,
        int height,
        int lastWidth,
        int lastHeight)
    {
        if (ShouldKeepLastSize(hostMinimized, width, height) && lastWidth > 0 && lastHeight > 0)
            return (lastWidth, lastHeight);
        return (width, height);
    }
}
