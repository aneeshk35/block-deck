using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

/// <summary>AI services, models, their prices and what they cost you.</summary>
internal sealed class ModelsGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("aiStatus", s => new AiStatusStore(s) { Draw = StatusDots.Ring }, s => new AiStatusView(s), AiStatusView.Options),
        Feature.Of("providerBills", s => new ProviderBillsStore(s), s => new ProviderBillsView(s), ProviderBillsView.Options),
        Feature.Of("creditsLeft", s => new CreditsLeftStore(s), s => new CreditsLeftView(s), CreditsLeftView.Options),
        Feature.Of("modelBoard", s => new ModelBoardStore(s), s => new ModelBoardView(s), ModelBoardView.Options),
        Feature.Of("tokenCounter", s => new TokenCounterStore(s), s => new TokenCounterView(s)),
        Feature.Of("localModels", s => new LocalModelsStore(s), s => new LocalModelsView(s), LocalModelsView.Options),
        Feature.Of("llmPulse", s => new LlmPulseStore(s), s => new LlmPulseView(s), LlmPulseView.Options),
    ];
}

/// <summary>Pieces shared by the widgets in this folder.</summary>
internal static class M
{
    public static void OpenAccounts() => App.ShowMain("accounts");

    /// <summary>Shrinks what's wider than `width` instead of cutting it. The height stays the same, so nothing below moves.</summary>
    public static Border Shrink(UIElement e, double width, double height) => new()
    {
        Height = height, MaxWidth = width, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        Child = new Viewbox { Child = e, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center },
    };

    /// <summary>`top` from the top, `bottom` at the very bottom, and whatever is left between them.</summary>
    public static DockPanel Ends(UIElement top, FrameworkElement? bottom)
    {
        var d = new DockPanel { LastChildFill = true };
        if (bottom != null)
        {
            bottom.VerticalAlignment = VerticalAlignment.Bottom;
            DockPanel.SetDock(bottom, Dock.Bottom);
            d.Children.Add(bottom);
        }
        d.Children.Add(top);
        return d;
    }

    /// <summary>A value at the right edge of a column of its own, so the rows line up.</summary>
    public static TextBlock Cell(string text, double width, Brush? color = null, bool atLeast = false)
    {
        var t = W.Number(text, 10.5, color);
        t.TextAlignment = TextAlignment.Right;
        if (atLeast) t.MinWidth = width; else t.Width = width;
        return t;
    }

    public static T Tip<T>(T e, string? tip) where T : FrameworkElement { e.ToolTip = tip; return e; }

    /// <summary>The one thing that matters: a big number, or a few words, with a quieter line under it.</summary>
    public static StackPanel Big(string value, string? under, double size, double width, Brush? color = null) =>
        W.Stack(0, Shrink(W.Number(value, size, color ?? Ui.Primary), width, Math.Ceiling(size * 1.3)), under == null ? null : Tip(W.Quiet(under), under));

    private static readonly ControlTemplate WholeTemplate = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate TargetType="Button" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Border x:Name="b" Background="Transparent"><ContentPresenter/></Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Opacity" Value="0.82"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="b" Property="Opacity" Value="0.6"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    /// <summary>Like W.Flat, but the content gets all the room there is instead of the middle of it.</summary>
    public static Button Whole(FrameworkElement content, Action onClick, string name)
    {
        var b = W.Flat(content, onClick, name);
        b.Template = WholeTemplate;
        return b;
    }

    /// <summary>A hairline between two parts of the large shape.</summary>
    public static Border Rule(double above = 12, double below = 10) => new() { Child = new Border { Height = 1, Background = Ui.White(0.1) }, Padding = new Thickness(0, above, 0, below) };

    /// <summary>The same, a little lower. For one child of a W.Stack, which sets the margins itself.</summary>
    public static Border Down(double by, UIElement e) => new() { Child = e, Padding = new Thickness(0, by, 0, 0) };

