using Xunit;

namespace MessengerDesktop.Tests;

public class PhotoCloseTests
{
    [Fact]
    public void The_pill_is_shown_only_while_the_viewer_is_open()
    {
        Assert.False(PhotoClose.PillVisible(viewerOpen: false));
        Assert.True(PhotoClose.PillVisible(viewerOpen: true));

        PhotoCloseDecision back = PhotoClose.FromBack(viewerOpen: true);
        Assert.True(back.CloseOverlay);
        Assert.True(back.HidePill);
        Assert.False(back.NavigateChat);
        Assert.False(PhotoClose.FromBack(viewerOpen: false).CloseOverlay);
    }

    [Theory]
    [InlineData(true, 0x25, true, false, false, true)]
    [InlineData(true, 0x1B, false, false, false, false)]
    [InlineData(true, 0x25, true, false, true, false)]
    [InlineData(true, 0x25, false, false, false, false)]
    [InlineData(false, 0x25, true, false, false, false)]
    [InlineData(false, 0x1B, false, false, false, false)]
    public void Alt_left_closes_the_open_viewer_and_escape_stays_native(bool open, int key, bool alt, bool control, bool shift, bool closes)
    {
        PhotoCloseDecision decision = PhotoClose.FromAltLeft(open, key, alt, control, shift);

        Assert.Equal(closes, decision.CloseOverlay);
        Assert.Equal(closes, decision.HidePill);
        Assert.False(decision.NavigateChat);
    }

    [Theory]
    [InlineData(true, 0x12, true, false, false)]
    [InlineData(false, 0x12, true, false, false)]
    [InlineData(true, 0x10, false, false, true)]
    [InlineData(false, 0x10, false, false, true)]
    [InlineData(true, 0x12, true, false, true)]
    [InlineData(false, 0x12, true, false, true)]
    [InlineData(true, 0x10, true, false, true)]
    [InlineData(false, 0x10, true, false, true)]
    [InlineData(true, 0x25, true, false, true)]
    [InlineData(false, 0x25, true, false, false)]
    [InlineData(true, 0x25, true, true, false)]
    public void Alt_shift_and_bare_alt_never_close_the_viewer(bool open, int key, bool alt, bool control, bool shift)
    {
        PhotoCloseDecision keys = PhotoClose.FromAltLeft(open, key, alt, control, shift);
        Assert.False(keys.CloseOverlay);
        Assert.False(keys.NavigateChat);

        PhotoCloseDecision mouse = PhotoClose.FromMouse(open, message: 0x0104, wParam: key);
        Assert.False(mouse.CloseOverlay);
        Assert.False(mouse.NavigateChat);
    }

    [Fact]
    public void Only_alt_left_with_the_viewer_open_is_intercepted()
    {
        PhotoCloseDecision open = PhotoClose.FromAltLeft(viewerOpen: true, virtualKey: 0x25, alt: true, control: false, shift: false);
        Assert.True(open.CloseOverlay);
        Assert.False(open.NavigateChat);

        Assert.False(PhotoClose.FromAltLeft(viewerOpen: false, virtualKey: 0x25, alt: true, control: false, shift: false).CloseOverlay);
        Assert.False(PhotoClose.FromMouse(viewerOpen: true, message: 0x0104, wParam: 0x12).CloseOverlay);
    }

    [Fact]
    public void Mouse_back_closes_an_open_viewer_and_is_ignored_when_it_is_closed()
    {
        nint back = (nint)(1 << 16);
        nint forward = (nint)(2 << 16);

        PhotoCloseDecision open = PhotoClose.FromMouse(viewerOpen: true, message: 0x020B, wParam: back);
        Assert.True(open.CloseOverlay);
        Assert.True(open.HidePill);
        Assert.False(open.NavigateChat);

        Assert.False(PhotoClose.FromMouse(viewerOpen: false, message: 0x020B, wParam: back).CloseOverlay);
        Assert.False(PhotoClose.FromMouse(viewerOpen: true, message: 0x020B, wParam: forward).CloseOverlay);
    }

    [Theory]
    [InlineData(1280, 16, 40, "left")]
    [InlineData(1280, 1100, 48, "right")]
    [InlineData(400, 180, 40, "right")]
    public void Close_control_side_follows_its_center(int viewWidth, double x, double width, string side)
    {
        var close = new PhotoCloseRect(x, 12, width, 40);

        Assert.Equal(side, PhotoPillLayout.Side(viewWidth, close));
    }

