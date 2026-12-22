using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Reflection;

namespace MessengerDesktop;

// The chat page is focused while typing, so Alt's menu command arrives here.
// Native minimize stays native. The control only keeps the last non-zero
// controller bounds so WebView2 does not collapse the page to 0x0.
internal sealed class AppWebView : WebView2
{
    private static readonly FieldInfo? ControllerField = typeof(WebView2).GetField(
        "_coreWebView2Controller",
        BindingFlags.Instance | BindingFlags.NonPublic);

    private Size lastNonZeroSize;

    public bool? TryControllerVisible()
    {
        try
        {
            return Controller()?.IsVisible;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (width > 0 && height > 0)
            lastNonZeroSize = new Size(width, height);

        (int keptWidth, int keptHeight) = MinimizedBrowserSurface.ControllerSize(
            HostIsMinimized(),
            width,
            height,
            lastNonZeroSize.Width,
            lastNonZeroSize.Height);
        base.SetBoundsCore(x, y, keptWidth, keptHeight, specified);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        if (Width > 0 && Height > 0)
            lastNonZeroSize = Size;

        base.OnSizeChanged(e);
        KeepControllerSurface();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        KeepControllerSurface();
    }

    protected override void WndProc(ref Message m)
    {
        if (BareAltMenu.ShouldIgnore(m.Msg, m.WParam, m.LParam))
        {
            m.Result = IntPtr.Zero;
            return;
        }

        base.WndProc(ref m);
    }

    internal void KeepControllerSurface()
    {
        if (!HostIsMinimized() || !Visible) return;
        if (lastNonZeroSize.Width <= 0 || lastNonZeroSize.Height <= 0) return;

        try
        {
            CoreWebView2Controller? controller = Controller();
            if (controller is null) return;
            if (!controller.IsVisible)
                controller.IsVisible = true;
            Rectangle kept = new(0, 0, lastNonZeroSize.Width, lastNonZeroSize.Height);
            if (controller.Bounds != kept)
                controller.Bounds = kept;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // The controller can already be gone during shutdown.
        }
    }

    private bool HostIsMinimized() => FindForm()?.WindowState == FormWindowState.Minimized;

    private CoreWebView2Controller? Controller() =>
        ControllerField?.GetValue(this) as CoreWebView2Controller;
}
