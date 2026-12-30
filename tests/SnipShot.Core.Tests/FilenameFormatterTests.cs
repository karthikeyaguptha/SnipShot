using SnipShot.Core.Output;

namespace SnipShot.Core.Tests;

public class FilenameFormatterTests
{
    private static readonly DateTime Moment = new(2026, 12, 27, 14, 5, 9);

    [Fact]
    public void Format_DefaultTemplate()
    {
        Assert.Equal("Screenshot 2026-12-27 14.05.09", FilenameFormatter.Format(FilenameFormatter.DefaultTemplate, Moment));
    }

    [Fact]
    public void Format_PlainLettersAreLiteralOutsideBraces()
    {
        Assert.Equal("Shot-2026-12", FilenameFormatter.Format("Shot-{yyyy-MM}", Moment));
    }

    [Fact]
    public void Format_ColonIsSanitised()
    {
        Assert.Equal("14_05", FilenameFormatter.Format("{HH:mm}", Moment));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Format_BlankTemplateUsesDefault(string? template)
    {
        Assert.Equal("Screenshot 2026-12-27 14.05.09", FilenameFormatter.Format(template, Moment));
    }

    [Fact]
    public void Format_UnmatchedBraceStaysLiteral()
    {
        Assert.Equal("Shot {oops", FilenameFormatter.Format("Shot {oops", Moment));
    }

    [Fact]
    public void Sanitize_ReplacesInvalidCharacters()
    {
        Assert.Equal("a_b_c_d_e_f_g_h_i_j", FilenameFormatter.Sanitize("a<b>c:d\"e/f\\g|h?i*j"));
    }

    [Theory]
    [InlineData("CON", "_CON")]
    [InlineData("con.txt", "_con.txt")]
    [InlineData("COM1", "_COM1")]
    [InlineData("Console", "Console")]
    public void Sanitize_HandlesReservedNames(string input, string expected)
    {
        Assert.Equal(expected, FilenameFormatter.Sanitize(input));
    }

    [Theory]
    [InlineData("name. . ", "name")]
    [InlineData("   ", "Screenshot")]
    [InlineData("...", "Screenshot")]
    public void Sanitize_TrimsAndFallsBack(string input, string expected)
    {
        Assert.Equal(expected, FilenameFormatter.Sanitize(input));
    }

    [Fact]
    public void Sanitize_TruncatesLongNames()
    {
        string result = FilenameFormatter.Sanitize(new string('a', 500));
        Assert.True(result.Length <= 120);
        Assert.True(result.Length > 0);
    }

    [Fact]
    public void GetUniquePath_AddsCounterWhenTaken()
    {
        string folder = Path.Combine("pics");
        var taken = new HashSet<string>
        {
            Path.Combine(folder, "shot.png"),
            Path.Combine(folder, "shot (2).png"),
        };

        Assert.Equal(Path.Combine(folder, "other.png"), FilenameFormatter.GetUniquePath(folder, "other", ".png", taken.Contains));
        Assert.Equal(Path.Combine(folder, "shot (3).png"), FilenameFormatter.GetUniquePath(folder, "shot", ".png", taken.Contains));
    }

    [Fact]
    public void GetUniquePath_UsesPlainNameWhenFree()
    {
        string path = FilenameFormatter.GetUniquePath("pics", "shot", ".jpg", _ => false);
        Assert.Equal(Path.Combine("pics", "shot.jpg"), path);
    }
}
