using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Day;
using Search = GlassWidgets.Features.Day.WeatherStore.Search;

namespace GlassWidgets.Windows.Features.Day;

internal sealed class WeatherView(WeatherStore store) : FeatureView<WeatherStore>(store)
{
    protected override TimeSpan? Tick => Store.IsSample || Store.Where == null ? null : TimeSpan.FromMinutes(1);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        if (Store.Where is not { } place) return Setup(room);
        var now = DateTime.UtcNow;
        if (Store.Current(now) is not { } f)
            return W.Frame(W.HeaderNamed(place.Name, "place"), Store.Failed ? DayUi.Ask(room, "cloud", "Couldn't get the weather", "Check your connection. It also tries again by itself every few minutes.", "Try again", Store.RefreshNow)
                : DayUi.Ask(room, "cloudy", "Getting the weather"));
        return room switch { Room.Small => Square(place, f, now), Room.Medium => Wide(place, f, now), _ => Full(place, f, now) };
    }

    private static TextBlock City(WeatherStore.Place place) { var t = Ui.Text(place.Name, 13.5, null, FontWeights.SemiBold); t.ToolTip = place.Region.Length > 0 ? $"{place.Name}, {place.Region}" : place.Name; return t; }

    private UIElement Square(WeatherStore.Place place, WeatherStore.Forecast f, DateTime now) =>
        DayUi.Dock(W.Stack(0, City(place), DayUi.Shrink(DayUi.Big(Store.Degrees(f.Celsius), 50))), Sky(f, now, HorizontalAlignment.Left), new Grid());

    private UIElement Wide(WeatherStore.Place place, WeatherStore.Forecast f, DateTime now) => DayUi.Dock(Top(place, f, now), Hours(f, now), new Grid());

    private UIElement Full(WeatherStore.Place place, WeatherStore.Forecast f, DateTime now)
    {
        var days = (f.Days ?? []).Where(d => d.Noon > now.AddHours(-12)).Take(5).ToList();
        var facts = new[]
        {
            f.FeelsLike is { } feels ? DayUi.Fact("Feels like", Store.Degrees(feels)) : null, f.Humidity is { } wet ? DayUi.Fact("Humidity", $"{Math.Round(wet)}%") : null,
            f.Wind is { } wind ? DayUi.Fact("Wind", WeatherStore.Speed(wind)) : null, WeatherStore.Sun(f, now) is var (name, at) ? DayUi.Fact(name, DayClock.Full(at.AddSeconds(f.UtcOffset), TimeZoneInfo.Utc)) : null,
        }.OfType<UIElement>().ToArray();
        var top = W.Stack(0, Top(place, f, now), DayUi.Hair(9), Hours(f, now), DayUi.Hair(9));
        if (days.Count == 0) return DayUi.Dock(top, null, DayUi.Ask(Room.Medium, "calendar", "The coming days", "They appear the next time the weather is read."));
        double low = days.Min(d => d.Low), high = days.Max(d => d.High);
        var list = new Grid();
        foreach (var d in days)
        {
            list.RowDefinitions.Add(new RowDefinition());
            var row = Day(d, f, low, high, DayClock.SameDay(d.Noon.AddSeconds(f.UtcOffset), now.AddSeconds(f.UtcOffset), TimeZoneInfo.Utc));
            Grid.SetRow(row, list.RowDefinitions.Count - 1);
            list.Children.Add(row);
        }
        return DayUi.Dock(top, facts.Length == 0 ? null : W.Stack(0, DayUi.Hair(9), W.Columns(8, facts)), list);
    }

    /// <summary>The place and temperature at the left, the sky at the right.</summary>
    private UIElement Top(WeatherStore.Place place, WeatherStore.Forecast f, DateTime now)
    {
        var top = W.Split(W.Stack(-1, City(place), DayUi.Shrink(DayUi.Big(Store.Degrees(f.Celsius), 42))), Sky(f, now, HorizontalAlignment.Right));
        top.Height = 64;
        return top;
    }

    private StackPanel Sky(WeatherStore.Forecast f, DateTime now, HorizontalAlignment side)
    {
        var (name, icon) = WeatherStore.Condition(f.Code, f.Day);
        var sky = Icons.Make(icon, 19);
        if (name.Length > 0) { sky.ToolTip = name; System.Windows.Automation.AutomationProperties.SetName(sky, name); }
        sky.Margin = new Thickness(0, 0, 0, 4);
        var words = WeatherStore.Outlook(f, now) ?? name;
        var all = W.Stack(0, sky, words.Length > 0 ? DayUi.Shrink(W.Strong(words)) : null, DayUi.Shrink(W.Quiet(Detail(f, now))));
        foreach (FrameworkElement line in all.Children) line.HorizontalAlignment = side;
        return all;
    }

    /// <summary>The next six hours, side by side.</summary>
    private UIElement Hours(WeatherStore.Forecast f, DateTime now)
    {
        var hours = f.Hours.Where(h => h.Time > now.AddHours(-1)).Take(6).ToList();
        return W.Columns(0, [.. hours.Select((h, i) =>
        {
            var (name, icon) = i == 0 ? WeatherStore.Condition(f.Code, f.Day) : WeatherStore.Condition(h.Code, h.Day);
            var sky = Icons.Make(icon, 15);
            sky.Height = 20;
            if (name.Length > 0) sky.ToolTip = name;
            var all = W.Stack(1, W.Quiet(i == 0 ? "Now" : DayClock.Hour(h.Time.AddSeconds(f.UtcOffset), TimeZoneInfo.Utc)), sky, Ui.Text(Store.Degrees(i == 0 ? f.Celsius : h.Celsius), 13, null, FontWeights.SemiBold, Ui.Display));
            foreach (FrameworkElement line in all.Children) line.HorizontalAlignment = HorizontalAlignment.Center;
            return (UIElement)all;
        })]);
    }

    private Grid Day(WeatherStore.Daily d, WeatherStore.Forecast f, double low, double high, bool today)
    {
        var (name, icon) = WeatherStore.Condition(d.Code, true);
        var g = new Grid { VerticalAlignment = VerticalAlignment.Center };
        void Put(FrameworkElement e, double width, HorizontalAlignment side)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = width > 0 ? new GridLength(width) : new GridLength(1, GridUnitType.Star) });
            (e.HorizontalAlignment, e.VerticalAlignment) = (side, VerticalAlignment.Center);
            Grid.SetColumn(e, g.ColumnDefinitions.Count - 1);
            g.Children.Add(e);
        }
        Put(Ui.Text(today ? "Today" : DayClock.Date(d.Noon.AddSeconds(f.UtcOffset), "ddd", TimeZoneInfo.Utc), 12.5, null, FontWeights.SemiBold), 50, HorizontalAlignment.Left);
        Put(Icons.Make(icon, 15), 20, HorizontalAlignment.Center);
        // Less than this is as good as dry.
        Put(W.Number(d.Chance >= 15 ? $"{Math.Round(d.Chance.Value)}%" : ""), 42, HorizontalAlignment.Center);
        Put(Ui.Text(Store.Degrees(d.Low), 12.5, Ui.Secondary, FontWeights.SemiBold, Ui.Display), 32, HorizontalAlignment.Right);
        var range = new RangeBar { From = (d.Low - low) / Math.Max(high - low, 1), To = (d.High - low) / Math.Max(high - low, 1), At = today ? (f.Celsius - low) / Math.Max(high - low, 1) : null, Margin = new Thickness(10, 0, 10, 0) };
        Put(range, 0, HorizontalAlignment.Stretch);
        Put(Ui.Text(Store.Degrees(d.High), 12.5, null, FontWeights.SemiBold, Ui.Display), 32, HorizontalAlignment.Right);
        if (name.Length > 0) g.ToolTip = name;
        return g;
    }

    private string Detail(WeatherStore.Forecast f, DateTime now)
    {
        if (WeatherStore.Age(f, now) is { } age) return Store.Failed ? $"No connection, {age}" : age;
        return string.Join(", ", new[] { f.High is { } h ? $"High {Store.Degrees(h)}" : null, f.Low is { } l ? $"low {Store.Degrees(l)}" : null }.OfType<string>());
    }

    private UIElement Setup(Room room)
    {
        var field = Keep("city", () =>
        {
            var f = W.Field("Your city", Store.Find);
            f.MaxLength = 100;
            f.TextChanged += (_, _) => Store.ClearSearch();
            return f;
        });
        var found = W.Stack(4, field);
        foreach (var e in WeatherCities.Results(Store, () => field.Text = "")) found.Children.Add(e);
        const string ask = "Type a city and press Enter to see its weather.";
        if (room == Room.Small)
        {
            if (Store.Looking == Search.Idle) found.Children.Add(WeatherCities.Hint(ask));
            return W.Frame(W.Header("weather"), found);
        }
        if (room == Room.Medium)
        {
            return W.Frame(W.Header("weather"), DayUi.Dock(found, null, Store.Looking == Search.Idle ? DayUi.Ask(room, "cloudy", "Your weather", ask) : new Grid()), 6);
        }
        // The list grows downwards, so the field stays where it is.
        var words = DayUi.Ask(room, "cloudy", "Your weather", ask);
        words.Margin = new Thickness(0, 26, 0, 18);
        return W.Frame(W.Header("weather"), DayUi.Dock(words, null, new Border { Child = found, Width = 240 }));
    }
}

