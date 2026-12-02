namespace MessengerDesktop;

// Photo viewer URLs opened from a chat. Add a route when a click lands on a
// path that is not listed. These shapes are guesses until a click confirms them.
internal static class FacebookPhotoLinks
{
    private enum PhotoQuery
    {
        None,
        Fbid,
        ThreadAndAttachment
    }

    // Prefix matches the path itself or that path plus a slash and more.
    // E2eeMedia matches /messages/e2ee/t/{thread}/{segment}/... for a media segment.
    private readonly record struct PhotoRoute(string Path, PhotoQuery Query, bool Prefix, bool E2eeMedia);

    // Media names under an encrypted thread. A bare /messages/e2ee/t/{id} is the chat.
    private static readonly string[] E2eeMediaSegments =
    [
        "photo",
        "photos",
        "media",
        "media_viewer",
        "messenger_media"
    ];

    private static readonly PhotoRoute[] Routes =
    [
        new("/photo", PhotoQuery.Fbid, Prefix: false, E2eeMedia: false),
        new("/photo/", PhotoQuery.Fbid, Prefix: false, E2eeMedia: false),
        new("/photo.php", PhotoQuery.Fbid, Prefix: false, E2eeMedia: false),
        new("/photo.php/", PhotoQuery.Fbid, Prefix: false, E2eeMedia: false),
        new("/messenger_media", PhotoQuery.ThreadAndAttachment, Prefix: true, E2eeMedia: false),
        new("/messages/media_viewer", PhotoQuery.None, Prefix: true, E2eeMedia: false),
        new("/media/set", PhotoQuery.None, Prefix: true, E2eeMedia: false),
        new("/messages/e2ee/t/", PhotoQuery.None, Prefix: false, E2eeMedia: true),
    ];

    public static bool IsPhoto(Uri? uri)
    {
        if (!IsHandledHost(uri)) return false;
        foreach (PhotoRoute route in Routes)
        {
            if (PathMatches(uri!.AbsolutePath, route) && QueryMatches(uri, route.Query))
                return true;
        }
        return false;
    }

    // Host, path, and query parameter names. Values, fragments, and userinfo are omitted.
    public static string Describe(Uri uri)
    {
        string names = string.Join(",", QueryNames(uri));
        string body = "host=" + uri.Host + " path=" + OneLine(uri.AbsolutePath);
        return names.Length == 0 ? body : body + " params=" + names;
    }

    private static bool IsHandledHost(Uri? uri)
    {
        if (uri is null || !uri.IsAbsoluteUri) return false;
        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
        if (!uri.IsDefaultPort) return false;
        if (!IsFacebookDnsHost(uri.Host)) return false;
        return !ExternalLinks.ShouldOpenExternally(uri);
    }

    private static bool IsFacebookDnsHost(string host) =>
        host.Equals("facebook.com", StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith(".facebook.com", StringComparison.OrdinalIgnoreCase);

    private static bool PathMatches(string path, PhotoRoute route)
    {
        if (route.E2eeMedia) return IsE2eeMedia(path);
        if (route.Prefix)
            return path.Equals(route.Path, StringComparison.Ordinal) ||
                   path.StartsWith(route.Path + "/", StringComparison.Ordinal);
        return path.Equals(route.Path, StringComparison.Ordinal);
    }

    private static bool IsE2eeMedia(string path)
    {
        const string prefix = "/messages/e2ee/t/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal)) return false;
        string[] parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        // messages / e2ee / t / {thread} / {segment} / ...
        if (parts.Length < 5) return false;
        string segment = parts[4];
        foreach (string known in E2eeMediaSegments)
        {
            if (segment.Equals(known, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private static bool QueryMatches(Uri uri, PhotoQuery query) => query switch
    {
        PhotoQuery.None => true,
        PhotoQuery.Fbid => HasName(uri, "fbid"),
        PhotoQuery.ThreadAndAttachment => HasName(uri, "thread_id") && HasName(uri, "attachment_id"),
        _ => false
    };

    private static bool HasName(Uri uri, string name)
    {
        foreach (string candidate in QueryNames(uri))
        {
            if (candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static IEnumerable<string> QueryNames(Uri uri)
    {
        string query = uri.Query;
        if (query.Length <= 1) yield break;
        foreach (string pair in query[1..].Split('&'))
        {
            if (pair.Length == 0) continue;
            int eq = pair.IndexOf('=');
            string raw = eq >= 0 ? pair[..eq] : pair;
            if (raw.Length == 0) continue;
            string name = ShownName(raw);
            if (name.Length == 0) continue;
            yield return name;
        }
    }

    private static string ShownName(string raw)
    {
        string name;
        try { name = Uri.UnescapeDataString(raw); }
        catch (UriFormatException) { name = raw; }
        name = OneLine(name);
        if (name.Length > 64) name = name[..64];
        return name;
    }

    private static string OneLine(string value) =>
        value.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);
}
