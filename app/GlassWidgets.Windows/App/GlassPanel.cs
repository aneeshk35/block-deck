using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GlassWidgets.Windows;

/// <summary>The glass itself: a dark rounded panel whose edges dissolve into the wallpaper, a faint rim, and the content.</summary>
internal sealed class GlassPanel : Grid
{
    /// <summary>Room around the content for the soft edge.</summary>
    public const double Edge = 22;
    private readonly Border _glass;
    public Border Holder { get; }

    private readonly double _padding;
    /// <summary>The corner to drag for another size. Hidden until the pointer is on the widget.</summary>
    public Border Grip { get; } = MakeGrip();

    /// <summary>`bare`: the content goes right up to the edge. `clear`: no glass at all, only the content on the wallpaper.</summary>
    public GlassPanel(double width, double height, bool simple, double tint, double scale = 1, bool bare = false, bool clear = false)
    {
        _padding = simple || bare ? 0 : 16;
        _glass = new Border
        {
            // Bigger than the rim, so the glass is solid up to it and fades outside.
            Margin = new Thickness(Edge - 10), CornerRadius = new CornerRadius(34),
            Effect = new BlurEffect { Radius = 22, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Quality },
        };
        // Kept as a picture with its soft edge, so a widget that redraws often doesn't blur it again each time.
        if (!clear) Children.Add(new Border { Child = _glass, CacheMode = new BitmapCache() });
        // Brighter at the top left, like light catching glass.
        if (!clear) Children.Add(new Border
        {
            Margin = new Thickness(Edge + 1), CornerRadius = new CornerRadius(25), BorderThickness = new Thickness(1), IsHitTestVisible = false,
            BorderBrush = new LinearGradientBrush(Color.FromArgb(50, 255, 255, 255), Color.FromArgb(4, 255, 255, 255), new Point(0, 0), new Point(0.8, 1)),
        });
        // Almost clear, not clear: Windows lets clicks fall through fully clear pixels.
        Holder = new Border { Margin = new Thickness(Edge), CornerRadius = new CornerRadius(25), Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
        Children.Add(Holder);
        Children.Add(Grip);
        Resize(width, height, scale);
        SetTint(tint);
    }

    /// <summary>What's in the glass, drawn `scale` times as big as usual.</summary>
    public void Show(FrameworkElement content, double scale = 1) { Holder.Child = content; Zoom(scale); }

    public void Resize(double width, double height, double scale)
    {
        (Width, Height) = (width + Edge * 2, height + Edge * 2);
        Holder.Padding = new Thickness(_padding * Math.Min(scale, 1.6));
        Zoom(scale);
    }

    private void Zoom(double scale) { if (Holder.Child is FrameworkElement f) f.LayoutTransform = Math.Abs(scale - 1) < 0.001 ? Transform.Identity : new ScaleTransform(scale, scale); }

    private static Border MakeGrip()
    {
        var arc = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M 20,4 A 16,16 0 0 1 4,20"), Stroke = new SolidColorBrush(Color.FromArgb(215, 255, 255, 255)), StrokeThickness = 4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 0, Opacity = 0.7 },
        };
        return new Border
        {
            Child = arc, Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, Edge - 3, Edge - 3),
            Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Cursor = System.Windows.Input.Cursors.SizeNWSE, Visibility = Visibility.Collapsed, ToolTip = "Drag to make it bigger or smaller",
        };
    }

    /// <summary>How dark the glass is, 0 to 1.</summary>
    public void SetTint(double tint) => _glass.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(tint * 255 + 40, 0, 245), 10, 10, 12));
}
