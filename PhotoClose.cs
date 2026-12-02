using System.Text.Json;

namespace MessengerDesktop;

// A back gesture while Facebook's in-page photo viewer is open asks the page
// to close it. The chat WebView is not navigated.
internal readonly record struct PhotoCloseDecision(bool CloseOverlay, bool NavigateChat, bool HidePill)
{
    public static PhotoCloseDecision Stay { get; } = new(false, false, false);

    public static PhotoCloseDecision Leave { get; } = new(true, false, true);
}

internal readonly record struct PhotoCloseRect(double X, double Y, double Width, double Height)
{
    public bool HasSize => Width > 0 && Height > 0;
}

internal readonly record struct PhotoPillBox(int X, int Y, int Width, int Height);

internal static class PhotoClose
{
    public static bool PillVisible(bool viewerOpen) => viewerOpen;

    public static PhotoCloseDecision FromBack(bool viewerOpen) =>
        viewerOpen ? PhotoCloseDecision.Leave : PhotoCloseDecision.Stay;

    // Esc stays with Facebook's viewer. Alt+Left closes it and must not walk history.
    public static PhotoCloseDecision FromAltLeft(bool viewerOpen, int virtualKey, bool alt, bool control, bool shift)
    {
        if (!viewerOpen || control || shift || !alt || virtualKey != OverlayBackPill.LeftKey)
            return PhotoCloseDecision.Stay;
        return PhotoCloseDecision.Leave;
    }

    public static PhotoCloseDecision FromMouse(bool viewerOpen, int message, nint wParam) =>
        viewerOpen && OverlayBackPill.IsXButton1Down(message, wParam)
            ? PhotoCloseDecision.Leave
            : PhotoCloseDecision.Stay;
}

// Far top-left when Facebook's close control is on the right or missing.
// When it is on the left, the pill sits on that same row, one gap to its right.
internal static class PhotoPillLayout
{
    public const int GapDip = 12;

    public static int GapPixels(int deviceDpi)
    {
        int dpi = deviceDpi <= 0 ? 96 : deviceDpi;
        return (int)Math.Round(GapDip * dpi / 96d);
    }

    public static string NormalizeSide(string? side) => side switch
    {
        "left" or "right" or "none" => side,
        _ => "none"
    };

    public static string Side(int viewWidth, PhotoCloseRect close)
    {
        if (viewWidth <= 0 || !close.HasSize) return "none";
        double center = close.X + close.Width / 2d;
        return center < viewWidth / 2d ? "left" : "right";
    }

    public static PhotoPillBox Place(int viewWidth, int viewHeight, int pillWidth, int pillHeight, int margin, int gap, PhotoCloseRect close)
    {
        int width = Math.Max(0, pillWidth);
        int height = Math.Max(0, pillHeight);
        string side = Side(viewWidth, close);
        if (side == "left")
        {
            int closeRight = (int)Math.Ceiling(close.X + close.Width);
            int x = closeRight + Math.Max(0, gap);
            int y = (int)Math.Round(close.Y);
            int maxY = Math.Max(0, viewHeight - height);
            y = Math.Clamp(y, 0, maxY);
            return new PhotoPillBox(x, y, width, height);
        }

        if (side == "right" && Overlaps(margin, margin, width, height, close, gap))
        {
            int limit = (int)Math.Floor(close.X) - Math.Max(0, gap);
            width = Math.Max(0, limit - Math.Max(0, margin));
        }

        (int left, int top) = OverlayBackPill.Place(viewWidth, viewHeight, width, height, margin, logo: null);
        return new PhotoPillBox(left, top, width, height);
    }

    public static bool Overlaps(int x, int y, int width, int height, PhotoCloseRect close, int gap)
    {
        if (!close.HasSize || width <= 0 || height <= 0) return false;
        double pad = Math.Max(0, gap);
        double left = x;
        double right = x + width;
        double top = y;
        double bottom = y + height;
        return left < close.X + close.Width + pad && right + pad > close.X && top < close.Y + close.Height && bottom > close.Y;
    }
}

internal static class PhotoViewerTrace
{
    public static string Line(bool open, string? side) =>
        (open ? "photo-viewer open side=" : "photo-viewer close side=") + PhotoPillLayout.NormalizeSide(side);
}

internal readonly record struct PhotoViewerReport(bool Open, string CloseSide, PhotoCloseRect Rect);

internal static class PhotoViewerMessage
{
    public const string Type = "messenger-photo-viewer";
    public const string CloseCommand = "messenger-photo-close";

    public static bool TryRead(string? json, out PhotoViewerReport report)
    {
        report = default;
        if (string.IsNullOrWhiteSpace(json) || json[0] != '{') return false;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (!root.TryGetProperty("type", out JsonElement type) || type.ValueKind != JsonValueKind.String) return false;
            if (!string.Equals(type.GetString(), Type, StringComparison.Ordinal)) return false;
            if (!root.TryGetProperty("open", out JsonElement open) || open.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return false;
            string side = "none";
            if (root.TryGetProperty("closeSide", out JsonElement sideElement) && sideElement.ValueKind == JsonValueKind.String)
                side = PhotoPillLayout.NormalizeSide(sideElement.GetString());
            PhotoCloseRect rect = default;
            if (root.TryGetProperty("closeRect", out JsonElement rectElement) && rectElement.ValueKind == JsonValueKind.Object)
                rect = new PhotoCloseRect(Number(rectElement, "x"), Number(rectElement, "y"), Number(rectElement, "w"), Number(rectElement, "h"));
            report = new PhotoViewerReport(open.GetBoolean(), side, rect);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static double Number(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Number) return 0;
        return value.TryGetDouble(out double number) && double.IsFinite(number) ? number : 0;
    }
}
