using Xunit;

namespace MessengerDesktop.Tests;

public class PhotoTimingTests
{
    private long now;

    private PhotoTiming Clock() => new(() => now);

    [Fact]
    public void Open_line_is_milliseconds_from_the_leaving_navigation_and_uses_the_latest_page()
    {
        PhotoTiming timing = Clock();
        now = 1_000;
        timing.BeginOpen();

        now = 1_040;
        Assert.Null(timing.MarkOpenSource(chatPage: false));
        now = 1_080;
        Assert.Null(timing.MarkOpenSource(chatPage: false));
        now = 1_500;
        Assert.Null(timing.MarkOpenSource(chatPage: true));
        now = 1_700;
        Assert.Null(timing.MarkOpenDom(chatPage: false));
        Assert.Null(timing.MarkOpenDom(chatPage: true));
        now = 2_000;

        Assert.Equal("photo-timing open source=80 dom=700 done=1000", timing.MarkOpenDone(chatPage: false));
        Assert.Null(timing.MarkOpenDone(chatPage: false));
        Assert.DoesNotContain("http", "photo-timing open source=80 dom=700 done=1000", StringComparison.Ordinal);
    }

    [Fact]
    public void Open_line_waits_until_source_dom_and_completion_have_all_arrived()
    {
        PhotoTiming timing = Clock();
        now = 0;
        timing.BeginOpen();
        now = 40;
        Assert.Null(timing.MarkOpenDone(chatPage: true));
        now = 50;
        Assert.Null(timing.MarkOpenDone(chatPage: false));
        now = 80;
        Assert.Null(timing.MarkOpenSource(chatPage: false));
        now = 120;

        Assert.Equal("photo-timing open source=80 dom=120 done=50", timing.MarkOpenDom(chatPage: false));
    }

    [Fact]
    public void A_second_open_does_not_move_the_clock_until_the_first_line_is_logged()
    {
        PhotoTiming timing = Clock();
        now = 1_000;
        timing.BeginOpen();
        now = 1_100;
        timing.MarkOpenSource(chatPage: false);
        now = 5_000;
        timing.BeginOpen();
        now = 1_200;
        timing.MarkOpenDom(chatPage: false);
        now = 1_300;

        Assert.Equal("photo-timing open source=100 dom=200 done=300", timing.MarkOpenDone(chatPage: false));
    }

    [Fact]
    public void Return_line_names_only_goback_or_navigate_and_times_the_chat_page()
    {
        PhotoTiming timing = Clock();
        now = 5_000;
        timing.BeginReturn();
        Assert.Null(timing.SetReturnMethod("https://www.facebook.com/messages/t/99887766?x=1"));
        now = 5_100;
        Assert.Null(timing.SetReturnMethod("navigate"));
        now = 5_200;
        Assert.Null(timing.MarkReturnNavigation(chatPage: false));
        now = 5_900;
        Assert.Null(timing.MarkReturnNavigation(chatPage: true));
        now = 5_300;
        Assert.Null(timing.MarkReturnSource(chatPage: false));
        now = 5_400;
        Assert.Null(timing.MarkReturnSource(chatPage: true));
        now = 5_800;
        Assert.Null(timing.MarkReturnSource(chatPage: true));
        now = 7_000;
        Assert.Null(timing.MarkReturnDom(chatPage: false));
        Assert.Null(timing.MarkReturnDom(chatPage: true));
        now = 7_500;

        string line = timing.MarkReturnDone(chatPage: true)!;
        Assert.Equal("photo-timing return method=navigate start=200 source=400 dom=2000 done=2500", line);
        Assert.DoesNotContain("99887766", line, StringComparison.Ordinal);
        Assert.DoesNotContain("http", line, StringComparison.Ordinal);
        Assert.DoesNotContain("?", line, StringComparison.Ordinal);
        Assert.Null(timing.MarkReturnDone(chatPage: true));
    }

    [Fact]
    public void Return_line_is_emitted_when_the_method_arrives_last()
    {
        PhotoTiming timing = Clock();
        now = 0;
        timing.BeginReturn();
        now = 10;
        timing.MarkReturnNavigation(chatPage: true);
        now = 20;
        timing.MarkReturnSource(chatPage: true);
        now = 30;
        timing.MarkReturnDom(chatPage: true);
        now = 40;
        Assert.Null(timing.MarkReturnDone(chatPage: true));

        Assert.Equal("photo-timing return method=goback start=10 source=20 dom=30 done=40", timing.SetReturnMethod("goback"));
    }

    [Fact]
    public void Cover_lines_are_milliseconds_only_and_reject_a_url_or_path()
    {
        PhotoTiming timing = Clock();
        now = 1_000;
        timing.BeginOpen();
        now = 1_040;
        Assert.Null(timing.CoverShown("https://www.facebook.com/photo"));
        Assert.Equal("photo-cover show reason=open ms=40", timing.CoverShown("open"));
        now = 5_000;
        timing.BeginReturn();
        now = 5_019;
        Assert.Equal("photo-cover show reason=return ms=19", timing.CoverShown("return"));
        now = 7_200;
        Assert.Null(timing.CoverHidden("/messages/t/123", 5_019));
        Assert.Equal("photo-cover hide reason=dom covered=2181", timing.CoverHidden("dom", 5_019));
        Assert.Equal("photo-cover hide reason=timeout covered=0", timing.CoverHidden("timeout", 7_200));
        Assert.Null(timing.CoverHidden("dom", -1));
    }

    [Fact]
    public void A_backwards_clock_does_not_produce_a_negative_duration()
    {
        PhotoTiming timing = Clock();
        now = 100;
        timing.BeginOpen();
        now = 50;
        timing.MarkOpenSource(chatPage: false);
        timing.MarkOpenDom(chatPage: false);

        Assert.Equal("photo-timing open source=0 dom=0 done=0", timing.MarkOpenDone(chatPage: false));
    }
}
