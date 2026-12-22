using System.Runtime.InteropServices;

namespace MessengerDesktop;

internal enum FocusAssistProfile
{
    Off = 0,
    PriorityOnly = 1,
    AlarmsOnly = 2,
    Unknown = -1
}

// Windows Focus Assist / quiet hours, plus the shell notification state.
// Query failures never throw. If one API fails, the other is still honored.
internal static class FocusAssist
{
    public const uint QuietHoursStateData1 = 0xA3BF1C75;
    public const uint QuietHoursStateData2 = 0x0D83063E;
    public const int ProfileBufferBytes = 4;

    public const int QunsNotPresent = 1;
    public const int QunsBusy = 2;
    public const int QunsRunningD3dFullScreen = 3;
    public const int QunsPresentationMode = 4;
    public const int QunsAcceptsNotifications = 5;
    public const int QunsQuietTime = 6;
    public const int QunsApp = 7;

    public static FocusAssistProfile DecodeWnfProfile(int value) => value switch
    {
        0 => FocusAssistProfile.Off,
        1 => FocusAssistProfile.PriorityOnly,
        2 => FocusAssistProfile.AlarmsOnly,
        _ => FocusAssistProfile.Unknown
    };

    public static bool IsWnfProfileActive(FocusAssistProfile profile) =>
        profile is FocusAssistProfile.PriorityOnly or FocusAssistProfile.AlarmsOnly;

    public static bool TryDecodeWnfProfile(int value, int bufferSize, out FocusAssistProfile profile)
    {
        profile = FocusAssistProfile.Unknown;
        if (bufferSize != ProfileBufferBytes) return false;
        profile = DecodeWnfProfile(value);
        return profile != FocusAssistProfile.Unknown;
    }

    public static bool IsShellStateSuppressed(int state) =>
        state is QunsBusy or QunsRunningD3dFullScreen or QunsPresentationMode or QunsQuietTime;

    public static bool IsActive(bool wnfOk, FocusAssistProfile profile, bool shellOk, int shellState)
    {
        if (wnfOk && IsWnfProfileActive(profile)) return true;
        if (shellOk && IsShellStateSuppressed(shellState)) return true;
        return false;
    }

    public static bool IsActive()
    {
        bool wnfOk = TryQueryQuietHours(out FocusAssistProfile profile);
        bool shellOk = TryQueryShellState(out int shellState);
        return IsActive(wnfOk, profile, shellOk, shellState);
    }

    internal static bool TryQueryQuietHours(out FocusAssistProfile profile)
    {
        profile = FocusAssistProfile.Unknown;
        try
        {
            var stateName = new WnfStateName
            {
                Data1 = QuietHoursStateData1,
                Data2 = QuietHoursStateData2
            };
            int? value = null;
            int bufferSize = 0;
            WnfUserCallback callback = (_, _, _, _, buffer, length) =>
            {
                bufferSize = unchecked((int)length);
                if (buffer != IntPtr.Zero && length >= ProfileBufferBytes)
                    value = Marshal.ReadInt32(buffer);
                return 0;
            };
            int status = RtlQueryWnfStateData(out _, stateName, callback, IntPtr.Zero, IntPtr.Zero);
            GC.KeepAlive(callback);
            if (status != 0 || value is null) return false;
            return TryDecodeWnfProfile(value.Value, bufferSize, out profile);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            profile = FocusAssistProfile.Unknown;
            return false;
        }
    }

    internal static bool TryQueryShellState(out int state)
    {
        state = 0;
        try
        {
            int hr = SHQueryUserNotificationState(out state);
            return hr == 0;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            state = 0;
            return false;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WnfStateName
    {
        public uint Data1;
        public uint Data2;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int WnfUserCallback(
        WnfStateName stateName,
        uint changeStamp,
        IntPtr typeId,
        IntPtr callbackContext,
        IntPtr buffer,
        uint length);

    [DllImport("ntdll.dll")]
    private static extern int RtlQueryWnfStateData(
        out uint changeStamp,
        WnfStateName stateName,
        WnfUserCallback callback,
        IntPtr callbackContext,
        IntPtr typeId);

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int notificationState);
}

// Host alerts never add a second system chime. Messenger's page sound is the
// only notification audio, and Windows toast audio stays silent.
internal static class NotificationAlertPolicy
{
    public const bool HostPlaysSystemSound = false;
    public const bool ToastAudioSilent = true;

    public static bool ShouldShowPopup(bool focusAssistOrDndActive) => !focusAssistOrDndActive;

    public static bool ShouldMuteChatAudio(bool windowIsForeground, bool focusAssistOrDndActive, bool trayMuted) =>
        !windowIsForeground && (focusAssistOrDndActive || trayMuted);
}
