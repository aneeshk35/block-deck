namespace GlassWidgets;

/// <summary>How Clean Up lines widgets up.</summary>
public enum Arrangement
{
    /// <summary>Each widget goes to the free spot nearest where it is.</summary>
    Nearest,
    /// <summary>One balanced block in the middle of the screen.</summary>
    Centered,
    Left,
    Right,
}

public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public bool Meets(Box o) => X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom;
    public double Overlap(Box o) => Math.Max(0, Math.Min(Right, o.Right) - Math.Max(X, o.X)) * Math.Max(0, Math.Min(Bottom, o.Bottom) - Math.Max(Y, o.Y));
}

/// <summary>How many half steps of the grid a widget takes, across and down. A small widget is 2 by 2, a wide one 4 by 2.</summary>
public readonly record struct Span(int Width, int Height)
{
    public double X => Width * DesktopGrid.Half - DesktopGrid.Gap;
    public double Y => Height * DesktopGrid.Half - DesktopGrid.Gap;
    public int Area => Width * Height;
    public bool Whole => Width % 2 == 0 && Height % 2 == 0;
}

/// <summary>
/// The invisible grid on one screen. One small widget is a whole step; cells are half a step, so widgets can grow in
/// between. The grid sits in the middle of the screen, so the margins match on both sides. y grows downward.
/// </summary>
public sealed class DesktopGrid
{
    public const double Unit = 164, Gap = 30, Step = Unit + Gap, Half = Step / 2;

    public readonly record struct Cell(int Column, int Row);
    public sealed record Item(string Id, Span Span, Box Frame);

    /// <summary>Whole steps, each two cells.</summary>
    public int Columns { get; }
    public int Rows { get; }
    private readonly double _left, _top;

    /// <summary>`visible` is the screen without the taskbar.</summary>
    public DesktopGrid(Box visible, double margin = 16)
    {
        double w = visible.Width - margin * 2, h = visible.Height - margin * 2;
        Columns = Math.Max(1, (int)((w + Gap) / Step));
        Rows = Math.Max(1, (int)((h + Gap) / Step));
        _left = Math.Round(visible.X + visible.Width / 2 - (Columns * Step - Gap) / 2);
        _top = Math.Round(visible.Y + visible.Height / 2 - (Rows * Step - Gap) / 2);
    }

    public Box Frame(Cell c, Span span) => new(_left + c.Column * Half, _top + c.Row * Half, span.X, span.Y);
    public bool Holds(Span span) => span.Width <= Columns * 2 && span.Height <= Rows * 2;

    public static IEnumerable<Cell> Covered(Cell c, Span span) =>
        Enumerable.Range(0, span.Height).SelectMany(r => Enumerable.Range(0, span.Width).Select(i => new Cell(c.Column + i, c.Row + r)));

    private bool Fits(Cell c, Span span, HashSet<Cell> taken) =>
        c.Column >= 0 && c.Row >= 0 && c.Row + span.Height <= Rows * 2 && c.Column + span.Width <= Columns * 2 && Covered(c, span).All(x => !taken.Contains(x));

    private IEnumerable<Cell> All(int by = 1)
    {
        for (var r = 0; r < Rows * 2; r += by) for (var c = 0; c < Columns * 2; c += by) yield return new Cell(c, r);
    }

    /// <summary>Cells that frames already cover, even partly.</summary>
    public HashSet<Cell> TakenBy(IEnumerable<Box> frames)
    {
        var list = frames.ToList();
        return All().Where(c => list.Any(f => f.Meets(Frame(c, new(1, 1))))).ToHashSet();
    }

    /// <summary>
    /// For a full screen: a little off the top right corner, and never right on top of another. Not compared exactly:
    /// Windows rounds places to whole pixels, so with scaling a widget isn't quite where it was put.
    /// </summary>
    public static Box Staggered(Box visible, double width, double height, IReadOnlyCollection<Box> others)
    {
        Box Corner(int i) => new(visible.Right - width - 24 - i % 12 * 28 - i / 12 * 9, visible.Y + 24 + i % 12 * 28, width, height);
        return Enumerable.Range(0, 100).Select(Corner).FirstOrDefault(c => !others.Any(o => Math.Abs(o.X - c.X) < 4 && Math.Abs(o.Y - c.Y) < 4), Corner(0));
    }

