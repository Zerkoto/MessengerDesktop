using Xunit;

namespace MessengerDesktop.Tests;

public class PhotoCoverTests
{
    private static readonly Uri Chat = new("https://www.facebook.com/messages/t/123/?mid=1");
    private static readonly Uri SameChat = new("https://www.facebook.com/messages/t/123/?mid=2");
    private static readonly Uri OtherChat = new("https://www.facebook.com/messages/e2ee/t/999/");
    private static readonly Uri Photo = new("https://www.facebook.com/photo/?fbid=5");
    private static readonly Uri Reel = new("https://www.facebook.com/reel/5");
    private static readonly Uri Login = new("https://www.facebook.com/login.php");

    [Fact]
    public void Open_cover_is_only_a_user_leaving_a_chat_for_another_facebook_page()
    {
        Assert.True(PhotoCoverPolicy.CoverOpen(userInitiated: true, redirected: false, PhotoLeave.Decide(Chat, Photo).Kind));
        Assert.False(PhotoCoverPolicy.CoverOpen(userInitiated: false, redirected: false, PhotoLeaveKind.LeftChat));
        Assert.False(PhotoCoverPolicy.CoverOpen(userInitiated: true, redirected: true, PhotoLeaveKind.LeftChat));
        Assert.False(PhotoCoverPolicy.CoverOpen(userInitiated: true, redirected: false, PhotoLeave.Decide(Chat, SameChat).Kind));
        Assert.False(PhotoCoverPolicy.CoverOpen(userInitiated: true, redirected: false, PhotoLeave.Decide(Chat, Reel).Kind));
        Assert.False(PhotoCoverPolicy.CoverOpen(userInitiated: true, redirected: false, PhotoLeave.Decide(Chat, Login).Kind));
        Assert.False(PhotoCoverPolicy.CoverOpen(userInitiated: true, redirected: false, PhotoLeaveKind.Stay));
    }

    [Fact]
    public void Snapshot_is_kept_only_when_the_view_size_and_dpi_still_match()
    {
        Assert.True(PhotoCoverPolicy.KeepSnapshot(800, 600, 96, 800, 600, 96));
        Assert.False(PhotoCoverPolicy.KeepSnapshot(800, 600, 96, 801, 600, 96));
        Assert.False(PhotoCoverPolicy.KeepSnapshot(800, 600, 96, 800, 600, 144));
        Assert.False(PhotoCoverPolicy.KeepSnapshot(0, 600, 96, 0, 600, 96));
        Assert.False(PhotoCoverPolicy.KeepSnapshot(800, 600, 0, 800, 600, 0));
    }

    [Fact]
    public void Return_uses_the_snapshot_only_when_it_has_arrived_and_still_matches()
    {
        Assert.True(PhotoCoverPolicy.UseSnapshot(captured: true, geometryMatches: true, sameChat: true));
        Assert.False(PhotoCoverPolicy.UseSnapshot(captured: false, geometryMatches: true, sameChat: true));
        Assert.False(PhotoCoverPolicy.UseSnapshot(captured: true, geometryMatches: false, sameChat: true));
        Assert.False(PhotoCoverPolicy.UseSnapshot(captured: true, geometryMatches: true, sameChat: false));
    }

    [Fact]
    public void Snapshot_trace_is_milliseconds_and_a_boolean()
    {
        Assert.Equal("photo-cover snapshot ms=42 ok=true", PhotoCoverPolicy.SnapshotLine(42, true));
        Assert.Equal("photo-cover snapshot ms=0 ok=false", PhotoCoverPolicy.SnapshotLine(-8, false));
        string line = PhotoCoverPolicy.SnapshotLine(700, false);
        Assert.DoesNotContain("http", line, StringComparison.Ordinal);
        Assert.DoesNotContain("/", line, StringComparison.Ordinal);
    }

    [Fact]
    public void A_different_chat_discards_the_snapshot_and_the_same_path_does_not()
    {
        Assert.True(PhotoCoverPolicy.SameChat(Chat, SameChat));
        Assert.False(PhotoCoverPolicy.SameChat(Chat, OtherChat));
        Assert.False(PhotoCoverPolicy.SameChat(Chat, Photo));
        Assert.False(PhotoCoverPolicy.LandedElsewhere(Chat, Photo));
        Assert.False(PhotoCoverPolicy.LandedElsewhere(Chat, SameChat));
        Assert.True(PhotoCoverPolicy.LandedElsewhere(Chat, OtherChat));
    }

    [Fact]
    public void Open_cover_hides_after_the_photo_dom_settles_and_ignores_chat_content()
    {
        var session = new PhotoCoverSession();
        session.Show(PhotoCoverKind.Open, 0);
        session.NoteContent();
        session.NoteDom(1_000, matches: true);
        Assert.Null(session.Poll(1_000 + PhotoCoverPolicy.SettleMs - 1));
        Assert.Equal("dom", session.Poll(1_000 + PhotoCoverPolicy.SettleMs));
    }

    [Fact]
    public void Return_cover_can_hide_when_chat_content_arrives_after_the_dom()
    {
        var session = new PhotoCoverSession();
        session.Show(PhotoCoverKind.Return, 0);
        session.NoteContent();
        Assert.Null(session.Poll(40));
        session.NoteDom(1_000, matches: true);
        Assert.Null(session.Poll(1_000 + PhotoCoverPolicy.ContentGraceMs - 1));
        Assert.Equal("dom", session.Poll(1_000 + PhotoCoverPolicy.ContentGraceMs));
    }

    [Fact]
    public void Return_cover_still_hides_on_settle_when_no_chat_content_arrives()
    {
        var session = new PhotoCoverSession();
        session.Show(PhotoCoverKind.Return, 0);
        session.NoteDom(2_000, matches: false);
        Assert.Null(session.Poll(2_000 + PhotoCoverPolicy.SettleMs));
        session.NoteDom(2_000, matches: true);
        Assert.Equal("dom", session.Poll(2_000 + PhotoCoverPolicy.SettleMs));
    }

    [Fact]
    public void Cover_hides_at_the_hard_timeout_even_without_a_dom_event()
    {
        var session = new PhotoCoverSession();
        session.Show(PhotoCoverKind.Open, 100);
        Assert.Null(session.Poll(100 + PhotoCoverPolicy.TimeoutMs - 1));
        Assert.Equal("timeout", session.Poll(100 + PhotoCoverPolicy.TimeoutMs));
        Assert.Equal(5_000, PhotoCoverPolicy.TimeoutMs);
    }

    [Fact]
    public void A_new_document_waits_for_its_own_dom_before_the_cover_hides()
    {
        var session = new PhotoCoverSession();
        session.Show(PhotoCoverKind.Open, 0);
        session.NoteDom(100, matches: true);
        session.NoteDocument();
        Assert.Null(session.Poll(100 + PhotoCoverPolicy.SettleMs));
        session.NoteDom(1_000, matches: true);
        Assert.Equal("dom", session.Poll(1_000 + PhotoCoverPolicy.SettleMs));
    }

    [Fact]
    public void A_second_dom_does_not_move_the_settle_clock()
    {
        var session = new PhotoCoverSession();
        session.Show(PhotoCoverKind.Open, 0);
        session.NoteDom(100, matches: true);
        session.NoteDom(5_000, matches: true);
        Assert.Equal("dom", session.Poll(100 + PhotoCoverPolicy.SettleMs));
    }
}
