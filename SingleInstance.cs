using System.Runtime.InteropServices;

namespace MessengerDesktop;

internal static class NativeForeground
{
    public static void AllowAnyProcess() => AllowSetForegroundWindow(unchecked((uint)-1));

    public static void BringToFront(IntPtr handle)
    {
        if (handle == IntPtr.Zero) return;
        SetForegroundWindow(handle);
    }

    // After a taskbar minimize park, drop this window behind the others and
    // give the foreground to the next visible top-level window.
    public static void YieldToNextWindow(IntPtr handle)
    {
        if (handle == IntPtr.Zero) return;
        // Move behind first, then walk from the top. GW_HWNDNEXT from a window
        // already at the bottom misses the window that was behind Messenger.
        SetWindowPos(handle, HwndBottom, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
        IntPtr next = GetTopWindow(IntPtr.Zero);
        while (next != IntPtr.Zero)
        {
            if (next != handle
                && IsWindowVisible(next)
                && !IsIconic(next)
                && GetWindow(next, GwOwner) == IntPtr.Zero
                && (GetWindowLong(next, GwlExStyle) & WsExToolWindow) == 0)
            {
                SetForegroundWindow(next);
                return;
            }

            next = GetWindow(next, GwHwndNext);
        }

        IntPtr shell = GetShellWindow();
        if (shell != IntPtr.Zero && shell != handle)
            SetForegroundWindow(shell);
    }

    private static readonly IntPtr HwndBottom = new(1);
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoActivate = 0x0010;
    private const uint GwHwndNext = 2;
    private const uint GwOwner = 4;
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(uint processId);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetTopWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr window, int index);
}

// The first process owns the mutex and waits on the event. A later process
// lets this one take the foreground, signals the event, and exits.
internal sealed class SingleInstance : IDisposable
{
    internal const string MutexName = @"Local\MessengerDesktop.SingleInstance";
    internal const string ActivateEventName = @"Local\MessengerDesktop.Activate";

    private readonly Mutex mutex;
    private readonly EventWaitHandle activate;
    private readonly bool isPrimary;
    private RegisteredWaitHandle? wait;
    private bool listening;
    private bool disposed;

    private SingleInstance(Mutex mutex, EventWaitHandle activate, bool isPrimary)
    {
        this.mutex = mutex;
        this.activate = activate;
        this.isPrimary = isPrimary;
    }

    public bool IsPrimary => isPrimary;

    public static SingleInstance Acquire()
    {
        var activate = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
        var mutex = new Mutex(false, MutexName);
        bool acquired;
        try
        {
            acquired = mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            acquired = true;
        }

        return new SingleInstance(mutex, activate, acquired);
    }

    public void SignalExisting()
    {
        if (isPrimary)
            throw new InvalidOperationException("The first instance does not signal itself.");
        NativeForeground.AllowAnyProcess();
        activate.Set();
    }

    public void Listen(Action onActivate)
    {
        if (!isPrimary)
            throw new InvalidOperationException("Only the first instance waits for activation.");
        ArgumentNullException.ThrowIfNull(onActivate);
        if (listening) return;
        listening = true;
        wait = ThreadPool.RegisterWaitForSingleObject(
            activate,
            (_, timedOut) =>
            {
                if (timedOut) return;
                try
                {
                    onActivate();
                }
                catch (Exception error) when (error is InvalidOperationException or ObjectDisposedException)
                {
                    // The window can close between the signal and the callback.
                }
            },
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        wait?.Unregister(activate);
        wait = null;
        if (isPrimary)
        {
            try { mutex.ReleaseMutex(); }
            catch (ApplicationException)
            {
                // Already released.
            }
        }

        activate.Dispose();
        mutex.Dispose();
    }
}
