namespace MessengerDesktop;

// How the window leaves the screen without telling WebView2 it is invisible.
// Form.Hide() and a minimized window both set the controller's IsVisible to
// false, and Chromium then drops notifications and audio.
internal readonly record struct TrayParkingPlan(
    bool FormVisible,
    bool ShowInTaskbar,
    bool Minimized,
    bool ControllerVisible,
    int X,
    int Y);

internal static class TrayParking
{
    public const int OffScreenX = -32000;
    public const int OffScreenY = -32000;

    public const int WmSysCommand = 0x0112;
    public const int ScMinimize = 0xF020;

    public static TrayParkingPlan Park() => new(
        FormVisible: true,
        ShowInTaskbar: false,
        Minimized: false,
        ControllerVisible: true,
        X: OffScreenX,
        Y: OffScreenY);

    // Minimize keeps the taskbar button. The HWND stays normal and off-screen
    // so WebView2 IsVisible stays true and Chromium does not suspend audio.
    public static TrayParkingPlan ParkMinimized() => new(
        FormVisible: true,
        ShowInTaskbar: true,
        Minimized: false,
        ControllerVisible: true,
        X: OffScreenX,
        Y: OffScreenY);

    public static bool IsMinimizeCommand(int message, long wParam) =>
        message == WmSysCommand && (wParam & 0xFFF0) == ScMinimize;
}