    /// <summary>A small number with its name above it, for the facts under a big one.</summary>
    public static UIElement Fact(string name, string value, string? tip = null, bool alert = false) => Tip(W.Stack(1, W.Quiet(name), W.Number(value, 15, alert ? Ui.Alert : Ui.Primary)), tip);

    /// <summary>Rows that share the height there is, each at most `most` high: a short list keeps its rhythm, a long one still fits.</summary>
    public static Grid Share(double most, IEnumerable<UIElement> rows)
    {
        var g = new Grid();
        foreach (var r in rows)
        {
            Grid.SetRow(r, g.RowDefinitions.Count);
            g.RowDefinitions.Add(new RowDefinition { MaxHeight = most });
            g.Children.Add(r);
        }
        return g;
    }

    /// <summary>A column of a fixed width beside one that takes the rest.</summary>
    public static Grid Sides(double left, double gap, UIElement a, UIElement b)
    {
        var g = new Grid();
        foreach (var width in new[] { new GridLength(left), new GridLength(gap), new GridLength(1, GridUnitType.Star) }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        Grid.SetColumn(b, 2);
        g.Children.Add(a);
        g.Children.Add(b);
        return g;
    }

    /// <summary>A widget with nothing to show yet, in any shape: what's going on, and the next step when there is one.</summary>
    public static UIElement Ask(Room room, FrameworkElement header, string icon, string title, string? detail = null, string? button = null, Action? onClick = null)
    {
        var chip = button == null ? null : W.Chip(button, onClick ?? (() => { }), prominent: true);
        if (room == Room.Small)
        {
            var words = W.Wrapped(title, 14, null, 2);
            words.FontWeight = FontWeights.SemiBold;
            return W.Frame(header, Ends(W.Stack(3, words, detail == null ? null : W.Wrapped(detail, 10.5, Ui.Secondary, chip == null ? 5 : 3)), chip), 8);
        }
        var big = W.Wrapped(title, room == Room.Large ? 17 : 14, null, 2);
        big.FontWeight = FontWeights.SemiBold;
        var more = detail == null ? null : W.Wrapped(detail, room == Room.Large ? 12 : 11, Ui.Secondary, room == Room.Large ? 4 : 2);
        if (room == Room.Medium) return W.Frame(header, Ends(Middle(W.Stack(3, big, more)), chip));
        var sign = Icons.Make(icon, 40, Ui.White(0.8));
        sign.Margin = new Thickness(0, 0, 0, 8);
        foreach (var t in new[] { big, more }) if (t != null) t.TextAlignment = TextAlignment.Center;
        var all = W.Stack(6, sign, big, more, chip);
        if (chip != null) { chip.HorizontalAlignment = HorizontalAlignment.Center; chip.Height = 26; chip.Padding = new Thickness(14, 0, 14, 1); chip.Margin = new Thickness(0, 14, 0, 0); }
        all.MaxWidth = 250;
        // A little above the middle looks like the middle under a header.
        all.Margin = new Thickness(0, 0, 0, 16);
        return W.Frame(header, Middle(all));
    }

    /// <summary>In the middle from top to bottom.</summary>
    public static T Middle<T>(T e) where T : FrameworkElement { e.VerticalAlignment = VerticalAlignment.Center; return e; }
}

/// <summary>Spending per day as slim bars, the last one lit.</summary>
internal sealed class DayBars(IReadOnlyList<double> values) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (values.Count == 0 || w <= 0 || h <= 0) return;
        var peak = Math.Max(values.Max(), 1e-9);
        var gap = Math.Min(8, w / values.Count * 0.35);
        var bar = Math.Min(22, (w - gap * (values.Count - 1)) / values.Count);
        var step = values.Count > 1 ? (w - bar) / (values.Count - 1) : 0;
        for (var i = 0; i < values.Count; i++)
        {
            var tall = Math.Max(3, h * values[i] / peak);
            dc.DrawRoundedRectangle(Ui.White(i == values.Count - 1 ? 0.92 : 0.32), null, new Rect(i * step, h - tall, bar, tall), 3, 3);
        }
    }
}
