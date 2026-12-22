using Xunit;

namespace MessengerDesktop.Tests;

public class FocusAssistTests
{
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 1, true)]
    [InlineData(2, 2, true)]
    public void Wnf_profile_decodes_the_quiet_hours_values(int value, int expected, bool active)
    {
        FocusAssistProfile profileValue = (FocusAssistProfile)expected;
        Assert.Equal(profileValue, FocusAssist.DecodeWnfProfile(value));
        Assert.True(FocusAssist.TryDecodeWnfProfile(value, FocusAssist.ProfileBufferBytes, out FocusAssistProfile profile));
        Assert.Equal(profileValue, profile);
        Assert.Equal(active, FocusAssist.IsWnfProfileActive(profile));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(99)]
    public void Invalid_wnf_profile_values_are_unknown(int value)
    {
        Assert.Equal(FocusAssistProfile.Unknown, FocusAssist.DecodeWnfProfile(value));
        Assert.False(FocusAssist.TryDecodeWnfProfile(value, FocusAssist.ProfileBufferBytes, out FocusAssistProfile profile));
        Assert.Equal(FocusAssistProfile.Unknown, profile);
        Assert.False(FocusAssist.IsWnfProfileActive(profile));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(8)]
    public void Unexpected_wnf_buffer_sizes_are_rejected(int bufferSize)
    {
        Assert.False(FocusAssist.TryDecodeWnfProfile(1, bufferSize, out FocusAssistProfile profile));
        Assert.Equal(FocusAssistProfile.Unknown, profile);
    }

    [Theory]
    [InlineData(FocusAssist.QunsBusy)]
    [InlineData(FocusAssist.QunsRunningD3dFullScreen)]
    [InlineData(FocusAssist.QunsPresentationMode)]
    [InlineData(FocusAssist.QunsQuietTime)]
    public void Shell_busy_fullscreen_presentation_and_quiet_time_are_suppressed(int state)
    {
        Assert.True(FocusAssist.IsShellStateSuppressed(state));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(FocusAssist.QunsNotPresent)]
    [InlineData(FocusAssist.QunsAcceptsNotifications)]
    [InlineData(FocusAssist.QunsApp)]
    [InlineData(8)]
    [InlineData(-1)]
    public void Other_shell_notification_states_are_not_suppressed(int state)
    {
        Assert.False(FocusAssist.IsShellStateSuppressed(state));
    }

    [Theory]
    [InlineData(FocusAssist.QunsBusy)]
    [InlineData(FocusAssist.QunsRunningD3dFullScreen)]
    [InlineData(FocusAssist.QunsPresentationMode)]
    [InlineData(FocusAssist.QunsQuietTime)]
    public void Wnf_off_is_authoritative_even_when_the_shell_reports_busy(int shellState)
    {
        Assert.False(FocusAssist.IsActive(true, FocusAssistProfile.Off, true, shellState));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Wnf_priority_or_alarms_suppresses_even_when_the_shell_accepts_notifications(int profile)
    {
        Assert.True(FocusAssist.IsActive(
            true,
            (FocusAssistProfile)profile,
            true,
            FocusAssist.QunsAcceptsNotifications));
    }

    [Theory]
    [InlineData(FocusAssist.QunsBusy)]
    [InlineData(FocusAssist.QunsQuietTime)]
    public void Shell_fallback_still_suppresses_when_wnf_fails(int shellState)
    {
        Assert.True(FocusAssist.IsActive(false, FocusAssistProfile.Unknown, true, shellState));
    }

    [Theory]
    [InlineData(true, 0, true, FocusAssist.QunsAcceptsNotifications, false)]
    [InlineData(true, 1, true, FocusAssist.QunsAcceptsNotifications, true)]
    [InlineData(true, 2, true, FocusAssist.QunsAcceptsNotifications, true)]
    [InlineData(true, 0, true, FocusAssist.QunsQuietTime, false)]
    [InlineData(true, 0, true, FocusAssist.QunsBusy, false)]
    [InlineData(false, -1, true, FocusAssist.QunsQuietTime, true)]
    [InlineData(false, -1, true, FocusAssist.QunsBusy, true)]
    [InlineData(false, -1, true, FocusAssist.QunsAcceptsNotifications, false)]
    [InlineData(true, 1, false, 0, true)]
    [InlineData(true, 0, false, 0, false)]
    [InlineData(false, -1, false, 0, false)]
    [InlineData(false, 1, true, FocusAssist.QunsAcceptsNotifications, false)]
    public void Wnf_profile_wins_when_the_query_succeeds(
        bool wnfOk,
        int profile,
        bool shellOk,
        int shellState,
        bool active)
    {
        Assert.Equal(active, FocusAssist.IsActive(wnfOk, (FocusAssistProfile)profile, shellOk, shellState));
    }

    [Fact]
    public void Suppression_log_records_profile_and_shell_state_without_chat_text()
    {
        var snapshot = new FocusAssistSnapshot(true, true, FocusAssistProfile.PriorityOnly, true, FocusAssist.QunsBusy);
        Assert.Equal("focus-assist-suppressed wnf=PriorityOnly quns=2", FocusAssist.SuppressionLogLine(snapshot));
        var failed = new FocusAssistSnapshot(true, false, FocusAssistProfile.Unknown, true, FocusAssist.QunsQuietTime);
        Assert.Equal("focus-assist-suppressed wnf=unknown quns=6", FocusAssist.SuppressionLogLine(failed));
    }

    [Fact]
    public void Live_query_never_throws()
    {
        Exception? error = Record.Exception(() => FocusAssist.IsActive());
        Assert.Null(error);
        error = Record.Exception(() => FocusAssist.TryQueryQuietHours(out _));
        Assert.Null(error);
        error = Record.Exception(() => FocusAssist.TryQueryShellState(out _));
        Assert.Null(error);
    }
}
