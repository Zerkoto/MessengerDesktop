using Xunit;

namespace MessengerDesktop.Tests;

public class NotificationAlertPolicyTests
{
    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, false, true)]
    [InlineData(false, true, true, true)]
    [InlineData(true, false, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, false)]
    public void Background_chat_audio_mutes_for_focus_assist_or_tray_mute(
        bool windowIsForeground,
        bool focusAssistOrDndActive,
        bool trayMuted,
        bool muted)
    {
        Assert.Equal(
            muted,
            NotificationAlertPolicy.ShouldMuteChatAudio(windowIsForeground, focusAssistOrDndActive, trayMuted));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Popups_are_skipped_only_while_focus_assist_or_dnd_is_active(bool focusAssistOrDndActive, bool show)
    {
        Assert.Equal(show, NotificationAlertPolicy.ShouldShowPopup(focusAssistOrDndActive));
    }

    [Fact]
    public void Host_does_not_play_a_system_sound_and_toast_audio_stays_silent()
    {
        Assert.False(NotificationAlertPolicy.HostPlaysSystemSound);
        Assert.True(NotificationAlertPolicy.ToastAudioSilent);
    }

    [Fact]
    public void OsToast_silences_windows_audio_and_the_host_ding_is_gone()
    {
        string root = RepoRoot();
        string osToast = File.ReadAllText(Path.Combine(root, "OsToast.cs"));
        string program = File.ReadAllText(Path.Combine(root, "Program.cs"));

        Assert.Contains("builder.AddAudio(new ToastAudio { Silent = true })", osToast, StringComparison.Ordinal);
        Assert.DoesNotContain("NotificationSound", program, StringComparison.Ordinal);
        Assert.DoesNotContain("SystemSounds.Asterisk", program, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(root, "NotificationSound.cs")));
        Assert.Contains("browser.CoreWebView2.IsMuted", program, StringComparison.Ordinal);
        Assert.DoesNotContain("current.View.CoreWebView2.IsMuted = NotificationAlertPolicy", program, StringComparison.Ordinal);
    }

    private static string RepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OsToast.cs"))
                && File.Exists(Path.Combine(directory.FullName, "Program.cs")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("MessengerDesktop sources were not found above the test output.");
    }
}
