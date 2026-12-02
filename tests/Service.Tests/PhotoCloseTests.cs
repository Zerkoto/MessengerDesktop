using Xunit;

namespace MessengerDesktop.Tests;

public class PhotoCloseTests
{
    private static readonly Uri Chat = new("https://www.facebook.com/messages/t/42?mid=7");
    private static readonly Uri Photo = new("https://www.facebook.com/photo/?fbid=99");

    [Fact]
    public void The_pill_is_shown_only_while_a_photo_is_open()
    {
        Assert.False(PhotoClose.PillVisible(photoOpen: false));

        PhotoOpenDecision open = PhotoOpen.Decide(Chat, Photo, overlayBusy: false);
        Assert.True(open.Intercept);
        Assert.True(PhotoClose.PillVisible(photoOpen: true));

        PhotoCloseDecision back = PhotoClose.FromBack(photoOpen: true);
        Assert.True(back.CloseOverlay);
        Assert.True(back.HidePill);
        Assert.False(back.NavigateChat);
        Assert.Equal(Chat.AbsoluteUri, open.ReturnChat!.AbsoluteUri);
        Assert.False(PhotoClose.PillVisible(photoOpen: false));
    }

    [Theory]
    [InlineData(0x1B, false, false, false, true)]
    [InlineData(0x25, true, false, false, true)]
    [InlineData(0x25, true, false, true, false)]
    [InlineData(0x25, false, false, false, false)]
    [InlineData(0x1B, false, true, false, false)]
    [InlineData(0x1B, true, false, false, false)]
    public void Back_keys_close_an_open_photo_and_do_nothing_in_the_chat(int key, bool alt, bool control, bool shift, bool closes)
    {
        PhotoCloseDecision open = PhotoClose.FromKey(photoOpen: true, key, alt, control, shift);
        PhotoCloseDecision chat = PhotoClose.FromKey(photoOpen: false, key, alt, control, shift);

        Assert.Equal(closes, open.CloseOverlay);
        Assert.Equal(closes, open.HidePill);
        Assert.False(open.NavigateChat);
        Assert.False(chat.CloseOverlay);
        Assert.False(chat.HidePill);
        Assert.False(chat.NavigateChat);
    }

    [Fact]
    public void Mouse_back_closes_an_open_photo_and_leaves_the_chat_alone()
    {
        nint back = (nint)(1 << 16);
        nint forward = (nint)(2 << 16);

        PhotoCloseDecision open = PhotoClose.FromMouse(photoOpen: true, message: 0x020B, wParam: back);
        Assert.True(open.CloseOverlay);
        Assert.True(open.HidePill);
        Assert.False(open.NavigateChat);

        Assert.False(PhotoClose.FromMouse(photoOpen: false, message: 0x020B, wParam: back).CloseOverlay);
        Assert.False(PhotoClose.FromMouse(photoOpen: true, message: 0x020B, wParam: forward).CloseOverlay);
        Assert.False(PhotoClose.FromMouse(photoOpen: true, message: 0x0201, wParam: back).CloseOverlay);
    }

    [Fact]
    public void A_normal_window_keeps_the_full_pill_in_the_top_left()
    {
        int clearance = PhotoPillLayout.CloseClearancePixels(96);
        (int x, int y, int width, int height) = PhotoPillLayout.Place(1280, 800, 220, 36, margin: 12, deviceDpi: 96);

        Assert.Equal(12, x);
        Assert.Equal(12, y);
        Assert.Equal(220, width);
        Assert.Equal(36, height);
        Assert.True(x + width <= 1280 - clearance);
    }

    [Fact]
    public void A_wide_pill_stops_before_the_top_right_close_control()
    {
        int dpi = 192;
        int margin = OverlayBackPill.MarginPixels(dpi);
        int height = OverlayBackPill.HeightPixels(dpi);
        int clearance = PhotoPillLayout.CloseClearancePixels(dpi);

        (int x, int y, int width, int placedHeight) = PhotoPillLayout.Place(520, 400, 500, height, margin, dpi);

        Assert.Equal(margin, x);
        Assert.Equal(margin, y);
        Assert.Equal(height, placedHeight);
        Assert.True(width < 500);
        Assert.True(width > 0);
        Assert.True(x + width <= 520 - clearance);
    }
}
