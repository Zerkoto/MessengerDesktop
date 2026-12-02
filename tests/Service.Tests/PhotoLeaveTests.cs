using Xunit;

namespace MessengerDesktop.Tests;

public class PhotoLeaveTests
{
    private static readonly Uri Chat = new("https://www.facebook.com/messages/t/99887766");
    private static readonly Uri E2ee = new("https://www.facebook.com/messages/e2ee/t/11223344");

    [Fact]
    public void A_photo_like_page_leaves_the_chat_and_the_trace_has_no_query_or_id()
    {
        PhotoLeaveDecision decision = PhotoLeave.Decide(Chat, new Uri("https://www.facebook.com/photo/?fbid=12345&set=secret"));

        Assert.Equal(PhotoLeaveKind.LeftChat, decision.Kind);
        Assert.Equal("photo-left-chat path=/photo", decision.Trace);
        Assert.DoesNotContain("12345", decision.Trace);
        Assert.DoesNotContain("fbid", decision.Trace);
        Assert.DoesNotContain("99887766", decision.Trace);
        Assert.DoesNotContain("?", decision.Trace);
    }

    [Fact]
    public void The_feed_leaves_the_chat_and_a_numeric_segment_is_redacted()
    {
        PhotoLeaveDecision feed = PhotoLeave.Decide(Chat, new Uri("https://www.facebook.com/?sk=h_chr"));
        Assert.Equal(PhotoLeaveKind.LeftChat, feed.Kind);
        Assert.Equal("photo-left-chat path=/", feed.Trace);
        Assert.DoesNotContain("h_chr", feed.Trace!);

        PhotoLeaveDecision photo = PhotoLeave.Decide(E2ee, new Uri("https://www.facebook.com/photo/998877665544/extra"));
        Assert.Equal(PhotoLeaveKind.LeftChat, photo.Kind);
        Assert.Equal("photo-left-chat path=/photo/{id}", photo.Trace);
        Assert.DoesNotContain("998877665544", photo.Trace!);
        Assert.DoesNotContain("11223344", photo.Trace!);
    }

