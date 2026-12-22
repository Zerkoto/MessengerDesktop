namespace MessengerDesktop;

// How Close and --minimized startup leave the screen without telling
// WebView2 the controller is invisible. Form.Hide() sets IsVisible to false,
// and Chromium then drops notifications and audio. Minimize is native.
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

    public static TrayParkingPlan Park() => new(
        FormVisible: true,
        ShowInTaskbar: false,
        Minimized: false,
        ControllerVisible: true,
        X: OffScreenX,
        Y: OffScreenY);
}
