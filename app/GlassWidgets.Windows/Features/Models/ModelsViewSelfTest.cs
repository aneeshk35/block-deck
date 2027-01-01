using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

/// <summary>
/// These widgets in the states the made-up data doesn't show, in all three shapes: nothing may fail or be cut off. With a
/// folder in GLASSWIDGETS_PICTURES, the drawings are saved there.
/// </summary>
internal sealed class ModelsViewSelfTest : SelfTest
{
    public override Task Run() => ShapeSheet.OnUi(() =>
    {
        foreach (var (name, view) in States()) ShapeSheet.Draw("models-" + name, view, problem => Check(false, problem), () => Check(true, name));
    });

    private static IEnumerable<(string, Func<FeatureView>)> States()
    {
        var now = DateTime.UtcNow;

        // ---- AI status
        FeatureView Status(Dictionary<AiService, AiHealth>? found) { var s = new AiStatusStore(false); if (found != null) s.Show(found, now); return new AiStatusView(s); }
        Dictionary<AiService, AiHealth> All(AiHealth h) => AiStatusStore.Everything.ToDictionary(s => s, _ => h);
        yield return ("status-checking", () => Status(null));
        yield return ("status-fine", () => Status(All(new(AiLevel.Fine))));
        yield return ("status-unknown", () => Status(All(AiHealth.Unknown)));
        yield return ("status-many", () => Status(All(new(AiLevel.Outage, "Elevated errors on every model and in the apps for people who signed in with a company account"))));
        yield return ("status-one", () => Status(new(All(new(AiLevel.Fine))) { [AiService.Cursor] = new(AiLevel.Outage, "Elevated errors on every model and in the apps for people who signed in with a company account"), [AiService.Grok] = AiHealth.Unknown, [AiService.GitHub] = new(AiLevel.Maintenance) }));

        // ---- Bills
        FeatureView Bills(List<BillRow>? rows, double? budget = null, bool history = false)
        {
            var s = new ProviderBillsStore(true);
            var days = s.State.History;
            s.Show(new BillsState(ModelsCalendar.Month(now), rows ?? [], history ? days : [], []));
            s.SetBudget(new BillBudget(budget));
            return new ProviderBillsView(s);
        }
        var bills = ProviderBillsStore.Everyone;
        yield return ("bills-loading", () => new ProviderBillsView(new ProviderBillsStore(false)));
        yield return ("bills-setup", () => Bills(null));
        yield return ("bills-over", () => Bills([.. bills.Select(p => new BillRow(p, 4321.5, "this key", now))], 900, true));
        yield return ("bills-plain", () => Bills([new(BillProvider.Anthropic, 74.12, null, now)], null, true));
        yield return ("bills-gap", () => Bills([new(BillProvider.Anthropic, 74.12, null, now.AddDays(-2), ModelsProblem.Offline), new(BillProvider.OpenAI, Problem: ModelsProblem.Rejected), new(BillProvider.Xai)], 200));
        yield return ("bills-failed", () => Bills([.. bills.Select(p => new BillRow(p, Problem: ModelsProblem.NeedsManagementKey))], 200));

        // ---- Credits
        FeatureView Credits(List<CreditRow> rows, bool history = true)
        {
            var s = new CreditsLeftStore(true);
            s.Show(s.State with { Rows = rows, Readings = history ? s.State.Readings : [] });
            return new CreditsLeftView(s);
        }
        yield return ("credits-loading", () => new CreditsLeftView(new CreditsLeftStore(false)));
        yield return ("credits-setup", () => Credits([]));
        yield return ("credits-refused", () => Credits([new(CreditProvider.OpenRouter, Problem: ModelsProblem.NeedsManagementKey)]));
        yield return ("credits-one", () => Credits([new(CreditProvider.OpenRouter, 42.18, 4.4, At: now)]));
        yield return ("credits-new", () => Credits([new(CreditProvider.Runpod, 2.4, At: now)], false));
        yield return ("credits-two", () => Credits([new(CreditProvider.OpenRouter, 3.1, 4.4, At: now), new(CreditProvider.Xai, 18.5, 0.6, At: now)]));
        yield return ("credits-four", () => Credits([new(CreditProvider.OpenRouter, 12345.6, 4.4, At: now), new(CreditProvider.Xai, 18.5, 0.6, At: now.AddDays(-1), Problem: ModelsProblem.Offline), new(CreditProvider.Runpod, Problem: ModelsProblem.Rejected), new(CreditProvider.HuggingFace, 31, Invoiced: true, At: now)]));

        // ---- Model board
        FeatureView Board(Action<ModelBoardStore> change) { var s = new ModelBoardStore(true); change(s); return new ModelBoardView(s); }
        yield return ("board-loading", () => new ModelBoardView(new ModelBoardStore(false)));
        yield return ("board-retiring", () => Board(s => s.SetTab(BoardTab.Retiring)));
        yield return ("board-none", () => Board(s => s.SetMakers(["Nobody"])));
        yield return ("board-no-shutdowns", () => Board(s => { s.SetMakers(["Anthropic"]); s.SetTab(BoardTab.Retiring); }));
        yield return ("board-long", () => Board(s => s.Show(new(now.AddDays(-3), [.. Enumerable.Range(0, 40).Select(i => new ModelsEntry("x/" + i, "A Model With Quite a Long Name 405B Instruct", "A Maker With a Name", now.AddDays(-i * 30), 12.5, 1500, 1_048_576))]))));

        // ---- Token counter
        FeatureView Tokens(Action<TokenCounterStore> change) { var s = new TokenCounterStore(true); change(s); return new TokenCounterView(s); }
        yield return ("tokens-empty", () => Tokens(s => s.Clear()));
        yield return ("tokens-trouble", () => Tokens(s => s.Fail(CountTrouble.TooBig)));
        yield return ("tokens-no-prices", () => Tokens(s => s.Show(new(now, []))));
        yield return ("tokens-too-long", () => Tokens(s => s.Show(new(now.AddDays(-3), [new("x/b", "A Model With Quite a Long Name 405B Instruct", "Anthropic", now, 75, 100, 9_000) { Varies = true }, new("x/c", "Another Model With a Long Name", "A Maker With a Name", now, 1, 1, 100)]))));

        // ---- Local models
        LocalModel Loaded(string name, double gb, LocalApp app = LocalApp.Ollama) => new(app, name, name, (long)(gb * 1e9), now.AddMinutes(4));
        FeatureView Local(LocalAppState ollama, LocalAppState studio, params LocalModel[] models)
        {
            var s = new LocalModelsStore(true);
            s.Show((ollama, [.. models]), (studio, []), new() { [LocalApp.Ollama] = "ollama", [LocalApp.LmStudio] = "studio" });
            return new LocalModelsView(s);
        }
        yield return ("local-loading", () => new LocalModelsView(new LocalModelsStore(false)));
        yield return ("local-none", () => Local(LocalAppState.NotInstalled, LocalAppState.NotInstalled));
        yield return ("local-ready", () => Local(LocalAppState.Running, LocalAppState.Running));
        yield return ("local-off", () => Local(LocalAppState.NotRunning, LocalAppState.NotInstalled));
        yield return ("local-locked", () => Local(LocalAppState.NotInstalled, LocalAppState.Refused));
        yield return ("local-one", () => Local(LocalAppState.Running, LocalAppState.NotRunning, Loaded("hf.co/unsloth/a-model-with-a-long-name-GGUF:Q4_K_M", 8.1)));
        yield return ("local-six", () => Local(LocalAppState.Running, LocalAppState.NotRunning, [.. Enumerable.Range(1, 6).Select(i => Loaded("qwen3.5:" + i * 9 + "b", 22 - i * 3))]));

        // ---- Pulse
        FeatureView Pulse(PulseHour? hour, ModelsProblem? problem = null) { var s = new LlmPulseStore(true); s.Show(hour, "someone", problem, null); return new LlmPulseView(s); }
        yield return ("pulse-loading", () => new LlmPulseView(new LlmPulseStore(false)));
        yield return ("pulse-quiet", () => Pulse(new PulseHour(now)));
        yield return ("pulse-refused", () => Pulse(null, ModelsProblem.Rejected));
        yield return ("pulse-server", () => Pulse(null, ModelsProblem.Server));
        yield return ("pulse-failing", () => Pulse(new PulseHour(now.AddHours(-3)) { Requests = 1_284_000, Errors = 310_000, Cost = 23123.12, P50 = 101.24, P95 = 640, Line = [0, 0, 0, 90_000, 200_000, 250_000, 240_000, 210_000, 190_000, 180_000, 160_000, 150_000] }, ModelsProblem.Rejected));
    }
}