/// <summary>A day's coldest to warmest on a line that spans the whole week's, with a dot for now.</summary>
internal sealed class RangeBar : FrameworkElement
{
    public double From { get; init; }
    public double To { get; init; }
    public double? At { get; init; }

    public RangeBar() => Height = 8;

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, top = ActualHeight / 2 - 2;
        if (w <= 0) return;
        dc.DrawRoundedRectangle(Ui.White(0.12), null, new Rect(0, top, w, 4), 2, 2);
        dc.DrawRoundedRectangle(Ui.White(0.7), null, new Rect(w * From, top, Math.Max(4, w * (To - From)), 4), 2, 2);
        if (At is not { } at) return;
        var middle = new Point(Math.Clamp(w * at, 3, w - 3), ActualHeight / 2);
        dc.DrawEllipse(Ui.Ink, null, middle, 4.5, 4.5);
        dc.DrawEllipse(Ui.Primary, null, middle, 3, 3);
    }
}

/// <summary>What a search for a city found, for the widget and its options.</summary>
internal static class WeatherCities
{
    public static TextBlock Hint(string text) { var t = W.Wrapped(text, 10.5, Ui.Secondary); t.Margin = new Thickness(0, 4, 0, 0); return t; }

    public static IEnumerable<UIElement> Results(WeatherStore store, Action chosen) => store.Looking switch
    {
        Search.Searching => [Hint("Looking")],
        Search.None => [Hint("No city by that name.")],
        Search.Failed => [Hint("Couldn't search. Check your connection.")],
        Search.Found => store.Matches.Select(p => W.Row(p.Name, p.Region, onClick: () => { store.Choose(p); chosen(); }, tip: p.Region.Length > 0 ? $"{p.Name}, {p.Region}" : p.Name)),
        _ => [],
    };
}

