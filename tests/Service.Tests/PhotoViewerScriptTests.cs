using Xunit;

namespace MessengerDesktop.Tests;

public class PhotoViewerScriptTests
{
    [Fact]
    public void Photo_viewer_script_does_not_watch_keys_or_the_whole_page()
    {
        string source = File.ReadAllText(FindScript());

        Assert.DoesNotContain("keydown", source);
        Assert.DoesNotContain("keyup", source);
        Assert.DoesNotContain("keypress", source);
        Assert.DoesNotContain("MutationObserver", source);
        Assert.DoesNotContain("setInterval(", source);
        Assert.DoesNotContain("preventDefault", source);
        Assert.DoesNotContain("stopPropagation", source);
        Assert.DoesNotContain("stopImmediatePropagation", source);
        Assert.DoesNotContain(".focus(", source);
        Assert.DoesNotContain(".blur(", source);
        Assert.Contains("isTrusted", source);
        Assert.Contains("messenger-photo-viewer", source);
        Assert.Contains("messenger-photo-close", source);
    }

    private static string FindScript()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, "Scripts", "PhotoViewer.js");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Scripts/PhotoViewer.js was not found above the test output.");
    }
}
