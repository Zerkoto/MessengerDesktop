using System.Text.Json;

namespace MessengerDesktop;

internal enum PhotoLeaveKind
{
    Stay,
    LeftChat,
    Unhandled
}

internal readonly record struct PhotoLeaveDecision(PhotoLeaveKind Kind, string? Trace)
{
    public static PhotoLeaveDecision None { get; } = new(PhotoLeaveKind.Stay, null);
}

// A main-window navigation that leaves a chat for some other www.facebook.com page.
// Reels, shares, other chats, and sign-in stay on their own paths.
internal static class PhotoLeave
{
    public static PhotoLeaveDecision Decide(Uri? from, Uri? to)
    {
        if (!ReelReturnTracker.IsChat(from) || to is null || !ReelReturnTracker.IsFacebook(to)) return PhotoLeaveDecision.None;
        if (ReelReturnTracker.IsChat(to) || ReelReturnTracker.IsReel(to) || ReelReturnTracker.IsShare(to)) return PhotoLeaveDecision.None;
        string line = (IsSignIn(to) ? "photo-unhandled path=" : "photo-left-chat path=") + TracePath(to);
        return new PhotoLeaveDecision(IsSignIn(to) ? PhotoLeaveKind.Unhandled : PhotoLeaveKind.LeftChat, line);
    }

    public static bool IsSignIn(Uri? uri)
    {
        if (uri is null) return false;
        foreach (string part in uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Equals("login", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("login.php", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("checkpoint", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("signin", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("sign-in", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static string TracePath(Uri uri)
    {
        string[] parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "/";
        int count = Math.Min(2, parts.Length);
        var kept = new string[count];
        for (int i = 0; i < count; i++)
            kept[i] = Redact(parts[i]);
        return "/" + string.Join('/', kept);
    }

    public static bool PreferGoBack(bool canGoBack, Uri? previous, Uri? saved)
    {
        if (!canGoBack || !ReelReturnTracker.IsChat(previous) || !ReelReturnTracker.IsChat(saved)) return false;
        return string.Equals(previous!.AbsolutePath, saved!.AbsolutePath, StringComparison.OrdinalIgnoreCase);
    }

    public static string ReturnLine(bool goBack) =>
        goBack ? "photo-return method=goback" : "photo-return method=navigate";

    public static Uri? PreviousEntry(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json[0] != '{') return null;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (!root.TryGetProperty("currentIndex", out JsonElement index) || !index.TryGetInt32(out int current) || current < 1) return null;
            if (!root.TryGetProperty("entries", out JsonElement entries) || entries.ValueKind != JsonValueKind.Array) return null;
            int previous = current - 1;
            if (previous >= entries.GetArrayLength()) return null;
            JsonElement entry = entries[previous];
            if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("url", out JsonElement url) || url.ValueKind != JsonValueKind.String) return null;
            return Uri.TryCreate(url.GetString(), UriKind.Absolute, out Uri? uri) ? uri : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static PhotoCloseRect PlacementRect(bool awayFromChat, string? closeSide, PhotoCloseRect reported)
    {
        if (!awayFromChat) return reported;
        if (PhotoPillLayout.NormalizeSide(closeSide) == "left" && reported.HasSize) return reported;
        return default;
    }

    public static bool FromAltLeft(bool away, int virtualKey, bool alt, bool control, bool shift)
    {
        if (!away || control || shift || !alt || virtualKey != OverlayBackPill.LeftKey) return false;
        return true;
    }

    public static bool FromMouse(bool away, int message, nint wParam) =>
        away && OverlayBackPill.IsXButton1Down(message, wParam);

    private static string Redact(string segment)
    {
        string value = segment.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);
        if (value.Length == 0 || value.Length >= 16) return "{id}";
        foreach (char c in value)
        {
            if (!char.IsDigit(c)) return value;
        }
        return "{id}";
    }
}
