using Xunit;

namespace MessengerDesktop.Tests;

public class FacebookPhotoLinksTests
{
    [Theory]
    [InlineData("https://www.facebook.com/photo/?fbid=100")]
    [InlineData("https://www.facebook.com/photo/?fbid=100&set=a.5")]
    [InlineData("https://www.facebook.com/photo.php?fbid=100")]
    [InlineData("https://www.facebook.com/photo.php?set=a.5&fbid=100")]
    [InlineData("https://www.facebook.com/photo?fbid=100")]
    [InlineData("https://WWW.FACEBOOK.COM/photo?FBID=100")]
    [InlineData("https://www.facebook.com/messenger_media/?thread_id=t1&attachment_id=a2")]
    [InlineData("https://www.facebook.com/messenger_media?attachment_id=a2&thread_id=t1&message_id=m3")]
    [InlineData("https://www.facebook.com/messages/media_viewer/?thread_id=t1&attachment_id=a2")]
    [InlineData("https://www.facebook.com/messages/media_viewer/123")]
    [InlineData("https://www.facebook.com/media/set/?set=a.1")]
    [InlineData("https://www.facebook.com/media/set/a.1/")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/555/photos/9")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/555/photo/9")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/555/media_viewer/1")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/555/media/1")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/555/messenger_media/1")]
    [InlineData("https://facebook.com/photo?fbid=7")]
    [InlineData("https://m.facebook.com/photo?fbid=8")]
    [InlineData("https://web.facebook.com/photo.php?fbid=9")]
    [InlineData("https://www.facebook.com:443/photo?fbid=10")]
    public void Photo_viewer_patterns_match(string value)
    {
        Assert.True(FacebookPhotoLinks.IsPhoto(new Uri(value)));
    }

    [Theory]
    [InlineData("https://www.facebook.com/messages/t/123")]
    [InlineData("https://www.facebook.com/messages/t/123/")]
    [InlineData("https://www.facebook.com/messages/t/123?mid=9")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/456")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/456/")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/456?fbid=1")]
    [InlineData("https://www.facebook.com/messages/e2ee/t/456/settings")]
    [InlineData("https://www.facebook.com/messages/t/123/photos/9")]
    [InlineData("https://www.facebook.com/reel/1")]
    [InlineData("https://www.facebook.com/reel/1/")]
    [InlineData("https://www.facebook.com/share/r/abc")]
    [InlineData("https://www.facebook.com/login")]
    [InlineData("https://www.facebook.com/login.php")]
    [InlineData("https://www.facebook.com/login/")]
    [InlineData("https://www.facebook.com/checkpoint/")]
    [InlineData("https://www.facebook.com/checkpoint/block/")]
    [InlineData("https://www.facebook.com/marketplace/")]
    [InlineData("https://www.facebook.com/marketplace/item/1")]
    [InlineData("https://www.facebook.com/profile.php?id=4")]
    [InlineData("https://www.facebook.com/zuck")]
    [InlineData("https://www.facebook.com/photo")]
    [InlineData("https://www.facebook.com/photo/")]
    [InlineData("https://www.facebook.com/photo.php")]
    [InlineData("https://www.facebook.com/photos/1")]
    [InlineData("https://www.facebook.com/messenger_media/?thread_id=t1")]
    [InlineData("https://www.facebook.com/messenger_media/?attachment_id=a2")]
    [InlineData("https://www.facebook.com.evil.com/photo?fbid=1")]
    [InlineData("https://facebook.com@evil.com/photo?fbid=1")]
    [InlineData("https://www.facebook.com.evil.com/photo/?fbid=1")]
    [InlineData("http://www.facebook.com/photo?fbid=1")]
    [InlineData("https://www.facebook.com:444/photo?fbid=1")]
    [InlineData("https://notfacebook.com/photo?fbid=1")]
    [InlineData("https://instagram.com/photo?fbid=1")]
    [InlineData("https://www.messenger.com/photo?fbid=1")]
    [InlineData("https://scontent.xx.fbcdn.net/photo?fbid=1")]
    [InlineData("https://x.com/jack/status/20/photo/1")]
    public void Chats_reels_shares_and_lookalikes_do_not_match(string value)
    {
        Assert.False(FacebookPhotoLinks.IsPhoto(new Uri(value)));
    }

    [Fact]
    public void Missing_uri_is_not_a_photo()
    {
        Assert.False(FacebookPhotoLinks.IsPhoto(null));
    }
}
