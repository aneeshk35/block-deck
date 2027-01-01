using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

internal sealed class TokenCounterView : FeatureView<TokenCounterStore>
{
    private bool _over;
    // What lights up while something is dragged over the widget. Changed in place: a redraw then would detach the
    // element Windows is about to report the drag on.
    private Rectangle? _edge;

    public TokenCounterView(TokenCounterStore store) : base(store)
    {
        if (store.IsSample) return;
        AllowDrop = true;
        DragEnter += OnDrag;
        DragOver += OnDrag;
        DragLeave += (_, _) => Light(false);
        Drop += OnDrop;
    }

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var counted = Store.Trouble == null ? Store.Counted : null;
        var clear = Store.Counted == null ? null : W.IconButton("x", "Clear", Store.Clear, 9);
        var header = W.Header("tokenCounter", Store.Counted == null || room == Room.Small ? null : W.Chip("Paste", Paste), clear);
        var root = new Grid { Background = Brushes.Transparent };       // clear, but still a place to drop on
        root.Children.Add(W.Frame(header, counted == null ? Invite(room) : room switch { Room.Small => Short(counted), Room.Large => Long(counted), _ => Result(counted) }));
        if (counted != null) root.Children.Add(_edge = new Rectangle { RadiusX = 12, RadiusY = 12, StrokeThickness = 1, Margin = new Thickness(-6), IsHitTestVisible = false });
        Light(_over);
        return root;
    }

    private UIElement Invite(Room room)
    {
        var title = Store.Working ? "Counting" : Store.Trouble is { } t ? TokenCounterStore.Text(t) : room == Room.Small ? "Drop a file or text" : "Drop text or files here";
        var large = room == Room.Large;
        var line = W.Wrapped(title, large ? 15 : 12, Store.Trouble == null ? Ui.Primary : Ui.Alert, room == Room.Small ? 3 : 2);
        (line.FontWeight, line.TextAlignment) = (FontWeights.SemiBold, TextAlignment.Center);
        var paste = W.Chip("Paste", Paste, prominent: true);
        var sign = large ? Icons.Make("calculator", 36, Ui.White(0.8)) : null;
        if (sign != null) sign.Margin = new Thickness(0, 0, 0, 6);
        var words = W.Stack(9, sign, line, room == Room.Small ? paste : W.Line(8, paste, W.Chip("Choose a file", Choose)), room == Room.Small ? null : W.Quiet("Counted on this PC, never sent or saved"));
        foreach (FrameworkElement e in words.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
        words.Margin = new Thickness(10, 0, 10, 0);
        var zone = Ui.DashedBox(M.Middle(words));
        _edge = (Rectangle)zone.Children[0];
        if (!large) return zone;
        // What it will be priced for, chosen before there's anything to count.
        var model = Store.Model;
        var under = W.Split(W.Line(7, M.Middle(W.Quiet("Priced for")), Picker(model)), model == null ? null : W.Number(model.PriceText));
        under.Margin = new Thickness(0, 12, 0, 0);
        return M.Ends(zone, under);
    }

    /// <summary>The count and what it costs.</summary>
    private UIElement Short(CountedText counted)
    {
        var tokens = Store.Tokens ?? 0;
        var model = Store.Model;
        var all = M.Ends(M.Big(TokenEstimate.Rounded(tokens), "tokens, roughly", 32, 132), model == null ? M.Tip(W.Quiet(counted.Source), counted.Source)
            : W.Stack(0, W.Number(ModelsPrice.Cost(model.InputCost(tokens)), 15, Ui.Primary), M.Tip(W.Quiet("with " + model.Name), $"{counted.Source} as a prompt for {model.Name}")));
        all.Opacity = Store.Working ? 0.5 : 1;
        return all;
    }

    private UIElement Long(CountedText counted)
    {
        var tokens = Store.Tokens ?? 0;
        var model = Store.Model;
        var estimate = counted.Estimate;
        var cost = model == null ? null : M.Big(ModelsPrice.Cost(model.InputCost(tokens)), Store.OldPrices(DateTime.UtcNow)?.ToLowerInvariant() ?? (model.Varies ? "as a prompt, varies by hour" : "as a prompt"), 34, 150);
        var source = M.Tip(W.Quiet($"{counted.Source}: {Format.Compact(estimate.Scalars)} characters, {Format.Compact(estimate.Words)} words"), counted.Source);
        var top = W.Stack(0, W.Columns(16, M.Big(TokenEstimate.Rounded(tokens), "tokens, roughly", 34, 150), cost ?? (UIElement)W.Wrapped("Prices will appear once the model list loads.", 11, Ui.Secondary, 3)), M.Down(4, source), M.Rule(10, 6));
        top.Children.Add(Picker(model));
        if (model != null)
        {
            var over = model.Context > 0 && tokens > model.Context;
            top.Children.Add(Line(model.Context > 0 ? $"Of its {ModelsPrice.Context(model.Context)} context" : "Of its context", TokenCounterStore.Share(tokens, model.Context), over));
            var bar = W.MeterBar(model.Context > 0 ? (double)tokens / model.Context : 0, 4, over ? Ui.Alert : null);
            bar.Margin = new Thickness(0, 3, 0, 0);
            top.Children.Add(bar);
        }
        DockPanel.SetDock(top, Dock.Top);
        var body = new DockPanel { Opacity = Store.Working ? 0.5 : 1, Children = { top } };
        if (Store.Elsewhere(4) is { Count: > 0 } others)
        {
            var label = W.Stack(0, M.Rule(12, 8), Ui.Label("The same text elsewhere"));
            label.Margin = new Thickness(0, 0, 0, 2);
            DockPanel.SetDock(label, Dock.Top);
            body.Children.Add(label);
            body.Children.Add(M.Share(24, others.Select(o => W.Row(o.Model.Name, o.Model.Maker, value: ModelsPrice.Cost(o.Cost), onClick: () => Store.Choose(o.Model), tip: $"Price it for {o.Model.Name} instead"))));
        }
        return M.Ends(body, Note(counted, model));
    }

    private static TextBlock Note(CountedText counted, ModelsEntry? model)
    {
        var margin = counted.Estimate.Margin(model?.Maker ?? "");
        return M.Tip(W.Quiet(margin is { } off ? $"A rough estimate, can be {off}% off" : "A guess, could be far off"), margin == null
            ? "Emoji, symbols, codes and some scripts are split very differently by each maker."
            : "Worked out from words, digits and punctuation. Each maker splits text its own way, so the exact count differs.");
    }

    private UIElement Result(CountedText counted)
    {
        var model = Store.Model;
        var tokens = Store.Tokens ?? 0;
        var left = M.Middle(W.Stack(1, M.Shrink(W.Number(TokenEstimate.Rounded(tokens), 32, Ui.Primary), 118, 43), W.Quiet("tokens, roughly"), M.Tip(W.Quiet(counted.Source), counted.Source)));

        var right = new StackPanel();
        right.Children.Add(Picker(model));
        if (model == null) right.Children.Add(W.Wrapped("Prices will appear once the model list loads.", 10.5, Ui.Secondary, 2));
        else
        {
            var old = Store.OldPrices(DateTime.UtcNow);
            right.Children.Add(Line(old ?? (model.Varies ? "As a prompt, varies by hour" : "As a prompt"), ModelsPrice.Cost(model.InputCost(tokens))));
            right.Children.Add(Line(model.Context > 0 ? $"Of its {ModelsPrice.Context(model.Context)} context" : "Of its context", TokenCounterStore.Share(tokens, model.Context), model.Context > 0 && tokens > model.Context));
            var bar = W.MeterBar(model.Context > 0 ? (double)tokens / model.Context : 0, 3.5);
            bar.Margin = new Thickness(0, 3, 0, 0);
            right.Children.Add(bar);
        }
        var body = M.Sides(118, 18, left, M.Ends(right, Note(counted, model)));
        body.Opacity = Store.Working ? 0.5 : 1;
        return body;
    }

    private static UIElement Line(string title, string value, bool alert = false)
    {
        var s = W.Split(M.Middle(W.Quiet(title)), W.Number(value, 11.5, alert ? Ui.Alert : Ui.Primary));
        s.Height = 18;
        return s;
    }

    // ---- The model it's priced for

    private Button Picker(ModelsEntry? model)
    {
        var name = W.Strong(model?.Name ?? "No model list yet");
        name.MaxWidth = 168;
        Button? b = null;
        b = W.Flat(W.Line(5, name, Icons.Make("chevronDown", 8, Ui.Secondary)), () => Makers(b!), "Choose the model to price it for");
        b.Height = 20;
        b.HorizontalContentAlignment = HorizontalAlignment.Left;
        b.IsEnabled = Store.Models.Count > 0;
        return M.Tip(b, "Choose the model to price it for");
    }

    /// <summary>First the makers, then the models of the one that's picked: the list has hundreds.</summary>
    private void Makers(Button button)
    {
        var under = button.IsDescendantOf(this) ? button.TransformToAncestor(this).TransformBounds(new Rect(button.RenderSize)) : new Rect(0, 24, ActualWidth, 20);
        void Show(IEnumerable<MenuItem> items)
        {
            var menu = new ContextMenu { Template = LongMenu, PlacementTarget = this, Placement = PlacementMode.Bottom, PlacementRectangle = under };
            foreach (var i in items) menu.Items.Add(i);
            menu.IsOpen = true;
        }
        MenuItem Item(string title, bool current, Action onClick)
        {
            var i = new MenuItem { Header = title, FontWeight = current ? FontWeights.SemiBold : FontWeights.Normal };
            // Once this menu has closed.
            i.Click += (_, _) => Dispatcher.BeginInvoke(onClick);
            return i;
        }
        void All() => Show(Store.Makers.Select(maker => Item($"{maker.Name}  \u203A", maker.Name == Store.Model?.Maker, () =>
            Show(maker.Models.Select(m => Item($"{m.Name}   {m.PriceText}", m.Id == Store.Model?.Id, () => Store.Choose(m))).Prepend(Item("\u2039  All makers", false, All))))));
        All();
    }

    /// <summary>The app's menus, with a scroll bar.</summary>
    private static readonly ControlTemplate LongMenu = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate TargetType="ContextMenu" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
          <Border Background="#2C2C2F" BorderBrush="#33FFFFFF" BorderThickness="1" CornerRadius="9" Padding="4">
            <ScrollViewer MaxHeight="340" VerticalScrollBarVisibility="Auto"><ItemsPresenter/></ScrollViewer>
          </Border>
        </ControlTemplate>
        """);

    // ---- Where the text comes from: only ever a click or a drop

    private void Paste()
    {
        try
        {
            if (Clipboard.ContainsFileDropList()) { Count([.. Clipboard.GetFileDropList().OfType<string>()]); return; }
            var text = Clipboard.ContainsText() ? Clipboard.GetText() : "";
            if (text.Length == 0) Store.Fail(CountTrouble.NothingCopied); else _ = Store.Count(text, "pasted text");
        }
        catch (ExternalException) { Store.Fail(CountTrouble.Busy); }
    }

    private void Count(string[] files) { if (files.Length == 0) Store.Fail(CountTrouble.Unreadable); else _ = Store.Count(files); }

    // Later, so the click that asked is over before the window comes up.
    private void Choose() => Dispatcher.BeginInvoke(() =>
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose files to count", Multiselect = true, CheckFileExists = true };
        if (d.ShowDialog() == true) Count(d.FileNames);
    });

    private void Light(bool on)
    {
        _over = on;
        if (_edge == null) return;
        var dashed = _edge.StrokeDashArray is { Count: > 0 };
        _edge.Stroke = on ? Ui.White(dashed ? 0.7 : 0.5) : dashed ? Ui.White(0.25) : null;
    }

    private static bool Takes(IDataObject d) => d.GetDataPresent(DataFormats.FileDrop) || d.GetDataPresent(DataFormats.UnicodeText);

    private void OnDrag(object sender, DragEventArgs e)
    {
        var ok = Takes(e.Data);
        e.Effects = !ok ? DragDropEffects.None : e.AllowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : e.AllowedEffects & DragDropEffects.Link;
        Light(ok && e.Effects != DragDropEffects.None);
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        Light(false);
        e.Handled = true;
        try
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files) Count(files);
            else if (e.Data.GetData(DataFormats.UnicodeText) is string text) _ = Store.Count(text, "dropped text");
            else Store.Fail(CountTrouble.Unreadable);
        }
        catch (ExternalException) { Store.Fail(CountTrouble.Unreadable); }
    }
}
