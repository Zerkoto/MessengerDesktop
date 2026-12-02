using System.Globalization;

namespace MessengerDesktop;

internal readonly record struct PhotoOpenDecision(bool Intercept, Uri? ReturnChat);

// A photo click from a chat opens the overlay and leaves that chat loaded.
// Closing the overlay does not navigate. ReturnChat is the page that stays.
internal static class PhotoOpen
{
    public static PhotoOpenDecision Decide(Uri? current, Uri? target, bool overlayBusy)
    {
        if (overlayBusy || !ReelReturnTracker.IsChat(current) || !FacebookPhotoLinks.IsPhoto(target))
            return new(false, null);
        return new(true, current);
    }

    // A main-frame leave from a chat to www.facebook.com that nothing else handles.
    // The line is path and parameter names only, so it can be added to the route list later.
    public static string? UnhandledLeave(DateTimeOffset at, Uri? current, Uri? target)
    {
        if (!ReelReturnTracker.IsChat(current) || target is null || !ReelReturnTracker.IsFacebook(target)) return null;
        if (IsThreadPage(target) || ReelReturnTracker.IsReel(target) || ReelReturnTracker.IsShare(target)) return null;
        if (FacebookPhotoLinks.IsPhoto(target)) return null;
        if (XLinkCapture.TryCapture(target, out _)) return null;
        string stamp = at.ToString("yyyy-MM-ddTHH:mm:ss.fffffffK", CultureInfo.InvariantCulture);
        return stamp + " photo-unhandled " + FacebookPhotoLinks.Describe(target);
    }

    // The thread itself, not a page under it. /messages/t/{id} and /messages/e2ee/t/{id}.
    private static bool IsThreadPage(Uri uri)
    {
        if (!ReelReturnTracker.IsChat(uri)) return false;
        string[] parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3 &&
            parts[0].Equals("messages", StringComparison.Ordinal) &&
            parts[1].Equals("t", StringComparison.Ordinal))
            return true;
        return parts.Length == 4 &&
            parts[0].Equals("messages", StringComparison.Ordinal) &&
            parts[1].Equals("e2ee", StringComparison.Ordinal) &&
            parts[2].Equals("t", StringComparison.Ordinal);
    }
}
