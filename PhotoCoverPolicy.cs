namespace MessengerDesktop;

internal enum PhotoCoverKind
{
    None,
    Open,
    Return
}

// When a photo navigation gets a cover, and when a saved chat snapshot is
// still safe to show. The host owns the window and the bitmap.
internal static class PhotoCoverPolicy
{
    public const long SettleMs = 300;
    public const long ContentGraceMs = 50;
    public const long TimeoutMs = 5_000;

    public static bool CoverOpen(bool userInitiated, bool redirected, PhotoLeaveKind kind) =>
        userInitiated && !redirected && kind == PhotoLeaveKind.LeftChat;

    public static bool KeepSnapshot(int capturedWidth, int capturedHeight, int capturedDpi, int viewWidth, int viewHeight, int viewDpi) =>
        capturedWidth > 0 && capturedHeight > 0 && capturedDpi > 0
        && capturedWidth == viewWidth && capturedHeight == viewHeight && capturedDpi == viewDpi;

    // A return with no finished snapshot uses the neutral cover. Geometry and
    // the chat path still have to match before the bitmap is shown.
    public static bool UseSnapshot(bool captured, bool geometryMatches, bool sameChat) =>
        captured && geometryMatches && sameChat;

    public static string SnapshotLine(long milliseconds, bool ok)
    {
        if (milliseconds < 0) milliseconds = 0;
        return "photo-cover snapshot ms=" + milliseconds + " ok=" + (ok ? "true" : "false");
    }

    public static bool SameChat(Uri? saved, Uri? landed)
    {
        if (!ReelReturnTracker.IsChat(saved) || !ReelReturnTracker.IsChat(landed)) return false;
        return string.Equals(saved!.AbsolutePath, landed!.AbsolutePath, StringComparison.OrdinalIgnoreCase);
    }

    // A different chat is a real landing. A photo page or a redirect is not.
    public static bool LandedElsewhere(Uri? saved, Uri? landed) =>
        ReelReturnTracker.IsChat(landed) && !SameChat(saved, landed);
}

// Settle and timeout for one visible cover. Time is supplied by the caller.
internal sealed class PhotoCoverSession
{
    public PhotoCoverKind Kind { get; private set; } = PhotoCoverKind.None;
    public long ShownAt { get; private set; } = -1;
    public bool Active => Kind != PhotoCoverKind.None;

    private long domAt = -1;
    private bool content;

    public void Show(PhotoCoverKind kind, long now)
    {
        Kind = kind;
        ShownAt = now;
        domAt = -1;
        content = false;
    }

    public void Clear()
    {
        Kind = PhotoCoverKind.None;
        ShownAt = -1;
        domAt = -1;
        content = false;
    }

    public void NoteDom(long now, bool matches)
    {
        if (!Active || !matches || domAt >= 0) return;
        domAt = now;
    }

    public void NoteDocument()
    {
        if (!Active) return;
        domAt = -1;
        content = false;
    }

    public void NoteContent()
    {
        if (!Active || Kind != PhotoCoverKind.Return) return;
        content = true;
    }

    public string? Poll(long now)
    {
        if (!Active || ShownAt < 0) return null;
        if (now - ShownAt >= PhotoCoverPolicy.TimeoutMs) return "timeout";
        if (domAt < 0) return null;
        long sinceDom = now - domAt;
        if (Kind == PhotoCoverKind.Return && content && sinceDom >= PhotoCoverPolicy.ContentGraceMs) return "dom";
        if (sinceDom >= PhotoCoverPolicy.SettleMs) return "dom";
        return null;
    }
}