    /// <summary>The free spot closest to `frame`, or null when the screen is full. `fine` also allows spots between whole steps, when they're clearly closer.</summary>
    public Cell? Nearest(Box frame, Span span, HashSet<Cell> taken, bool fine = true)
    {
        (Cell Cell, double Distance)? best = null;
        foreach (var c in All(fine || !span.Whole ? 1 : 2))
        {
            if (!Fits(c, span, taken)) continue;
            var f = Frame(c, span);
            var d = Math.Sqrt(Math.Pow(f.X - frame.X, 2) + Math.Pow(f.Y - frame.Y, 2)) + (c.Column % 2 + c.Row % 2 > 0 && span.Whole ? 30 : 0);
            if (best == null || d < best.Value.Distance - 0.5) best = (c, d);
        }
        return best?.Cell;
    }

    /// <summary>The first free spot, from the top of the side `side` names.</summary>
    public Cell? FirstFree(Span span, HashSet<Cell> taken, Arrangement side = Arrangement.Right)
    {
        foreach (var by in span.Whole ? new[] { 2, 1 } : [1])
        {
            var starts = Enumerable.Range(0, Math.Max(0, Columns * 2 - span.Width) / by + 1).Select(c => c * by);
            foreach (var c in side == Arrangement.Left ? starts : starts.Reverse())
                for (var r = 0; r + span.Height <= Rows * 2; r += by)
                    if (Fits(new Cell(c, r), span, taken)) return new Cell(c, r);
        }
        return null;
    }

    private static readonly Span Small = new(2, 2);

    /// <summary>Where every item goes. Items there's no room for are left out.</summary>
    public Dictionary<string, Cell> Place(IReadOnlyList<Item> items, Arrangement how, HashSet<Cell>? already = null)
    {
        var taken = new HashSet<Cell>(already ?? []);
        var result = new Dictionary<string, Cell>();
        void Put(Item item, Cell cell) { result[item.Id] = cell; taken.UnionWith(Covered(cell, item.Span)); }
        // The neat rows below are made of one-step-tall widgets; with bigger ones, the biggest choose first.
        var even = items.All(i => i.Span is { Height: 2, Width: 2 or 4 });
        var fine = items.Any(i => !i.Span.Whole);

        if (how == Arrangement.Nearest)
        {
            double Off(Item i) => Nearest(i.Frame, i.Span, [], fine) is { } c ? Math.Abs(Frame(c, i.Span).X - i.Frame.X) + Math.Abs(Frame(c, i.Span).Y - i.Frame.Y) : 0;
            // Big ones first (they're harder to fit), then whichever is already closest to its spot.
            foreach (var item in items.OrderByDescending(i => i.Span.Area).ThenBy(Off).ToList())
                if (Nearest(item.Frame, item.Span, taken, fine) is { } cell) Put(item, cell);
        }
        else if (how is Arrangement.Left or Arrangement.Right)
        {
            if (!even)
            {
                foreach (var item in items.OrderByDescending(i => i.Span.Area))
                    if (FirstFree(item.Span, taken, how) is { } cell) Put(item, cell);
                return result;
            }
            // Columns two steps wide; small widgets pair up, so there are no holes in the middle.
            var bricks = new List<List<Item>>();
            List<Item>? single = null;
            foreach (var item in items)
            {
                if (item.Span.Width > 2) bricks.Add([item]);
                else if (single != null) { single.Add(item); single = null; }
                else bricks.Add(single = [item]);
            }
            if (single != null) { bricks.Remove(single); bricks.Add(single); }      // one left on its own goes last
            var i = 0;
            for (var band = 0; band < Columns / 2 && i < bricks.Count; band++)
            {
                var c = how == Arrangement.Left ? band * 4 : Columns * 2 - 4 - band * 4;
                for (var r = 0; r < Rows && i < bricks.Count; r++)
                {
                    Cell a = new(c, r * 2), b = new(c + 2, r * 2);
                    if (!Fits(a, Small, taken) || !Fits(b, Small, taken)) continue;
                    var brick = bricks[i++];
                    if (brick.Count == 1 && brick[0].Span.Width == 2) Put(brick[0], how == Arrangement.Left ? a : b);
                    else for (var k = 0; k < brick.Count; k++) Put(brick[k], k == 0 ? a : b);
                }
            }
            foreach (var item in bricks.Skip(i).SelectMany(b => b))
                if (FirstFree(item.Span, taken, how) is { } cell) Put(item, cell);
        }
        else if (even && taken.Count == 0 && BalancedRows(items) is { } lines)
        {
            var first = (Rows - lines.Count) / 2;
            for (var r = 0; r < lines.Count; r++)
            {
                var c = (Columns - lines[r].Sum(i => i.Span.Width / 2)) / 2;
                foreach (var item in lines[r]) { Put(item, new Cell(c * 2, (first + r) * 2)); c += item.Span.Width / 2; }
            }
        }
        else
        {
            var at = Frame(new Cell(0, 0), new Span(Columns * 2, Rows * 2));
            foreach (var item in items.OrderByDescending(i => i.Span.Area).ToList())
            {
                var middle = new Box(at.X + (at.Width - item.Span.X) / 2, at.Y + (at.Height - item.Span.Y) / 2, item.Span.X, item.Span.Y);
                if (Nearest(middle, item.Span, taken, fine) is { } cell) Put(item, cell);
            }
        }
        return result;
    }

