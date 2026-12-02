(() => {
    if (window !== window.top || location.protocol !== 'https:' || location.hostname !== 'www.facebook.com') return;
    const closeName = /close|затвори|назад|back/i;
    let last = '';
    let closeEl = null;
    let open = false;
    let sideShown = 'none';
    let scheduled = 0;

    const post = (nextOpen, side, rect) => {
        open = nextOpen;
        const payload = { type: 'messenger-photo-viewer', open: nextOpen, closeSide: side, closeRect: rect };
        const text = JSON.stringify(payload);
        if (text === last) return;
        last = text;
        chrome.webview.postMessage(payload);
    };

    const empty = { x: 0, y: 0, w: 0, h: 0 };

    const covers = (el) => {
        const style = getComputedStyle(el);
        if (style.display === 'none' || style.visibility === 'hidden' || Number(style.opacity) === 0) return false;
        if (style.position !== 'fixed' && style.position !== 'absolute') return false;
        const rect = el.getBoundingClientRect();
        if (rect.width < window.innerWidth * 0.9 || rect.height < window.innerHeight * 0.9) return false;
        if (el.getAttribute('role') === 'dialog') return true;
        const z = Number(style.zIndex);
        return Number.isFinite(z) && z >= 100;
    };

    const hasLargeImage = (root) => {
        const width = window.innerWidth * 0.3;
        const height = window.innerHeight * 0.3;
        for (const img of root.querySelectorAll('img')) {
            const rect = img.getBoundingClientRect();
            if (rect.width >= width || rect.height >= height) return true;
        }
        return false;
    };

    const inTopStrip = (el) => {
        const rect = el.getBoundingClientRect();
        return rect.width >= 8 && rect.height >= 8 && rect.bottom > 0 && rect.top <= 100;
    };

    const findClose = (root) => {
        let labeled = null;
        let labeledTop = Infinity;
        let fallback = null;
        let fallbackTop = Infinity;
        for (const el of root.querySelectorAll('[aria-label], [title], button, [role="button"]')) {
            if (!inTopStrip(el)) continue;
            const top = el.getBoundingClientRect().top;
            const name = (el.getAttribute('aria-label') || '') + ' ' + (el.getAttribute('title') || '');
            if (closeName.test(name)) {
                if (top < labeledTop) { labeled = el; labeledTop = top; }
            } else if ((el.tagName === 'BUTTON' || el.getAttribute('role') === 'button') && top < fallbackTop) {
                fallback = el;
                fallbackTop = top;
            }
        }
        return labeled || fallback;
    };

    const deviceRect = (el) => {
        const rect = el.getBoundingClientRect();
        const dpr = window.devicePixelRatio || 1;
        return { x: rect.left * dpr, y: rect.top * dpr, w: rect.width * dpr, h: rect.height * dpr, mid: rect.left + rect.width / 2 };
    };

    const scan = () => {
        scheduled = 0;
        if (window.innerWidth < 1 || window.innerHeight < 1) return;
        let viewer = null;
        for (const dialog of document.querySelectorAll('[role="dialog"]')) {
            if (covers(dialog) && hasLargeImage(dialog)) { viewer = dialog; break; }
        }
        if (!viewer) {
            const stack = document.elementsFromPoint(window.innerWidth / 2, window.innerHeight / 2);
            for (const start of stack) {
                let el = start;
                while (el && el !== document.body) {
                    if (covers(el) && hasLargeImage(el)) { viewer = el; break; }
                    el = el.parentElement;
                }
                if (viewer) break;
            }
        }
        if (!viewer) {
            closeEl = null;
            post(false, sideShown, empty);
            return;
        }
        closeEl = findClose(viewer);
        if (!closeEl) {
            sideShown = 'none';
            post(true, 'none', empty);
            return;
        }
        const rect = deviceRect(closeEl);
        sideShown = rect.mid < window.innerWidth / 2 ? 'left' : 'right';
        post(true, sideShown, { x: rect.x, y: rect.y, w: rect.w, h: rect.h });
    };

    const schedule = () => {
        if (scheduled) return;
        scheduled = requestAnimationFrame(scan);
    };

    const closeViewer = () => {
        if (closeEl && closeEl.isConnected) {
            closeEl.click();
            return;
        }
        const target = document.activeElement instanceof Element ? document.activeElement : document;
        const escape = { key: 'Escape', code: 'Escape', bubbles: true, cancelable: true };
        target.dispatchEvent(new KeyboardEvent('keydown', escape));
        document.dispatchEvent(new KeyboardEvent('keydown', escape));
    };

    chrome.webview.addEventListener('message', (event) => {
        if (event.data === 'messenger-photo-close') closeViewer();
    });

    window.addEventListener('keydown', (event) => {
        if (!open || !event.isTrusted || event.repeat || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (!(event.altKey && event.key === 'ArrowLeft')) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        closeViewer();
    }, true);

    new MutationObserver(schedule).observe(document.documentElement, {
        childList: true,
        subtree: true,
        attributes: true,
        attributeFilter: ['class', 'style', 'role', 'hidden', 'aria-hidden']
    });
    setInterval(schedule, 500);
    schedule();
})();
