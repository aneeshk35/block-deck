using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace GlassWidgets.Windows.Features.Text;

internal enum Face { Pixel, Light, Semilight, Regular, Semibold }

/// <summary>Text as shapes, for words straight on the wallpaper. The pixel font is 8 squares high, so sizes of 8 times a whole number stay sharp.</summary>
internal static class Letters
{
    private static readonly Lazy<GlyphTypeface> PixelFont = new(() =>
    {
        // Self-tests have no Application, which is what teaches .NET these addresses.
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        return new GlyphTypeface(new Uri("pack://application:,,,/BlockDeck;component/Features/Text/BlockDeckPixel.ttf"));
    });

    /// <summary>What the pixel font can write: no accents, and plain spaces.</summary>
    internal static string Plain(string text) =>
        new([.. text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Select(c => char.IsWhiteSpace(c) ? ' ' : c is '\u2013' or '\u2014' ? '-' : c)]);

    internal static bool Covers(string text) => Plain(text).All(c => PixelFont.Value.CharacterToGlyphMap.ContainsKey(c));

    private static FontWeight Weight(Face face) => face switch { Face.Light => FontWeights.Light, Face.Semilight => FontWeight.FromOpenTypeWeight(350), Face.Regular => FontWeights.Normal, _ => FontWeights.SemiBold };

    private static GlyphTypeface? Font(Face face)
    {
        if (face == Face.Pixel) return PixelFont.Value;
        return new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, Weight(face), FontStretches.Normal).TryGetGlyphTypeface(out var g) ? g : null;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(char, char, Face), double> Pairs = [];

    /// <summary>How much closer than usual a letter stands to the next one, like A and Y, in font sizes.</summary>
    private static double Closer(char a, char b, Face face) => Pairs.GetOrAdd((a, b, face), _ =>
    {
        double Wide(string s) => new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, Weight(face), FontStretches.Normal), 1000, Brushes.White, 1).WidthIncludingTrailingWhitespace / 1000;
        return Wide($"{a}{b}") - Wide($"{a}") - Wide($"{b}");
    });

    /// <summary>A line of text with its baseline at 0, and its width with the space after the last letter, as Windows counts it.</summary>
    /// <param name="spread">Extra space after each letter, in font sizes.</param>
    public static (Geometry Shape, double Width) Shape(string text, Face face, double size, double spread)
    {
        // Without its accents only where that's enough for the pixel font: other scripts need their marks.
        text = face == Face.Pixel && Covers(text) ? Plain(text) : text.Replace('\u202F', ' ');
        if (Font(face) is not { } font || text.Any(c => !font.CharacterToGlyphMap.ContainsKey(c)))
        {
            // A script these fonts don't have: whatever Windows writes it with.
            var t = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, face == Face.Light ? FontWeights.Light : FontWeights.Bold, FontStretches.Normal), size * 0.9, Brushes.White, 1);
            var any = t.BuildGeometry(new Point(0, -t.Baseline));
            if (any.CanFreeze) any.Freeze();
            return (any, t.WidthIncludingTrailingWhitespace);
        }
        var all = new GeometryGroup { FillRule = FillRule.Nonzero };
        var x = 0.0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var glyph = font.CharacterToGlyphMap[c];
            if (c != ' ')
            {
                var one = font.GetGlyphOutline(glyph, size, size).Clone();
                one.Transform = new TranslateTransform(x, 0);
                all.Children.Add(one);
            }
            x += (font.AdvanceWidths[glyph] + spread + (face != Face.Pixel && i + 1 < text.Length ? Closer(c, text[i + 1], face) : 0)) * size;
        }
        all.Freeze();
        return (all, x);
    }
}