    /// <summary>
    /// Splits items into rows that are each centered on the grid: every row's width is odd when the screen has an odd
    /// number of columns, and even when it's even, so no row sits half a cell off. Of the ways that work, picks the
    /// one closest to a neat wide rectangle.
    /// </summary>
    private List<List<Item>>? BalancedRows(IReadOnlyList<Item> items)
    {
        var cells = items.Sum(i => i.Span.Width / 2);
        if (cells == 0 || cells > Columns * Rows) return null;
        List<Item> wide = items.Where(i => i.Span.Width == 4).ToList(), small = items.Where(i => i.Span.Width == 2).ToList();
        var odd = Columns % 2 == 1;
        (List<List<Item>> Rows, double Score)? best = null;
        for (var count = 1; count <= Rows; count++)
        {
            var widths = Enumerable.Repeat(odd ? 1 : 2, count).ToArray();
            var rest = cells - widths.Sum();
            var shorter = !odd && cells % 2 == 1;       // one row has to be a cell short
            if (shorter) rest++;
            if (rest < 0 || rest % 2 != 0) continue;
            for (var i = 0; rest > 0 && widths.Any(w => w + 2 <= Columns); i++)
                if (widths[i % count] + 2 <= Columns) { widths[i % count] += 2; rest -= 2; }
            if (rest != 0) continue;
            if (shorter) widths[count - 1]--;
            // Every odd row needs a small widget of its own.
            if (small.Count < widths.Count(w => w % 2 == 1)) continue;
            var wides = new Queue<Item>(wide);
            var smalls = new Queue<Item>(small);
            var lines = new List<List<Item>>();
            for (var r = 0; r < count; r++)
            {
                var left = widths[r];
                var line = new List<Item>();
                // Spread the wide ones over the rows still to come.
                var share = (int)Math.Ceiling(wides.Count / (double)(count - r));
                while (line.Count < share && left >= 2 && wides.Count > 0) { line.Add(wides.Dequeue()); left -= 2; }
                var owed = widths.Skip(r + 1).Count(w => w % 2 == 1);
                while (left > 0 && smalls.Count > owed) { line.Add(smalls.Dequeue()); left--; }
                while (left >= 2 && wides.Count > 0) { line.Add(wides.Dequeue()); left -= 2; }
                if (left != 0) break;
                // Alternate which side the wide ones sit on, so the seams don't line up like a wall.
                if (r % 2 == 1) line.Reverse();
                lines.Add(line);
            }
            if (lines.Count != count || wides.Count > 0 || smalls.Count > 0) continue;
            double longest = widths.Max(), uneven = widths.Max() - widths.Min();
            var score = Math.Abs(Math.Log(longest / count / 1.6)) + uneven * 0.35;
            if (best == null || score < best.Value.Score) best = (lines, score);
        }
        return best?.Rows;
    }
}

