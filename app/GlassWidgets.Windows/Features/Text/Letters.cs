using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace GlassWidgets.Windows.Features.Text;

internal enum Face { Pixel, Light, Semilight, Semibold }

/// <summary>
/// One line of text as shapes, for words straight on the wallpaper: any space between the letters, and a hard shadow that
/// falls exactly one pixel of the pixel font to the right and down. Sizes of the pixel font are 8 times a whole number of
/// screen pixels (see Whole), so its squares stay sharp.
/// </summary>
internal sealed class Letters : FrameworkElement
{
    private static readonly Brush Shadow = Ui.Hex("#96000000"), Strip = Ui.Hex("#73000000");
    private static readonly Pen Edge = Frozen(new Pen(Ui.Hex("#70000000"), 2.4) { LineJoin = PenLineJoin.Round });
    private static readonly Pen Outline = Frozen(new Pen(Ui.Hex("#78000000"), 2.2) { LineJoin = PenLineJoin.Miter });
    private static Pen Frozen(Pen p) { p.Freeze(); return p; }
    private static readonly Lazy<GlyphTypeface> PixelFont = new(() =>
    {
        // Self-tests have no Application, which is what teaches .NET these addresses.
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        return new GlyphTypeface(new Uri("pack://application:,,,/BlockDeck;component/Features/Text/BlockDeckPixel.ttf"));
    });

    private readonly Geometry _shape;
    private readonly Brush _color;
    private readonly bool _pixel, _strip;
    private readonly double _unit, _wide, _tall, _base;

    /// <param name="size">The font size. For the pixel font, 8 times the size of one of its squares.</param>
    /// <param name="spread">Extra space after each letter, in font sizes.</param>
    /// <param name="strip">On a tight dark strip, like the lines of numbers in a game.</param>
    public Letters(string text, Face face, double size, Brush color, double spread = 0, bool strip = false)
    {
        text = face == Face.Pixel ? Plain(text) : text.Replace('\u202F', ' ');
        (_color, _pixel, _strip, _unit) = (color, face == Face.Pixel, strip, size / 8);
        (_shape, _wide) = Shape(text, face, size, spread);
        _tall = _pixel ? _unit * 9 : Math.Ceiling(size * 1.3);
        _base = _pixel ? _unit * (strip ? 8 : 7) : Math.Round(size * 1.02);
        System.Windows.Automation.AutomationProperties.SetName(this, text);
        (HorizontalAlignment, VerticalAlignment) = (HorizontalAlignment.Left, VerticalAlignment.Top);
    }

    /// <summary>The biggest size, at most `most`, at which the text is no wider than `width`.</summary>
    public static double Fit(string text, Face face, double width, double most, double spread = 0)
    {
        if (face == Face.Pixel) text = Plain(text);
        var one = Shape(text, face, 100, spread).Width / 100 + (face == Face.Pixel ? 0.125 : 0);
        return one <= 0 ? most : Math.Min(most, width / one);
    }

    /// <summary>A size of the pixel font whose squares are whole pixels on this screen.</summary>
    public static double Whole(double size, double dpi) => Math.Max(1, Math.Floor(size / 8 * dpi + 0.001)) / dpi * 8;

    /// <summary>What the pixel font can write: no accents, and plain spaces.</summary>
    internal static string Plain(string text) =>
        new([.. text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Select(c => char.IsWhiteSpace(c) ? ' ' : c is '\u2013' or '\u2014' ? '-' : c)]);

    internal static bool Covers(string text) => Plain(text).All(c => PixelFont.Value.CharacterToGlyphMap.ContainsKey(c));

    private static GlyphTypeface? Font(Face face)
    {
        if (face == Face.Pixel) return PixelFont.Value;
        var weight = face switch { Face.Light => FontWeights.Light, Face.Semilight => FontWeight.FromOpenTypeWeight(350), _ => FontWeights.SemiBold };
        return new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal).TryGetGlyphTypeface(out var g) ? g : null;
    }

    private static (Geometry Shape, double Width) Shape(string text, Face face, double size, double spread)
    {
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
        foreach (var c in text)
        {
            var glyph = font.CharacterToGlyphMap[c];
            if (c != ' ')
            {
                var one = font.GetGlyphOutline(glyph, size, size).Clone();
                one.Transform = new TranslateTransform(x, 0);
                all.Children.Add(one);
            }
            x += (font.AdvanceWidths[glyph] + spread) * size;
        }
        all.Freeze();
        // The space after the last letter isn't part of the word.
        return (all, Math.Max(0, x - (spread + (face == Face.Pixel ? 0.125 : 0)) * size));
    }

    protected override Size MeasureOverride(Size available) => new(_wide + (_strip ? _unit * 4 : _pixel ? _unit : 0), _tall);

    protected override void OnRender(DrawingContext dc)
    {
        if (_strip) dc.DrawRectangle(Strip, null, new Rect(0, 0, DesiredSize.Width, _tall));
        void Word(double dx, double dy, Brush brush)
        {
            dc.PushTransform(new TranslateTransform((_strip ? _unit * 1.0 : 0) + dx, _base + dy));
            dc.DrawGeometry(brush, null, _shape);
            dc.Pop();
        }
        if (_pixel)
        {
            if (!_strip)
            {
                // White letters on a white cloud: a thin dark line around them keeps them readable.
                dc.PushTransform(new TranslateTransform(0, _base));
                dc.DrawGeometry(null, Outline, _shape);
                dc.Pop();
            }
            Word(_unit, _unit, Shadow);
        }
        else
        {
            // Thin letters need an edge of their own: a soft shadow alone is lost on a bright sky.
            dc.PushTransform(new TranslateTransform(0.4, _base + 0.9));
            dc.DrawGeometry(Edge.Brush, Edge, _shape);
            dc.Pop();
        }
        Word(0, 0, _color);
    }
}