    [Fact]
    public void A_missing_close_control_is_none_and_the_pill_stays_top_left()
    {
        var missing = new PhotoCloseRect(0, 0, 0, 0);

        Assert.Equal("none", PhotoPillLayout.Side(1280, missing));
        PhotoPillBox pill = PhotoPillLayout.Place(1280, 800, 220, 36, margin: 12, gap: 12, missing);

        Assert.Equal(12, pill.X);
        Assert.Equal(12, pill.Y);
        Assert.Equal(220, pill.Width);
        Assert.Equal(36, pill.Height);
    }

    [Fact]
    public void A_right_close_control_keeps_the_pill_at_the_far_top_left()
    {
        var close = new PhotoCloseRect(1200, 8, 40, 40);

        PhotoPillBox pill = PhotoPillLayout.Place(1280, 800, 220, 36, margin: 12, gap: 12, close);

        Assert.Equal("right", PhotoPillLayout.Side(1280, close));
        Assert.Equal(12, pill.X);
        Assert.Equal(12, pill.Y);
        Assert.Equal(220, pill.Width);
        Assert.False(PhotoPillLayout.Overlaps(pill.X, pill.Y, pill.Width, pill.Height, close, gap: 12));
    }

    [Fact]
    public void A_left_close_control_places_the_pill_on_its_right_with_a_gap()
    {
        var close = new PhotoCloseRect(16, 12, 40, 40);

        PhotoPillBox pill = PhotoPillLayout.Place(1280, 800, 220, 36, margin: 12, gap: 12, close);

        Assert.Equal("left", PhotoPillLayout.Side(1280, close));
        Assert.Equal(68, pill.X);
        Assert.Equal(12, pill.Y);
        Assert.Equal(220, pill.Width);
        Assert.False(PhotoPillLayout.Overlaps(pill.X, pill.Y, pill.Width, pill.Height, close, gap: 12));
    }

    [Fact]
    public void A_left_close_control_keeps_the_gap_when_the_pill_runs_past_the_window()
    {
        var close = new PhotoCloseRect(8, 8, 40, 32);

        PhotoPillBox pill = PhotoPillLayout.Place(200, 400, 200, 36, margin: 12, gap: 12, close);

        Assert.Equal(60, pill.X);
        Assert.Equal(8, pill.Y);
        Assert.Equal(200, pill.Width);
        Assert.False(PhotoPillLayout.Overlaps(pill.X, pill.Y, pill.Width, pill.Height, close, gap: 12));
    }

    [Fact]
    public void A_right_close_control_that_the_pill_would_cover_shortens_the_pill()
    {
        var close = new PhotoCloseRect(180, 10, 36, 36);

        PhotoPillBox pill = PhotoPillLayout.Place(300, 400, 200, 36, margin: 12, gap: 12, close);

        Assert.Equal("right", PhotoPillLayout.Side(300, close));
        Assert.Equal(12, pill.X);
        Assert.Equal(12, pill.Y);
        Assert.Equal(156, pill.Width);
        Assert.False(PhotoPillLayout.Overlaps(pill.X, pill.Y, pill.Width, pill.Height, close, gap: 12));
    }

    [Fact]
    public void Trace_lines_carry_the_side_and_nothing_else()
    {
        Assert.Equal("photo-viewer open side=left", PhotoViewerTrace.Line(true, "left"));
        Assert.Equal("photo-viewer close side=right", PhotoViewerTrace.Line(false, "right"));
        Assert.Equal("photo-viewer open side=none", PhotoViewerTrace.Line(true, "https://cdn.example/photo.jpg"));
        Assert.Equal(12, PhotoPillLayout.GapPixels(96));
    }

    [Fact]
    public void Viewer_message_keeps_side_and_rect_and_drops_page_text()
    {
        const string json = """
            {"type":"messenger-photo-viewer","open":true,"closeSide":"left","closeRect":{"x":16,"y":12,"w":40,"h":40},"src":"https://cdn.example/secret.jpg","name":"Ada"}
            """;

        Assert.True(PhotoViewerMessage.TryRead(json, out PhotoViewerReport report));
        Assert.True(report.Open);
        Assert.Equal("left", report.CloseSide);
        Assert.Equal(16, report.Rect.X);
        Assert.Equal(40, report.Rect.Width);
        Assert.False(PhotoViewerMessage.TryRead("messenger-reel-ready", out _));
    }
}