    [Theory]
    [InlineData("https://www.facebook.com/reel/123")]
    [InlineData("https://www.facebook.com/share/r/abc")]
    [InlineData("https://www.facebook.com/messages/t/445566")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/778899")]
    public void Reels_shares_and_other_chats_are_not_this_return_path(string target)
    {
        PhotoLeaveDecision decision = PhotoLeave.Decide(Chat, new Uri(target));

        Assert.Equal(PhotoLeaveKind.Stay, decision.Kind);
        Assert.Null(decision.Trace);
    }

    [Theory]
    [InlineData("https://www.facebook.com/login.php?next=/secret", "photo-unhandled path=/login.php")]
    [InlineData("https://www.facebook.com/checkpoint/1501092823525282/", "photo-unhandled path=/checkpoint/{id}")]
    [InlineData("https://www.facebook.com/login/checkpoint/", "photo-unhandled path=/login/checkpoint")]
    public void Sign_in_pages_are_traced_and_not_treated_as_a_photo_leave(string target, string line)
    {
        PhotoLeaveDecision decision = PhotoLeave.Decide(Chat, new Uri(target));

        Assert.Equal(PhotoLeaveKind.Unhandled, decision.Kind);
        Assert.Equal(line, decision.Trace);
        Assert.DoesNotContain("secret", decision.Trace!);
        Assert.DoesNotContain("1501092823525282", decision.Trace!);
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc")]
    [InlineData("https://www.facebook.com.evil.com/photo")]
    [InlineData("http://www.facebook.com/photo/1")]
    [InlineData("https://m.facebook.com/photo/1")]
    public void Pages_outside_www_facebook_com_are_never_a_photo_leave(string target)
    {
        PhotoLeaveDecision decision = PhotoLeave.Decide(Chat, new Uri(target));

        Assert.Equal(PhotoLeaveKind.Stay, decision.Kind);
        Assert.Null(decision.Trace);
    }

    [Fact]
    public void A_page_that_did_not_start_on_a_chat_is_left_alone()
    {
        var feed = new Uri("https://www.facebook.com/");
        PhotoLeaveDecision decision = PhotoLeave.Decide(feed, new Uri("https://www.facebook.com/photo/1"));

        Assert.Equal(PhotoLeaveKind.Stay, decision.Kind);
        Assert.Null(decision.Trace);
    }

    [Fact]
    public void Go_back_is_used_only_when_the_previous_entry_is_the_saved_chat()
    {
        var saved = new Uri("https://www.facebook.com/messages/t/99887766?mid=secret");
        var same = new Uri("https://www.facebook.com/messages/t/99887766");
        var other = new Uri("https://www.facebook.com/photo/1");

        Assert.True(PhotoLeave.PreferGoBack(canGoBack: true, previous: same, saved: saved));
        Assert.False(PhotoLeave.PreferGoBack(canGoBack: true, previous: other, saved: saved));
        Assert.False(PhotoLeave.PreferGoBack(canGoBack: false, previous: same, saved: saved));
        Assert.Equal("photo-return method=goback", PhotoLeave.ReturnLine(goBack: true));
        Assert.Equal("photo-return method=navigate", PhotoLeave.ReturnLine(goBack: false));
        Assert.DoesNotContain("99887766", PhotoLeave.ReturnLine(goBack: true));
    }

    [Fact]
    public void History_json_yields_the_previous_entry_and_nothing_when_it_is_missing()
    {
        const string json = """
            {"currentIndex":1,"entries":[{"url":"https://www.facebook.com/messages/t/42?foo=1"},{"url":"https://www.facebook.com/"}]}
            """;

        Uri? previous = PhotoLeave.PreviousEntry(json);
        Assert.NotNull(previous);
        Assert.Equal("/messages/t/42", previous!.AbsolutePath);

        Assert.Null(PhotoLeave.PreviousEntry("""{"currentIndex":0,"entries":[{"url":"https://www.facebook.com/"}]}"""));
        Assert.Null(PhotoLeave.PreviousEntry("not json"));
        Assert.Null(PhotoLeave.PreviousEntry(null));
    }

    [Fact]
    public void Away_from_chat_the_pill_stays_top_left_unless_the_viewer_reported_a_left_close()
    {
        var left = new PhotoCloseRect(16, 12, 40, 40);
        var right = new PhotoCloseRect(1200, 8, 40, 40);

        Assert.Equal(left, PhotoLeave.PlacementRect(awayFromChat: true, closeSide: "left", reported: left));
        Assert.False(PhotoLeave.PlacementRect(awayFromChat: true, closeSide: "right", reported: right).HasSize);
        Assert.False(PhotoLeave.PlacementRect(awayFromChat: true, closeSide: "none", reported: default).HasSize);
        Assert.Equal(right, PhotoLeave.PlacementRect(awayFromChat: false, closeSide: "right", reported: right));
    }

    [Theory]
    [InlineData(true, 0x25, true, false, false, true)]
    [InlineData(true, 0x25, true, false, true, false)]
    [InlineData(true, 0x12, true, false, false, false)]
    [InlineData(true, 0x10, false, false, true, false)]
    [InlineData(true, 0x12, true, false, true, false)]
    [InlineData(false, 0x25, true, false, false, false)]
    public void Alt_left_returns_from_a_left_chat_and_alt_shift_does_not(bool away, int key, bool alt, bool control, bool shift, bool returns)
    {
        Assert.Equal(returns, PhotoLeave.FromAltLeft(away, key, alt, control, shift));
        Assert.Equal(away, PhotoLeave.FromMouse(away, message: 0x020B, wParam: (nint)(1 << 16)));
        Assert.False(PhotoLeave.FromMouse(away, message: 0x0104, wParam: 0x12));
    }
}
