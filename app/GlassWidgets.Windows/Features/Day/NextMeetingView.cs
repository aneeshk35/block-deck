using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GlassWidgets.Features.Day;
using Trouble = GlassWidgets.Features.Day.NextMeetingStore.Trouble;

namespace GlassWidgets.Windows.Features.Day;

internal sealed class NextMeetingView(NextMeetingStore store) : FeatureView<NextMeetingStore>(store)
{
    protected override TimeSpan? Tick => Store.Still != null || !Store.Ready ? null : DayClock.ToNextMinute(DateTime.UtcNow);

    private static UIElement Page(UIElement body, string? note = null) => W.Frame(W.Header("nextMeeting", note == null ? null : W.Quiet(note)), body, 4);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        if (Store.Calendars is not { } all) return Page(DayUi.Ask(room, "calendar", "Looking at your calendar"));
        if (all.Count == 0) return Page(DayUi.Ask(room, "calendar", "Your next call, counted down", "See it coming and join it in one click. Your calendar is only read by this PC.", "Add your calendar", () => DayUi.OpenOptions(Store)));
        if (Store.Failure is { } failure)
            return Page(all.Any(c => c.Trouble == Trouble.Offline) ? DayUi.Ask(room, "calendar", failure, null, "Try again", Store.TryAgain)
                : all.Any(c => c.Trouble is Trouble.Gone or Trouble.NotCalendar) ? DayUi.Ask(room, "calendar", failure, null, "Open options", () => DayUi.OpenOptions(Store)) : DayUi.Ask(room, "calendar", failure));
        if (!Store.Ready) return Page(DayUi.Ask(room, "calendar", "Looking at your calendar"));