internal static class WeatherOptions
{
    private static string _city = "";

    public static UIElement Make(WeatherStore store)
    {
        var field = O.Field("Type a city, press Enter", _city, t => { _city = t; store.ClearSearch(); }, store.Find);
        field.MaxLength = 100;
        var place = Ui.Text(store.Where is not { } w ? "Nothing yet" : w.Region.Length == 0 ? w.Name : $"{w.Name}, {w.Region}", 12.5, Ui.Secondary);
        place.MaxWidth = 230;
        return O.Stack(
            O.Setting("Showing", null, place),
            W.Stack(4, field, new LivePart(store, () => W.Stack(4, [.. WeatherCities.Results(store, () => { _city = ""; field.Text = ""; })]))),
            O.Pick("Temperature", [(WeatherStore.Unit.Auto, "Same as this PC"), (WeatherStore.Unit.Celsius, "Celsius"), (WeatherStore.Unit.Fahrenheit, "Fahrenheit")], store.Degree, store.SetUnit),
            O.Note("The city you type goes to Open-Meteo to find it. For the forecast, only a position rounded to about 1 km is sent. Rain times are most precise in North America and Central Europe, and estimated from the hourly forecast elsewhere."),
            O.Link("Weather data by Open-Meteo.com", () => OpenIn.Url(WeatherStore.Website)));
    }
}
