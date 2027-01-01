using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GlassWidgets.Windows;

/// <summary>
/// The glass itself and the content. Over a moving wallpaper BlockDeckLive draws the glass and this leaves it alone; otherwise
/// it's a blurred piece of the wallpaper, darkened, with a lit rim and a soft shadow.
/// </summary>
internal sealed class GlassPanel : Grid
{
    /// <summary>Room around the content for the shadow.</summary>
    public const double Edge = 22;
    public const double Corner = 25;
    private readonly Grid _own = new() { IsHitTestVisible = false };
    private readonly Border _behind, _shade;
    public Border Holder { get; }

    private readonly double _padding;
    /// <summary>The corner to drag for another size. Hidden until the pointer is on the widget.</summary>
    public Border Grip { get; } = MakeGrip();

    /// <summary>`bare`: the content goes right up to the edge. `clear`: no glass at all, only the content on the wallpaper.</summary>
    public GlassPanel(double width, double height, bool simple, double tint, double scale = 1, bool bare = false, bool clear = false)
    {
        _padding = simple || bare ? 0 : 16;
        var round = new CornerRadius(Corner);
        // Kept as a picture, so a widget that redraws often doesn't blur its shadow again each time.
        _own.Children.Add(new Border { CacheMode = new BitmapCache(), Child = new Border { Margin = new Thickness(Edge - 1, Edge + 4, Edge - 1, Edge - 6), CornerRadius = round, Background = new SolidColorBrush(Color.FromArgb(78, 0, 0, 0)), Effect = new BlurEffect { Radius = 20, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Quality } } });
        _behind = new Border { Margin = new Thickness(Edge), CornerRadius = round, Background = Plain };
        _shade = new Border { Margin = new Thickness(Edge), CornerRadius = round };
        _own.Children.Add(_behind);
        _own.Children.Add(_shade);
        // Light from the upper left, caught by the rim there and again across from it.
        _own.Children.Add(new Border { Margin = new Thickness(Edge), CornerRadius = round, Background = Sheen });
        _own.Children.Add(new Border { Margin = new Thickness(Edge), CornerRadius = round, BorderThickness = new Thickness(1.2), BorderBrush = Rim });
        if (!clear) Children.Add(_own);
        // Almost clear, not clear: Windows lets clicks fall through fully clear pixels.
        Holder = new Border { Margin = new Thickness(Edge), CornerRadius = round, Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
        Children.Add(Holder);
        Children.Add(Grip);
        Resize(width, height, scale);
        SetTint(tint);
    }

    private static readonly Brush Plain = Frozen(new LinearGradientBrush(Color.FromRgb(58, 62, 72), Color.FromRgb(38, 41, 49), new Point(0, 0), new Point(0.6, 1)));
    private static readonly Brush Sheen = Frozen(new LinearGradientBrush(Color.FromArgb(24, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), new Point(0, 0), new Point(0, 0.6)));
    private static readonly Brush Rim = Frozen(new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1), GradientStops = { new(Color.FromArgb(150, 255, 255, 255), 0), new(Color.FromArgb(46, 255, 255, 255), 0.35), new(Color.FromArgb(30, 255, 255, 255), 0.6), new(Color.FromArgb(104, 255, 255, 255), 1) } });
    private static Brush Frozen(Brush b) { b.Freeze(); return b; }

    /// <summary>What's behind the widget, blurred; null for plain dark glass.</summary>
    public void SetBehind(Brush? picture) => _behind.Background = picture ?? Plain;

    /// <summary>False while the moving wallpaper draws the glass under this window.</summary>
    public bool OwnGlass
    {
        get => _own.Visibility == Visibility.Visible;
        set => _own.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>No glass, only its shadow around it: the content is in another window right under this one.</summary>
    public bool Hollow
    {
        get => _hollow;
        set
        {
            _hollow = value;
            for (var i = 1; i < _own.Children.Count; i++) _own.Children[i].Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            ClipShadow();
        }
    }
    private bool _hollow;

    private void ClipShadow() => _own.Clip = !_hollow ? null : new CombinedGeometry(GeometryCombineMode.Exclude,
        new RectangleGeometry(new Rect(0, 0, Width, Height)), new RectangleGeometry(new Rect(Edge, Edge, Width - Edge * 2, Height - Edge * 2), Corner, Corner));

    /// <summary>What's in the glass, drawn `scale` times as big as usual.</summary>
    public void Show(FrameworkElement content, double scale = 1) { Holder.Child = content; Zoom(scale); }

    public void Resize(double width, double height, double scale)
    {
        (Width, Height) = (width + Edge * 2, height + Edge * 2);
        Holder.Padding = new Thickness(_padding * Math.Min(scale, 1.6));
        Zoom(scale);
        if (_hollow) ClipShadow();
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
    public void SetTint(double tint) => _shade.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(15 + Math.Clamp((tint - 0.12) / 0.7, 0, 1) * 190, 0, 245), 8, 9, 12));
}