        var now = Store.Still ?? DateTime.UtcNow;
        // Too long to fit beside the name of the smallest one.
        var note = room == Room.Small ? null : Store.Note(now);
        var (hero, after) = NextMeetingStore.Pick(Store.Meetings, now);
        if (hero == null)
        {
            var (title, detail) = Store.Nothing(now);
            return Page(DayUi.Ask(room, "calendar", title, detail), note);
        }
        if (room == Room.Small) return Page(Square(hero, now));
        note ??= DayClock.SameDay(hero.Start, now) || hero.Start <= now ? null : "Nothing else today";
        var big = Hero(hero, now);
        big.VerticalAlignment = VerticalAlignment.Center;
        if (room == Room.Large)
        {
            big.Height = 58;
            return W.Frame(W.Header("nextMeeting", note == null ? null : W.Quiet(note)), DayUi.Dock(W.Stack(0, big, DayUi.Hair(10)), null, Agenda(after, now)), 10);
        }
        var rows = W.Stack(0, [.. after.Take(2).Select(m => W.Row(m.Title, mark: Mark.Of(m.Link == null ? "calendar" : "video"), value: m.Running(now) ? "now" : DayClock.When(m.Start, now), strong: false))]);
        return Page(DayUi.Dock(null, rows, big), note);
    }

    private static TextBlock Count(string value, double size, bool alert) => DayUi.Big(value, value.Length > 5 ? size * 0.68 : size, alert ? Ui.Alert : Ui.Primary);

    private Button? Join(NextMeetingStore.Meeting m, DateTime now) =>
        m.Link == null ? null : W.Chip("Join", () => { if (Store.Join(m) is { } url) OpenIn.Url(url); }, "video", (m.Start - now).TotalMinutes <= 10, $"Join on {m.Link.Service}");

    /// <summary>Small: how long until it starts, and what it is.</summary>
    private UIElement Square(NextMeetingStore.Meeting m, DateTime now)
    {
        var (value, unit) = NextMeetingStore.Countdown(m, now);
        var alert = Store.NeedsYou(m, now);
        var name = Ui.Text(unit, 11.5, alert ? Ui.Alert : Ui.Secondary);
        (name.VerticalAlignment, name.Margin) = (VerticalAlignment.Bottom, new Thickness(0, 0, 0, 7));
        var title = W.Wrapped(m.Title, 13, null, 2);
        (title.FontWeight, title.ToolTip) = (FontWeights.SemiBold, m.Title);
        // Close to the start the button matters more than the time.
        var join = (m.Start - now).TotalMinutes <= 10 ? Join(m, now) : null;
        var foot = W.Stack(join == null ? 1 : 6, title, (UIElement?)join ?? W.Quiet(m.Running(now) ? $"Ends {DayClock.Full(m.End)}" : $"{DayClock.Full(m.Start)} to {DayClock.Full(m.End)}"));
        return DayUi.Dock(DayUi.Shrink(W.Line(5, Count(value, 42, alert), name)), foot, new Grid());
    }

    /// <summary>Everything after the next one, by day. With many of them each gets a single line.</summary>
    private static UIElement Agenda(List<NextMeetingStore.Meeting> after, DateTime now)
    {
        if (after.Count == 0) return DayUi.Ask(Room.Medium, "check", "Nothing after that", "There's nothing else in the next 2 days.");
        const double room = 326 - 16 - 10 - 58 - 21;
        string Day(NextMeetingStore.Meeting m) => m.Running(now) || DayClock.SameDay(m.Start, now) ? "Later today" : DayClock.SameDay(m.Start, now.AddDays(1)) ? "Tomorrow" : DayClock.Date(m.Start, "dddd");
        var days = after.Select(Day).Distinct().Count();
        var tall = after.Count * 34 + days * 24 <= room;
        var rows = new List<FrameworkElement>();
        string? last = null;
        foreach (var m in after)
        {
            if (Day(m) is var day && day != last)
            {
                var name = DayUi.Section(last = day);
                // A name never stands alone at the end.
                name.Margin = new Thickness(0, rows.Count > 0 ? 6 : 0, 0, 2);
                rows.Add(name);
            }
            rows.Add(Line(m, now, tall));
        }
        var shown = DayUi.Fitting(rows, 326, room, 0);
        if (shown.Count < rows.Count && shown[^1].Height == 16) shown.RemoveAt(shown.Count - 1);
        return Plain(shown);
    }

    private static StackPanel Plain(List<FrameworkElement> rows) { var s = new StackPanel(); foreach (var r in rows) s.Children.Add(r); return s; }

    private static Grid Line(NextMeetingStore.Meeting m, DateTime now, bool tall)
    {
        var time = Ui.Text(m.Running(now) ? "Now" : DayClock.Full(m.Start), 12, tall ? Ui.Primary : Ui.Secondary, FontWeights.SemiBold, Ui.Display);
        var bar = new Border { Width = 3, CornerRadius = new CornerRadius(1.5), Background = Ui.White(m.Shared ? 0.8 : 0.3), Margin = new Thickness(0, 3, 10, 3), HorizontalAlignment = HorizontalAlignment.Left };
        var length = TimerText.Describe((int)(m.End - m.Start).TotalSeconds);
        var detail = string.Join(" · ", new[] { length, m.People > 1 ? $"{m.People} people" : null, m.Link?.Service }.Where(t => !string.IsNullOrEmpty(t)));
        var title = Ui.Text(m.Title, 12.5, null, FontWeights.SemiBold);
        FrameworkElement words = tall && detail.Length > 0 ? W.Stack(0, title, W.Quiet(detail)) : title;
        time.VerticalAlignment = words.VerticalAlignment = VerticalAlignment.Center;
        var g = new Grid { Height = tall ? 34 : 22, ColumnDefinitions = { new() { Width = new GridLength(66) }, new() { Width = new GridLength(13) }, new() }, ToolTip = m.Title, Children = { time, bar, words } };
        Grid.SetColumn(bar, 1);
        Grid.SetColumn(words, 2);
        return g;
    }

    private FrameworkElement Hero(NextMeetingStore.Meeting m, DateTime now)
    {
        var (value, unit) = NextMeetingStore.Countdown(m, now);
        var alert = Store.NeedsYou(m, now);
        var count = W.Stack(0, Count(value, Room == Room.Large ? 40 : 32, alert), Ui.Text(unit, 10.5, alert ? Ui.Alert : Ui.Secondary));
        (count.MinWidth, count.VerticalAlignment, count.Margin) = (46, VerticalAlignment.Center, new Thickness(0, 0, 14, 0));

        string[] parts = [m.Running(now) ? $"Ends {DayClock.Full(m.End)}" : $"{DayClock.Full(m.Start)} to {DayClock.Full(m.End)}", .. m.People > 1 ? [$"{m.People} people"] : Array.Empty<string>(), .. m.Link != null ? [m.Link.Service] : Array.Empty<string>()];
        var detail = new FitText(W.Quiet(""), [.. Enumerable.Range(0, parts.Length).Select(cut => string.Join(" · ", parts.Take(parts.Length - cut)))]);
        var words = W.Stack(3, Ui.Text(m.Title, 14.5, null, FontWeights.SemiBold), detail);
        words.VerticalAlignment = VerticalAlignment.Center;
        words.ToolTip = m.Title;
        return W.Split(new DockPanel { Children = { count, words } }, Join(m, now));
    }
}

