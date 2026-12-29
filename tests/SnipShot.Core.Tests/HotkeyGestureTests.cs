using SnipShot.Core.Hotkeys;

namespace SnipShot.Core.Tests;

public class HotkeyGestureTests
{
    [Theory]
    [InlineData("Ctrl+Shift+X", "Ctrl+Shift+X")]
    [InlineData("ctrl + shift + x", "Ctrl+Shift+X")]
    [InlineData("Shift+Ctrl+X", "Ctrl+Shift+X")]
    [InlineData("alt+f9", "Alt+F9")]
    [InlineData("Win+Alt+Ctrl+Shift+7", "Ctrl+Alt+Shift+Win+7")]
    [InlineData("PrtSc", "PrintScreen")]
    [InlineData("Ctrl+PgUp", "Ctrl+PageUp")]
    [InlineData("Ctrl+F24", "Ctrl+F24")]
    public void Parse_ProducesCanonicalText(string input, string expected)
    {
        Assert.True(HotkeyGesture.TryParse(input, out var gesture));
        Assert.Equal(expected, gesture.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Ctrl+X+Y")]
    [InlineData("Ctrl+F25")]
    [InlineData("Ctrl+Banana")]
    public void Parse_RejectsGarbage(string input)
    {
        Assert.False(HotkeyGesture.TryParse(input, out _));
    }

    [Fact]
    public void Parse_MapsToWin32Values()
    {
        Assert.True(HotkeyGesture.TryParse("Ctrl+Shift+X", out var g));
        Assert.Equal(2 | 4, (int)g.Modifiers);   // MOD_CONTROL | MOD_SHIFT
        Assert.Equal(0x58, g.VirtualKey);         // 'X'
    }

    [Theory]
    [InlineData("Ctrl+Shift+X", true)]
    [InlineData("Alt+1", true)]
    [InlineData("F9", true)]
    [InlineData("PrintScreen", true)]
    [InlineData("Shift+X", false)]
    [InlineData("X", false)]
    [InlineData("Shift+F5", true)]
    public void Validate_RequiresSensibleModifiers(string input, bool valid)
    {
        Assert.True(HotkeyGesture.TryParse(input, out var g));
        Assert.Equal(valid, g.TryValidate(out var error));
        Assert.Equal(valid, error is null);
    }

    [Fact]
    public void Validate_RejectsUnknownKey()
    {
        var g = new HotkeyGesture(HotkeyModifiers.Control, 0xBA); // ';'
        Assert.False(g.TryValidate(out var error));
        Assert.NotNull(error);
    }

    [Fact]
    public void EveryLetterAndDigitRoundTrips()
    {
        for (int vk = 0x30; vk <= 0x5A; vk++)
        {
            if (vk is > 0x39 and < 0x41) continue;
            var g = new HotkeyGesture(HotkeyModifiers.Control, vk);
            Assert.True(HotkeyGesture.TryParse(g.ToString(), out var parsed));
            Assert.Equal(g, parsed);
        }
    }
}
