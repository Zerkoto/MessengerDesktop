using System.Diagnostics;

namespace MessengerDesktop;

// Millisecond marks for a photo open and the return to chat. The clock is
// injected so tests can move time without waiting. The host logs the lines.
internal sealed class PhotoTiming
{
    private readonly Func<long> now;

    private long openStart = -1;
    private long openSource = -1;
    private long openDom = -1;
    private long openDone = -1;
    private bool openLogged;

    private long returnStart = -1;
    private string returnMethod = "";
    private long returnNav = -1;
    private long returnSource = -1;
    private long returnDom = -1;
    private long returnDone = -1;
    private bool returnLogged;

    public PhotoTiming(Func<long> now)
    {
        ArgumentNullException.ThrowIfNull(now);
        this.now = now;
    }

    public static PhotoTiming FromStopwatch()
    {
        Stopwatch watch = Stopwatch.StartNew();
        return new PhotoTiming(() => watch.ElapsedMilliseconds);
    }

    public long Milliseconds => now();

    public string? CoverShown(string? reason)
    {
        if (reason is not ("open" or "return")) return null;
        long start = reason == "open" ? openStart : returnStart;
        if (start < 0) return null;
        return "photo-cover show reason=" + reason + " ms=" + Delta(start, now());
    }

    public string? CoverHidden(string? reason, long shownAt)
    {
        if (shownAt < 0 || reason is not ("dom" or "timeout" or "failed" or "size" or "url" or "esc" or "minimized" or "hidden" or "closed"))
            return null;
        return "photo-cover hide reason=" + reason + " covered=" + Delta(shownAt, now());
    }

    public void BeginOpen()
    {
        if (openStart >= 0 && !openLogged) return;
        openStart = now();
        openSource = -1;
        openDom = -1;
        openDone = -1;
        openLogged = false;
    }

    public string? MarkOpenSource(bool chatPage) => MarkOpen(chatPage, ref openSource);

    public string? MarkOpenDom(bool chatPage) => MarkOpen(chatPage, ref openDom);

    public string? MarkOpenDone(bool chatPage) => MarkOpen(chatPage, ref openDone);

    public void BeginReturn()
    {
        returnStart = now();
        returnMethod = "";
        returnNav = -1;
        returnSource = -1;
        returnDom = -1;
        returnDone = -1;
        returnLogged = false;
    }

    public string? SetReturnMethod(string? method)
    {
        if (returnStart < 0 || returnLogged || returnMethod.Length > 0) return null;
        if (method is not ("goback" or "navigate")) return null;
        returnMethod = method;
        return TryEmitReturn();
    }

    public string? MarkReturnNavigation(bool chatPage)
    {
        _ = chatPage;
        return MarkReturn(ref returnNav);
    }

    public string? MarkReturnSource(bool chatPage) => chatPage ? MarkReturn(ref returnSource) : null;

    public string? MarkReturnDom(bool chatPage) => chatPage ? MarkReturn(ref returnDom) : null;

    public string? MarkReturnDone(bool chatPage) => chatPage ? MarkReturn(ref returnDone) : null;

    private string? MarkOpen(bool chatPage, ref long slot)
    {
        if (chatPage || openStart < 0 || openLogged) return null;
        slot = now();
        return TryEmitOpen();
    }

    private string? MarkReturn(ref long slot)
    {
        if (returnStart < 0 || returnLogged || slot >= 0) return null;
        slot = now();
        return TryEmitReturn();
    }

    private string? TryEmitOpen()
    {
        if (openLogged || openStart < 0 || openSource < 0 || openDom < 0 || openDone < 0) return null;
        openLogged = true;
        return "photo-timing open source=" + Delta(openStart, openSource)
            + " dom=" + Delta(openStart, openDom)
            + " done=" + Delta(openStart, openDone);
    }

    private string? TryEmitReturn()
    {
        if (returnLogged || returnStart < 0 || returnMethod.Length == 0 || returnNav < 0 || returnSource < 0 || returnDom < 0 || returnDone < 0)
            return null;
        returnLogged = true;
        return "photo-timing return method=" + returnMethod
            + " start=" + Delta(returnStart, returnNav)
            + " source=" + Delta(returnStart, returnSource)
            + " dom=" + Delta(returnStart, returnDom)
            + " done=" + Delta(returnStart, returnDone);
    }

    private static long Delta(long start, long mark) => Math.Max(0, mark - start);
}