/// <summary>The calendars that are read, never with their address.</summary>
internal sealed class CalendarList(NextMeetingStore store) : FeatureView<NextMeetingStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromMinutes(1);

    private static string Ago(DateTime then, DateTime now) => DateText.Short(then, now) is var t && t == "now" ? "just now" : t + " ago";

    protected override UIElement Build()
    {
        var now = DateTime.UtcNow;
        var all = W.Stack(10);
        foreach (var c in Store.Calendars ?? [])
        {
            var state = c.Trouble switch
            {
                Trouble.Offline => "Couldn't be reached",
                Trouble.Gone => "This link no longer works. Remove it and add a new one",
                Trouble.NotCalendar => "This link isn't a calendar. Copy the one that ends in .ics",
                Trouble.Server => "Its server had a problem. Asked again in a few minutes",
                _ => c.Read == null ? "Reading" : c.Unreadable > 0 ? $"{c.Unreadable} repeating {(c.Unreadable == 1 ? "event" : "events")} couldn't be read" : $"Read {Ago(c.Read.Value, now)}",
            };
            if (c.Trouble != Trouble.None && c.Read is { } read) state += $". Shows what was read {Ago(read, now)}";
            var words = W.Stack(1, Ui.Text(c.Title, 13), O.Note(c.Title == c.Service ? state : $"{c.Service}. {state}"));
            var row = W.Split(words, Confirm(c.Address, "Remove", () => Store.Remove(c), "Remove it?"));
            if (all.Children.Count > 0) row.Margin = new Thickness(0, 10, 0, 0);
            all.Children.Add(row);
        }
        if (Store.SaveProblem != null) all.Children.Add(O.Text(Store.SaveProblem, 11.5, Ui.Alert));
        all.Visibility = all.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        return all;
    }
}

internal static class NextMeetingOptions
{
    public static UIElement Make(NextMeetingStore store)
    {
        // Dots, like a key: whoever has the address can read the calendar.
        var box = O.Secret("Private calendar address");
        var problem = O.Text("", 11.5, Ui.Alert);
        problem.Visibility = Visibility.Collapsed;
        void Add()
        {
            problem.Text = store.Add(box.Password) ?? "";
            problem.Visibility = problem.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (problem.Text.Length == 0) box.Clear();
        }
        box.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Add(); } };
        return O.Stack(
            new CalendarList(store),
            W.Stack(6, O.Text("Add a calendar by its private address"), W.Split(box, O.Button("Add", Add)), problem),
            O.Note("Google Calendar: open Settings, choose your calendar and copy the Secret address in iCal format."),
            O.Note("Outlook on the web: open Settings, Calendar, Shared calendars, publish your calendar and copy the ICS link."),
            W.Line(16, O.Link("Google Calendar settings", () => OpenIn.Url("https://calendar.google.com/calendar/r/settings")), O.Link("Outlook calendar", () => OpenIn.Url("https://outlook.live.com/calendar/"))),
            DayUi.Divider(),
            O.Toggle("Only meetings", store.CallsOnly, store.SetCallsOnly, "Hide events without a call link or other people"),
            O.Note($"Anyone with the address can read that calendar, so it's stored encrypted on this PC and not shown again. Up to {NextMeetingStore.MostLinks} calendars, read every 10 minutes. Google and Outlook can take a while to put a change in the link."));
    }
}
