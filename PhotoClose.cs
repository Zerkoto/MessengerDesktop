namespace MessengerDesktop;

// A back gesture while a photo is open hides the pill and the overlay.
// The chat WebView is not navigated, so its scroll position stays.
internal readonly record struct PhotoCloseDecision(bool CloseOverlay, bool NavigateChat, bool HidePill)
{
    public static PhotoCloseDecision Stay { get; } = new(false, false, false);

    public static PhotoCloseDecision Leave { get; } = new(true, false, true);
}

internal static class PhotoClose
{
    public static bool PillVisible(bool photoOpen) => photoOpen;

    public static PhotoCloseDecision FromBack(bool photoOpen) =>
        photoOpen ? PhotoCloseDecision.Leave : PhotoCloseDecision.Stay;

    public static PhotoCloseDecision FromKey(bool photoOpen, int virtualKey, bool alt, bool control, bool shift) =>
        FromBack(photoOpen && OverlayBackPill.IsBackKey(virtualKey, alt, control, shift));

    public static PhotoCloseDecision FromMouse(bool photoOpen, int message, nint wParam) =>
        FromBack(photoOpen && OverlayBackPill.IsXButton1Down(message, wParam));
}

// Top-left, same margin as the X pill with no logo. The width stops before
// the top-right corner so Facebook's own close control stays clear.
internal static class PhotoPillLayout
{
    public const int CloseClearanceDip = 56;

    public static int CloseClearancePixels(int deviceDpi)
    {
        int dpi = deviceDpi <= 0 ? 96 : deviceDpi;
        return (int)Math.Round(CloseClearanceDip * dpi / 96d);
    }

    public static (int X, int Y, int Width, int Height) Place(int viewWidth, int viewHeight, int pillWidth, int pillHeight, int margin, int deviceDpi)
    {
        int clearance = CloseClearancePixels(deviceDpi);
        int left = Math.Max(0, margin);
        int room = Math.Max(0, viewWidth - clearance - left);
        int width = Math.Min(Math.Max(0, pillWidth), room);
        (int x, int y) = OverlayBackPill.Place(viewWidth, viewHeight, width, pillHeight, margin, logo: null);
        return (x, y, width, pillHeight);
    }
}