/// <summary>Every arrangement for many widget mixes and screens.</summary>
internal sealed class DesktopGridSelfTest : SelfTest
{
    public override Task Run()
    {
        Box[] screens = [new(0, 0, 1920, 1032), new(0, 0, 1536, 816), new(-2560, 200, 2560, 1392), new(0, 0, 1280, 672), new(0, 0, 500, 400)];
        var random = new Random(7);
        foreach (var scale in new[] { 1, 1.25, 1.5, 1.75 })
        {
            var placed = new List<Box>();
            for (var i = 0; i < 40; i++)
            {
                var b = DesktopGrid.Staggered(new(0, 0, 1920 / scale, 1032 / scale), i % 2 == 0 ? 164 : 358, 164, placed);
                // Where it ends up once Windows has rounded its window, which starts 22 further out.
                double Real(double v) => Math.Round((v - 22) * scale) / scale + 22;
                b = b with { X = Real(b.X), Y = Real(b.Y) };
                Check(!placed.Any(o => Math.Abs(o.X - b.X) < 3 && Math.Abs(o.Y - b.Y) < 3), $"a full screen at {scale} hides one widget behind another");
                placed.Add(b);
            }
        }
        foreach (var screen in screens)
        {
            var grid = new DesktopGrid(screen);
            Box l = grid.Frame(new(0, 0), new(2, 2)), r = grid.Frame(new(grid.Columns * 2 - 2, grid.Rows * 2 - 2), new(2, 2));
            Check(Math.Abs(l.X - screen.X - (screen.Right - r.Right)) <= 2, $"side margins differ on {screen}");
            Check(l.X >= screen.X && l.Y >= screen.Y && r.Right <= screen.Right && r.Bottom <= screen.Bottom, $"grid leaves the screen {screen}");
            // Widgets of every size together: nothing overlaps or leaves the grid, and cleaning up twice changes nothing more.
            Span[] sizes = [new(2, 2), new(3, 3), new(4, 4), new(6, 6), new(3, 2), new(4, 2), new(6, 3), new(8, 4), new(5, 3)];
            for (var round = 0; round < 60; round++)
            {
                var items = Enumerable.Range(0, random.Next(1, 12)).Select(i => { var z = sizes[random.Next(sizes.Length)]; return new DesktopGrid.Item($"{i}", z, new Box(screen.X + random.Next((int)screen.Width), screen.Y + random.Next((int)screen.Height), z.X, z.Y)); }).ToList();
                foreach (var how in Enum.GetValues<Arrangement>())
                {
                    var placed = grid.Place(items, how);
                    var frames = items.Where(i => placed.ContainsKey(i.Id)).Select(i => grid.Frame(placed[i.Id], i.Span)).ToList();
                    for (var a = 0; a < frames.Count; a++)
                    {
                        Check(frames[a].X >= screen.X && frames[a].Y >= screen.Y && frames[a].Right <= screen.Right && frames[a].Bottom <= screen.Bottom, $"{how} put a resized widget off {screen}");
                        for (var b = a + 1; b < frames.Count; b++) Check(!frames[a].Meets(frames[b]), $"{how} overlaps resized widgets");
                    }
                    if (items.Count == 1 && grid.Holds(items[0].Span)) Equal(placed.Count, 1, $"{how} found no room for one widget");
                }
            }
            for (var smalls = 0; smalls <= 12; smalls++)
                for (var wides = 0; wides <= 9; wides++)
                {
                    if (smalls + wides == 0) continue;
                    var items = Enumerable.Range(0, smalls + wides).Select(i => new DesktopGrid.Item($"{i}", i < smalls ? new(2, 2) : new(4, 2),
                        new Box(screen.X + random.Next((int)screen.Width), screen.Y + random.Next((int)screen.Height), i < smalls ? 164 : 358, 164))).ToList();
                    foreach (var how in Enum.GetValues<Arrangement>())
                    {
                        var placed = grid.Place(items, how);
                        var used = new HashSet<DesktopGrid.Cell>();
                        foreach (var item in items.Where(i => placed.ContainsKey(i.Id)))
                            foreach (var c in DesktopGrid.Covered(placed[item.Id], item.Span))
                                Check(used.Add(c) && c.Column < grid.Columns * 2 && c.Row < grid.Rows * 2 && c is { Column: >= 0, Row: >= 0 }, $"{how} overlaps or leaves the grid: {smalls} small, {wides} wide");
                        // Half-full screens always have room for everything.
                        if (grid.Columns >= 2 && (smalls + 2 * wides) * 2 <= grid.Columns / 2 * 2 * grid.Rows) Equal(placed.Count, items.Count, $"{how} left some out");
                        if (how != Arrangement.Nearest) continue;
                        // Cleaning up a clean desktop moves nothing.
                        var settled = items.Where(i => placed.ContainsKey(i.Id)).Select(i => i with { Frame = grid.Frame(placed[i.Id], i.Span) }).ToList();
                        var again = grid.Place(settled, how);
                        Check(settled.All(i => again[i.Id] == placed[i.Id]), "nearest isn't stable");
                    }
                }
        }
        return Task.CompletedTask;
    }
}
