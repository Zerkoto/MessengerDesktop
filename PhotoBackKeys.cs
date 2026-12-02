namespace MessengerDesktop;

// Alt+Left inside the photo page. Esc is OverlayEscapeScript. The two listeners
// together are OverlayBackPill.IsBackKey, and both ask the host to close.
internal static class PhotoBackKeys
{
    public const string Source = """
        (() => {
            if (window !== window.top) return;
            window.addEventListener('keydown', event => {
                if (!event.isTrusted || event.repeat || event.ctrlKey || event.metaKey || event.shiftKey) return;
                if (!event.altKey || event.key !== 'ArrowLeft') return;
                event.preventDefault();
                event.stopImmediatePropagation();
                chrome.webview.postMessage('messenger-overlay-escape');
            }, true);
        })();
        """;
}
