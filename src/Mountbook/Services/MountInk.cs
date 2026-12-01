using System;

namespace Mountbook.Services;

/// <summary>
/// Picks the ink that reads on a fill the plugin paints itself.
/// </summary>
/// <remarks>
/// <para>
/// Glasswork's own rule for a <c>Gw.Badge</c> label is a threshold on <c>Color.Luminance</c> - which is
/// <c>0.2126 R + 0.7152 G + 0.0722 B</c> over sRGB channels that are not linearised, so it is not a relative
/// luminance and it does not measure legibility: 0.55 of that quantity is a mid-tone in the channel values,
/// not in perceived lightness. A fill can sit just under the threshold, take the light ink, and land at 3.4:1,
/// which is under the 4.5:1 both WCAG AA and plain reading want for footnote-size digits.
/// </para>
/// <para>
/// This is the same decision made on contrast instead: the theme supplies two inks - one meant for a light
/// fill and one for a dark fill - and the one with the higher WCAG contrast ratio against the actual fill
/// wins. No colour is chosen here (N9): both candidates are Look tokens, and only the reading of them is
/// local. Pure and Dalamud-free so it can be tested without the game (T1).
/// </para>
/// <para>
/// Colours are the packed ABGR integers <c>Color.ToAbgr</c> produces, and only their RGB is read: the fill's
/// own alpha is the caller's business, and an ink is opaque by definition.
/// </para>
/// </remarks>
public static class MountInk
{
    /// <summary>The ink to draw on <paramref name="fill"/>: whichever candidate contrasts with it more.</summary>
    /// <remarks>
    /// A tie goes to <paramref name="inkOverDarkFill"/>, the way Glasswork resolves one - the light ink on a
    /// fill dark enough to be ambiguous - so the answer is a function of the colours alone and not of argument
    /// order at the boundary.
    /// </remarks>
    /// <param name="fill">The packed ABGR colour the text will sit on.</param>
    /// <param name="inkOverLightFill">The theme's ink for a light fill.</param>
    /// <param name="inkOverDarkFill">The theme's ink for a dark fill.</param>
    /// <returns>One of the two candidate inks, packed ABGR.</returns>
    public static uint BestInk(uint fill, uint inkOverLightFill, uint inkOverDarkFill)
    {
        double lightFillInk = Contrast(inkOverLightFill, fill);
        double darkFillInk = Contrast(inkOverDarkFill, fill);

        return lightFillInk > darkFillInk ? inkOverLightFill : inkOverDarkFill;
    }

    /// <summary>
    /// The WCAG relative luminance of a packed ABGR colour, 0 for black and 1 for white.
    /// </summary>
    /// <param name="abgr">The packed colour; alpha is ignored.</param>
    public static double RelativeLuminance(uint abgr)
    {
        double red = Channel(abgr & 0xFFu);
        double green = Channel((abgr >> 8) & 0xFFu);
        double blue = Channel((abgr >> 16) & 0xFFu);

        return (0.2126d * red) + (0.7152d * green) + (0.0722d * blue);
    }

    /// <summary>
    /// The WCAG contrast ratio of two packed ABGR colours: 1 for identical, 21 for black against white.
    /// </summary>
    /// <param name="first">One colour.</param>
    /// <param name="second">The other; the ratio is symmetric.</param>
    public static double Contrast(uint first, uint second)
    {
        double a = RelativeLuminance(first);
        double b = RelativeLuminance(second);
        double lighter = Math.Max(a, b);
        double darker = Math.Min(a, b);

        return (lighter + 0.05d) / (darker + 0.05d);
    }

    /// <summary>One sRGB channel, linearised the way WCAG 2.x defines it.</summary>
    /// <param name="value">The channel, 0 to 255.</param>
    private static double Channel(uint value)
    {
        double srgb = value / 255d;

        return srgb <= 0.03928d ? srgb / 12.92d : Math.Pow((srgb + 0.055d) / 1.055d, 2.4d);
    }
}
