using WeLoveTraining.Helpers;

namespace WeLoveTraining.Tests;

public class NoteLinksTests
{
    [Fact]
    public void Split_takes_the_link_out_of_the_notes()
    {
        var (text, link) = NoteLinks.Split("Slow on the way down https://youtu.be/abc123?t=5.");

        Assert.Equal("Slow on the way down .", text);
        Assert.Equal("https://youtu.be/abc123?t=5", link?.AbsoluteUri);
        Assert.Null(NoteLinks.Split(" https://www.youtube.com/watch?v=abc ").Text);
    }

    [Fact]
    public void Split_keeps_notes_without_a_web_link()
    {
        Assert.Equal((null, null), NoteLinks.Split("  "));
        Assert.Equal(("file:///C:/x.exe", null), NoteLinks.Split("file:///C:/x.exe"));
    }
}