/// <summary>Draws a view in the three shapes, for self-tests: without a desktop, and with a check that nothing is cut off.</summary>
internal static class ShapeSheet
{
    /// <summary>Runs drawing work on a thread of its own that may make windows.</summary>
    public static Task OnUi(Action work)
    {
        var done = new TaskCompletionSource();
        var t = new Thread(() =>
        {
            try { work(); done.SetResult(); } catch (Exception e) { done.SetException(e); }
            finally { System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        return done.Task;
    }

    public static void Draw(string name, Func<FeatureView> make, Action<string> problem, Action fine, Brush? backdrop = null, bool bare = false, IReadOnlyList<WidgetSize>? sizes = null)
    {
        var wide = Math.Max(1060, (sizes ?? WidgetSizes.All).Max(z => z.Span.X) + GlassPanel.Edge * 2);
        var row = new WrapPanel { Width = wide, Background = backdrop ?? Offscreen.Backdrop };
        var views = new List<(FeatureView View, Room Room)>();
        foreach (var size in sizes ?? WidgetSizes.All)
        {
            var view = make();
            view.Fit(size.Span);
            var glass = new GlassPanel(size.Span.X, size.Span.Y, false, AppSettings.DefaultTint, bare: bare, clear: bare);
            glass.Show(view);
            row.Children.Add(glass);
            views.Add((view, size.Room));
            view.Rebuild();
        }
        // No window: one would have to belong to the app, and the self-tests don't have one.
        for (var i = 0; i < 2; i++) { row.Measure(new Size(wide, double.PositiveInfinity)); row.Arrange(new Rect(row.DesiredSize)); row.UpdateLayout(); }
        foreach (var (view, room) in views)
        {
            if (view.Broken is { } broken) problem($"{name} {room}: {broken}"); else fine();
            foreach (var cut in Offscreen.CutOff(view)) problem($"{name} {room}: {cut}");
        }
        if (Environment.GetEnvironmentVariable("GLASSWIDGETS_PICTURES") is { Length: > 0 } dir) Offscreen.Save(row, Path.Combine(Directory.CreateDirectory(dir).FullName, name + ".png"), 1);
    }
}
