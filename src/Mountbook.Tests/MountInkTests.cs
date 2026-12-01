namespace Mountbook.Tests;

using System;
using Mountbook.Services;
using Xunit;

/// <summary>
/// The ink rule for the table's rare-share mark: the two candidate inks are the theme's, and the fill decides
/// which one reads. These cases pin the decision at the two fills the plugin actually ships - the dark theme's
/// warning and the light one's - because the light fill is the one the old threshold rule got wrong.
/// </summary>
/// <remarks>
/// The colour literals are Glasswork's own tokens (<c>Look.Eorzea()</c>, <c>Look.EorzeaLight()</c>: <c>Warning</c>,
/// <c>InkOverLight</c>, <c>InkOverDark</c>), restated here because this project compiles without Glasswork (T1).
/// A theme bump that moves one of them shows up as a failing ratio rather than as a golden nobody read.
/// </remarks>
public sealed class MountInkTests
{
    /// <summary>Eorzea's warning fill, #E0A83A.</summary>
    private static readonly uint DarkFill = Abgr(0xE0, 0xA8, 0x3A);

    /// <summary>Eorzea's ink for a light fill, #1E1608 - the near-black the mark already used.</summary>
    private static readonly uint DarkThemeInkOverLight = Abgr(0x1E, 0x16, 0x08);

    /// <summary>Eorzea's ink for a dark fill, #F8F4EA.</summary>
    private static readonly uint DarkThemeInkOverDark = Abgr(0xF8, 0xF4, 0xEA);

    /// <summary>Eorzea Light's warning fill, #B07A1E - the fill that took the wrong ink.</summary>
    private static readonly uint LightFill = Abgr(0xB0, 0x7A, 0x1E);

    /// <summary>Eorzea Light's ink for a light fill, #111114 (Glasswork's field default; the family leaves it).</summary>
    private static readonly uint LightThemeInkOverLight = Abgr(0x11, 0x11, 0x14);

    /// <summary>Eorzea Light's ink for a dark fill, white.</summary>
    private static readonly uint LightThemeInkOverDark = Abgr(0xFF, 0xFF, 0xFF);

    /// <summary>
    /// The light theme's warning takes the dark ink, not white: 5.07:1 against 3.72:1. White on this fill is
    /// what the 0.55 threshold chose, and at footnote size it is the difference between a number and a smudge.
    /// </summary>
    [Fact]
    public void TheLightFillTakesTheDarkInk()
    {
        uint ink = MountInk.BestInk(LightFill, LightThemeInkOverLight, LightThemeInkOverDark);

        Assert.Equal(LightThemeInkOverLight, ink);
        Assert.True(
            MountInk.Contrast(ink, LightFill) >= 4.5d,
            $"the light fill's ink reads at {MountInk.Contrast(ink, LightFill):0.00}:1, under the 4.5:1 a footnote needs");
    }

    /// <summary>
    /// The dark theme's warning keeps the ink it always had (8.38:1 against 1.94:1), so this rule changed no
    /// shipped pixel outside the light Look: <c>table.png</c> and every scene derived from it are untouched.
    /// </summary>
    [Fact]
    public void TheDarkFillKeepsItsInk()
    {
        uint ink = MountInk.BestInk(DarkFill, DarkThemeInkOverLight, DarkThemeInkOverDark);

        Assert.Equal(DarkThemeInkOverLight, ink);
    }

    /// <summary>
    /// Whatever the fill, the answer is the candidate that contrasts with it more - the property the two cases
    /// above are examples of, checked across the range so a future candidate ink cannot silently win on a tie
    /// or on argument order.
    /// </summary>
    [Theory]
    [InlineData(0x00, 0x00, 0x00)]
    [InlineData(0xB0, 0x7A, 0x1E)]
    [InlineData(0xE0, 0xA8, 0x3A)]
    [InlineData(0x80, 0x80, 0x80)]
    [InlineData(0xFF, 0xFF, 0xFF)]
    public void TheChosenInkIsTheHigherContrastOne(byte red, byte green, byte blue)
    {
        uint fill = Abgr(red, green, blue);
        uint light = Abgr(0x11, 0x11, 0x14);
        uint dark = Abgr(0xFF, 0xFF, 0xFF);

        uint ink = MountInk.BestInk(fill, light, dark);

        Assert.True(
            MountInk.Contrast(ink, fill) >= MountInk.Contrast(ink == light ? dark : light, fill),
            $"the ink chosen for {red},{green},{blue} is the weaker of the two");
    }

    /// <summary>The WCAG anchors: black is 0, white is 1, and the ratio between them is the 21:1 maximum.</summary>
    [Fact]
    public void TheLuminanceScaleIsTheStandardOne()
    {
        Assert.Equal(0d, MountInk.RelativeLuminance(Abgr(0, 0, 0)), 4);
        Assert.Equal(1d, MountInk.RelativeLuminance(Abgr(0xFF, 0xFF, 0xFF)), 4);
        Assert.Equal(21d, MountInk.Contrast(Abgr(0, 0, 0), Abgr(0xFF, 0xFF, 0xFF)), 2);
        Assert.Equal(1d, MountInk.Contrast(LightFill, LightFill), 4);
    }

    /// <summary>Alpha is not read: an ink is opaque, and a fill's alpha is the caller's business.</summary>
    [Fact]
    public void AlphaDoesNotChangeTheReading()
    {
        uint opaque = Abgr(0xB0, 0x7A, 0x1E);
        uint translucent = (opaque & 0x00FFFFFFu) | 0x40000000u;

        Assert.Equal(MountInk.RelativeLuminance(opaque), MountInk.RelativeLuminance(translucent), 6);
    }

    /// <summary>A packed ABGR colour, the layout <c>Color.ToAbgr</c> produces.</summary>
    /// <param name="red">Red channel.</param>
    /// <param name="green">Green channel.</param>
    /// <param name="blue">Blue channel.</param>
    private static uint Abgr(byte red, byte green, byte blue) =>
        0xFF000000u | ((uint)blue << 16) | ((uint)green << 8) | red;
}
