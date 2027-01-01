using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows.Media.Imaging;
using GlassWidgets.Features.Photos;
using GlassWidgets.Windows.Looks;

namespace GlassWidgets.Windows;

internal sealed class LooksSelfTest : SelfTest
{
    private static string Folder(string name) { var d = Path.Combine(AppPaths.Data, "looks-test", name); Directory.CreateDirectory(d); return d; }

    private static string Picture(string file, int w, int h, Color c, ImageFormat? f = null)
    {
        using var b = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(b)) g.Clear(c);
        b.Save(file, f ?? ImageFormat.Png);
        return file;
    }

    private static void Look(string root, string id, string json, bool picture = true)
    {
        var d = Directory.CreateDirectory(Path.Combine(root, id)).FullName;
        File.WriteAllText(Path.Combine(d, "theme.json"), json);
        if (picture) Picture(Path.Combine(d, "wallpaper.jpg"), 64, 40, Color.Teal, ImageFormat.Jpeg);
    }

    private static bool Throws(Action a) { try { a(); return false; } catch (Exception) { return true; } }

    public override async System.Threading.Tasks.Task Run()
    {
        Files();
        Folders();
        Shape();
        CommandWords();
        Names();
        Geometry();
        Drawing();
        Backups();
        Adding();
        Turns();
        Owners();
        Whole();
        Rain();
        await FromUnsplash();
    }

    private void Files()
    {
        var made = LookFile.Read(LookFile.Write(new Dictionary<string, object> { ["name"] = "Café \"night\"", ["rain"] = true, ["order"] = 7, ["monitors"] = new Dictionary<string, object> { [@"\\?\DISPLAY#X&1{e6}"] = "a.png" } }));
        Equal((string)made["name"], "Café \"night\"", "text survives");
        Equal(made["rain"].ToString()!, "True", "switches read like before");
        Equal(made["order"].ToString()!, "7", "numbers too");
        Equal((string)((Dictionary<string, object>)made["monitors"])[@"\\?\DISPLAY#X&1{e6}"], "a.png", "and what's nested");
        Equal(Core.Used("clean").ToList(), ["CleanDock"], "only the dock comes from Rainmeter");
        Equal(Core.Used("blockdeck").ToList(), ["Hotbar"], "the hotbar in the block looks");
        Equal(Core.Used("none").Length, 0, "or nothing");
        // No Rainmeter, Rainmeter alone, and both.
        var rm = Folder("rainmeter");
        var exe = Path.Combine(rm, "Rainmeter.exe");
        Check(!Core.HasSkins(exe, rm), "no Rainmeter");
        File.WriteAllText(exe, "");
        Check(!Core.HasSkins(exe, rm), "Rainmeter without the dock");
        Directory.CreateDirectory(Path.Combine(rm, "BlockDeck", "@Resources"));
        File.WriteAllText(Path.Combine(rm, "BlockDeck", "@Resources", "Theme.inc"), "");
        Check(Core.HasSkins(exe, rm), "with the dock");
        File.Delete(exe);
        Check(!Core.HasSkins(exe, rm), "skins left behind without Rainmeter");
    }

    private void Folders()
    {
        var root = Folder("themes");
        Equal(Core.Themes(Path.Combine(root, "nowhere")).Count, 0, "no folder, no looks");
        Look(root, "good", """{"name":"Good","image":"wallpaper.jpg","category":"Sci-fi","rain":true,"order":3}""");
        Look(root, "bare", """{"image":"wallpaper.jpg","order":"soon"}""");
        Look(root, "no-picture", """{"name":"No picture","image":"wallpaper.jpg"}""", false);
        Look(root, "no-image", """{"name":"No image"}""");
        Look(root, "odd-image", """{"name":"Odd","image":5}""");
        Look(root, "null-image", """{"name":"Null","image":null}""");
        Look(root, "broken", """{"name":"Broken","image":""");
        Look(root, "list", "[1,2]");
        Look(root, "empty", "");
        Directory.CreateDirectory(Path.Combine(root, "nothing"));
        Equal(Core.Themes(root).Select(t => t.id).ToList(), ["good", "bare"], "damaged looks and those without a picture are skipped");
        Equal(Core.Themes(root)[1].name, "bare", "a look without a name has its folder's");

        Check(Core.Problem(26, 26, true, false) == null, "all is well");
        Check(Core.Problem(26, 26, true, true) == null, "a temporary folder with looks is fine");
        Check(Core.Problem(0, 0, true, true).Contains("zip"), "inside the zip");
        Check(Core.Problem(0, 0, true, false).Contains("No looks"), "no looks");
        Check(Core.Problem(0, 26, true, false).Contains("pictures are missing"), "the source without pictures");
        Check(Core.Problem(26, 26, false, false).Contains("isn't allowed"), "read-only");
        Check(Core.CanWrite(root) && !Core.CanWrite(Path.Combine(root, "nowhere")), "can write");
        Equal(Directory.GetFiles(root).Length, 0, "and leaves nothing behind");
    }

    private void Shape()
    {
        var root = Folder("status");
        Look(root, "black hole é", """{"name":"Café 🌌 \"x\"","image":"wallpaper.jpg","category":"Sci-fi","rain":true,"order":1}""");
        Look(root, "pic", """{"name":"Pic","image":"wallpaper.jpg","category":"Photos","still":true,"order":2}""");
        Look(root, "my-old-setup", """{"name":"My old setup","image":"wallpaper.jpg","mode":"restore","rain":true,"order":99}""");
        File.WriteAllText(Path.Combine(root, "black hole é", "look.hlsl"), "");
        var looks = Core.Themes(root);
        var text = Status.Make("1.2.3", @"C:\Café\BlockDeck.exe", "black hole é", looks, Core.AnyThumb);
        Check(text.All(c => c is >= ' ' and < (char)127), "plain ASCII, one line");
        using var d = JsonDocument.Parse(text);
        var r = d.RootElement;
        Equal(r.EnumerateObject().Select(p => p.Name).ToList(), ["api", "version", "exe", "current", "rain", "looks"], "fields");
        Equal(r.GetProperty("api").GetInt32(), 1, "api");
        Equal(r.GetProperty("version").GetString(), "1.2.3", "version");
        Equal(r.GetProperty("exe").GetString(), @"C:\Café\BlockDeck.exe", "exe");
        Equal(r.GetProperty("current").GetString(), "black hole é", "current");
        Equal(r.GetProperty("rain").GetBoolean(), true, "rain");
        var l = r.GetProperty("looks").EnumerateArray().ToList();
        Equal(l.Count, 3, "every look");
        Equal(l[0].EnumerateObject().Select(p => p.Name).ToList(), ["id", "name", "category", "still", "moving", "rain", "canRain", "thumb"], "fields of a look");
        Equal(l[0].GetProperty("name").GetString(), "Café 🌌 \"x\"", "odd names survive");
        Check(l[0].GetProperty("moving").GetBoolean() && !l[0].GetProperty("still").GetBoolean(), "moving");
        Check(File.Exists(l[0].GetProperty("thumb").GetString()), "the small picture is made when it's missing");
        Check(!l.First(x => x.GetProperty("id").GetString() == "my-old-setup").GetProperty("rain").GetBoolean(), "the old setup never has rain");
        Check(!l.First(x => x.GetProperty("id").GetString() == "my-old-setup").GetProperty("canRain").GetBoolean() && l[0].GetProperty("canRain").GetBoolean(), "and can't");
        foreach (var gone in new[] { "", "deleted-look" })
        {
            using var n = JsonDocument.Parse(Status.Make("1.0.0", "x", gone, looks, _ => ""));
            Equal(n.RootElement.GetProperty("current").GetString(), "", "no look is on");
            Check(!n.RootElement.GetProperty("rain").GetBoolean(), "so no rain");
        }
        using var none = JsonDocument.Parse(Status.Make("1.0.0", "x", "a", [], _ => ""));
        Equal(none.RootElement.GetProperty("looks").GetArrayLength(), 0, "no looks");
        Check(Status.FilePath.StartsWith(AppPaths.Data), "a self-test never writes the real file");
    }

    private void CommandWords()
    {
        Check(Commands.Handles(["--resume"]) && Commands.Handles(["--nonsense"]) && !Commands.Handles(["--quiet"]) && !Commands.Handles([]) && !Commands.Handles(["file.png"]), "commands");
        foreach (var c in new[] { "--status", "--next", "--prev", "--random", "--toggle", "--hide", "--show", "--open", "--resume" })
        {
            Equal(Commands.Parse([c]), (c, ""), c);
            Check(Commands.Parse([c, "x"]) == null, c + " takes nothing");
        }
        Equal(Commands.Parse(["--APPLY", "Lush"]), ("--apply", "Lush"), "capitals");
        Equal(Commands.Parse(["--rain", "ON"]), ("--rain", "on"), "rain on");
        Equal(Commands.Parse(["--rain", "toggle"]), ("--rain", "toggle"), "rain toggle");
        foreach (var bad in new string[][] { [], ["--rain"], ["--rain", "maybe"], ["--rain", "on", "off"], ["--apply"], ["--apply", ""], ["--apply", " "], ["--apply", "a", "b"], ["--nonsense"], ["next"] })
            Check(Commands.Parse(bad) == null, "not a command: " + string.Join(" ", bad));
        Equal(Commands.Run(["--nonsense"]), 2, "exit code for an unknown command");
        Equal(Commands.Run(["--rain", "maybe"]), 2, "and an unknown value");
        Equal(Commands.Run(["--apply", "no such look, surely"]), 2, "and an unknown look");
        Equal(Program.Name("X").EndsWith(".test"), AppPaths.TestFolder != null, "names of test copies");
    }

    private void Names()
    {
        bool Free(string s) => false;
        foreach (var (name, id) in new[] { ("Lush Cave", "lush-cave"), ("  ..\\..\\evil/../x  ", "evil-x"), ("CON", "look-con"), ("nul", "look-nul"), ("com1", "look-com1"), ("LPT9", "look-lpt9"), ("com10", "com10"), ("console", "console"),
            ("con.png", "con-png"), ("", "look"), ("???", "look"), ("🌌", "look"), ("a:b*c|d\"e<f>", "a-b-c-d-e-f"), ("Été à Tōkyō", "été-à-tōkyō"), ("My old setup", "my-old-setup-2"), ("trailing. ", "trailing") })
            Equal(Core.Id(name, Free), id, $"folder for “{name}”");
        Equal(Core.Id("a", s => s is "a" or "a-2"), "a-3", "taken names count up");
        Equal(Core.Id("nul", s => s == "look-nul"), "look-nul-2", "also for reserved ones");
        var longest = Core.Id(new string('x', 500), Free);
        Check(longest.Length <= 48, "long names are cut");
        Equal(Core.Plain("a\r\nb\t"), "a  b", "one line");
        Equal(Core.Plain("  "), "New look", "never empty");
        Check(Core.Plain(new string('a', 79) + "🌌🌌").Length == 79, "not cut through a character");
    }

    private void Geometry()
    {
        var layouts = new Dictionary<string, Rectangle[]>
        {
            ["one"] = [new(0, 0, 1920, 1080)],
            ["laptop"] = [new(0, 0, 2880, 1800)],
            ["two"] = [new(0, 0, 2560, 1440), new(2560, 180, 1920, 1080)],
            ["left and upright"] = [new(0, 0, 3840, 2160), new(-1440, -400, 1440, 2560)],
            ["three"] = [new(0, 0, 1920, 1080), new(1920, 0, 1920, 1080), new(-1920, 0, 1920, 1080)],
            ["four"] = [new(0, 0, 1920, 1080), new(1920, 0, 1920, 1080), new(0, 1080, 1920, 1080), new(1920, 1080, 1920, 1080)],
            ["five"] = [new(0, 0, 3440, 1440), new(3440, 0, 1080, 1920), new(-1080, 0, 1080, 1920), new(0, -1080, 1920, 1080), new(1920, -1080, 1366, 768)],
            ["six"] = [.. Enumerable.Range(0, 6).Select(i => new Rectangle(i % 3 * 3840 - 3840, i / 3 * 2160 - 2160, 3840, 2160))],
        };
        foreach (var (name, rects) in layouts)
        {
            var mons = rects.Select((r, i) => new Mon { id = i.ToString(), r = r }).ToList();
            var all = Layout.Union(mons);
            Check(rects.All(all.Contains), name + ": the whole desktop");
            foreach (var pic in new[] { new Size(6000, 3840), new Size(1000, 4000), new Size(4000, 300), new Size(640, 480) })
                foreach (var mode in new[] { "span", "each" })
                {
                    PointF? start = null;
                    foreach (var m in mons)
                    {
                        var area = Layout.Area(mode, m, all);
                        var to = Layout.Cover(pic, area, m.r, out var k);
                        Check(to.Left <= 0.01 && to.Top <= 0.01 && to.Right >= m.r.Width - 0.01 && to.Bottom >= m.r.Height - 0.01, $"{name} {mode}: {pic} leaves a gap on {m.r}");
                        Check(Math.Abs(to.Width / to.Height - (double)pic.Width / pic.Height) < 0.001 * pic.Width / pic.Height, $"{name} {mode}: stretched");
                        Check(Math.Abs(to.Width - area.Width) < 0.01 || Math.Abs(to.Height - area.Height) < 0.01, $"{name} {mode}: bigger than it has to be");
                        // One picture: every screen must agree on where it starts.
                        var at = new PointF(to.X + m.r.X, to.Y + m.r.Y);
                        if (mode == "span" && start is { } s) Check(Math.Abs(s.X - at.X) < 0.01 && Math.Abs(s.Y - at.Y) < 0.01, $"{name}: broken between screens");
                        start = at;
                    }
                }
        }
        Check(Throws(() => Layout.Union([])), "no screens");
        Check(Dpi.Screens() is { Count: > 0 } real && real.Count(s => s.Primary) == 1 && real.All(s => s.Bounds.Contains(s.Work)), "the real screens");
    }

    private void Drawing()
    {
        // Left half red, right half blue, over two screens of different heights, bigger and smaller than the picture.
        foreach (var size in new[] { new Size(500, 200), new Size(4001, 1601) })
        {
            using var pic = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(pic)) { g.Clear(Color.Red); g.FillRectangle(Brushes.Blue, size.Width / 2, 0, size.Width, size.Height); }
            var all = new Rectangle(-400, -100, 1000, 400);
            using var left = Core.Draw(pic, new Rectangle(-400, 0, 500, 300), all);
            using var right = Core.Draw(pic, new Rectangle(100, -100, 500, 400), all);
            bool Near(Bitmap b, int x, int y, Color c) { var p = b.GetPixel(x, y); return Math.Abs(p.R - c.R) + Math.Abs(p.G - c.G) + Math.Abs(p.B - c.B) < 30; }
            Check(Near(left, 0, 0, Color.Red) && Near(left, 0, 299, Color.Red) && Near(left, 480, 150, Color.Red), $"{size}: left screen, to its edges");
            Check(Near(right, 499, 0, Color.Blue) && Near(right, 499, 399, Color.Blue) && Near(right, 20, 200, Color.Blue), $"{size}: right screen, to its edges");
        }
        using var thin = new Bitmap(3000, 2);
        using var drawn = Core.Draw(thin, new Rectangle(0, 0, 800, 600), new Rectangle(0, 0, 800, 600));
        Equal(drawn.Width, 800, "a very thin picture");
    }

    private sealed class FakeWall : Wall
    {
        public List<Mon> Screens = [new Mon { id = "A", r = new(0, 0, 100, 60) }, new Mon { id = "B", r = new(100, 0, 60, 100) }];
        public Dictionary<string, string?> Now = [];
        public bool Solid, Fails;
        public string Cached = "nowhere";
        public int Pos = 3;
        public override List<Mon> Monitors() => Screens;
        public override string Get(string id) => Fails ? throw new InvalidOperationException() : Now.GetValueOrDefault(id)!;
        public override void Set(string id, string file) => Now[id] = file;
        public override int Position { get => Fails ? throw new InvalidOperationException() : Pos; set => Pos = value; }
        public override uint Color => Fails ? throw new InvalidOperationException() : 0x804020u;
        public override bool Plain => Solid;
        public override string Copy => Cached;
    }

    private void Backups()
    {
        var root = Folder("backup");
        var ours = Path.Combine(root, "cache");
        Directory.CreateDirectory(ours);
        var a = Picture(Path.Combine(root, "holiday.PNG"), 40, 30, Color.Orange);
        var b = Picture(Path.Combine(root, "spotlight"), 50, 30, Color.Green, ImageFormat.Jpeg);      // Spotlight's have no ending
        var copy = Picture(Path.Combine(root, "TranscodedWallpaper"), 60, 30, Color.Purple, ImageFormat.Jpeg);
        File.SetAttributes(a, FileAttributes.ReadOnly);
        var n = 0;
        Theme? Save(FakeWall w)
        {
            var dir = Path.Combine(root, "themes" + n++, "my-old-setup");
            var did = Core.Backup(w, dir, ours);
            var t = Core.Themes(Path.GetDirectoryName(dir)!).SingleOrDefault();
            Check(did == (t != null) && Directory.Exists(dir) == did, $"backup {n}: saved or not at all");
            Check(!did || !Core.Backup(w, dir, ours), $"backup {n}: only once");
            return t;
        }
        void Same(Theme? t, string id, string want, string what)
        {
            var f = Core.Restored(t!, [new Mon { id = id }]).Single().Value;
            Check(File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(want)), what);
        }
        Color Shown(Theme? t, string id) { using var p = new Bitmap(Core.Restored(t!, [new Mon { id = id }]).Single().Value); return p.GetPixel(3, 3); }

        var own = Save(new FakeWall { Now = { ["A"] = a, ["B"] = b } });
        Same(own, "A", a, "each screen's own picture");
        Same(own, "B", b, "also without an ending");
        Same(own, "a screen from later", a, "a new screen gets the first");
        Equal(own!.mode + own.widgets + own.raw["position"], "restorenone3", "how it was placed");
        var again = new FakeWall();
        foreach (var x in Core.Restored(own, again.Screens)) again.Set(x.Key, x.Value);
        Check(again.Now.Values.All(File.Exists), "and it can all be put back");
        File.Delete(Path.Combine(own.dir, (string)((Dictionary<string, object>)own.raw["monitors"])["B"]));
        Same(own, "B", a, "one that got lost is replaced by the first");

        Same(Save(new FakeWall { Now = { ["A"] = @"Z:\gone.jpg", ["B"] = "" }, Cached = copy }), "A", copy, "a missing file: Windows' own copy");
        var colour = Color.FromArgb(0x20, 0x40, 0x80);
        Equal(Shown(Save(new FakeWall { Solid = true, Cached = copy }), "A").ToArgb(), colour.ToArgb(), "a plain colour, not the picture from before it");
        Equal(Shown(Save(new FakeWall { Now = { ["A"] = @"Z:\gone.jpg" } }), "B").ToArgb(), colour.ToArgb(), "nothing to copy at all");
        Equal(Shown(Save(new FakeWall { Fails = true }), "A").ToArgb(), Color.Black.ToArgb(), "Windows doesn't answer");
        Same(Save(new FakeWall { Screens = [], Cached = copy }), "A", copy, "no screen on");
        var mine = Picture(Path.Combine(ours, "x.png"), 5, 5, Color.Red);
        Check(Save(new FakeWall { Now = { ["A"] = mine, ["B"] = mine } }) == null, "BlockDeck's own picture isn't the person's");
        Same(Save(new FakeWall { Now = { ["A"] = mine, ["B"] = b } }), "A", b, "only the screen that's theirs");
        File.SetAttributes(a, FileAttributes.Normal);

        // A BlockDeck in another folder put up what's showing: its saved setup is the person's, not its looks.
        string shared = Path.Combine(root, "shared"), before = Path.Combine(root, "old", "themes", "my-old-setup"), drawn = Path.Combine(root, "old", "cache", "orbit_0_-685_1920x1080_12345678.png"), drawn2 = Path.Combine(root, "old", "cache", "orbit_1920_0_1080x1920_12345678.png");
        var moved = new FakeWall { Now = { ["A"] = drawn, ["B"] = drawn2 } };
        Equal(Core.Earlier(moved, shared), null, "nothing saved anywhere");
        foreach (var d in new[] { shared, before }) { Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "theme.json"), "{}"); Equal(Core.Earlier(moved, shared), d, "the saved setup of the other folder, or else the second copy"); }
        Equal(Core.Earlier(new FakeWall { Now = { ["A"] = a, ["B"] = drawn2 } }, shared), null, "a picture of their own counts more");
        Equal(Core.Earlier(new FakeWall { Now = { ["A"] = Path.Combine(root, "cache", "holiday.png"), ["B"] = drawn2 } }, shared), null, "not everything in a folder called cache is ours");
        Equal(Core.Earlier(new FakeWall { Fails = true }, shared), null, "no answer");
    }

    private void Adding()
    {
        var root = Folder("adding");
        var n = 0;
        string Into() => Directory.CreateDirectory(Path.Combine(root, "to" + n++)).FullName;
        string Camera(string file, ushort turn)
        {
            // Wide, with a red left half, as the sensor sees it.
            using var b = new Bitmap(80, 40, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(b)) { g.Clear(Color.Blue); g.FillRectangle(Brushes.Red, 0, 0, 40, 40); }
            using var mem = new MemoryStream();
            b.Save(mem, ImageFormat.Png);
            mem.Position = 0;
            var meta = new BitmapMetadata("jpg");
            meta.SetQuery("/app1/ifd/{ushort=274}", turn);
            var e = new JpegBitmapEncoder { QualityLevel = 98 };
            e.Frames.Add(BitmapFrame.Create(BitmapFrame.Create(mem, BitmapCreateOptions.None, BitmapCacheOption.OnLoad), null, meta, null));
            using var o = File.Create(file);
            e.Save(o);
            return file;
        }
        // Where the red half is once it's upright, from the Exif standard.
        foreach (var (turn, x, y) in new (ushort, int, int)[] { (1, 5, 20), (2, 75, 20), (3, 75, 20), (4, 5, 20), (5, 20, 5), (6, 20, 5), (7, 20, 75), (8, 20, 75) })
        {
            var f = Camera(Path.Combine(root, $"phone{turn}.jpg"), turn);
            var p = Pictures.Probe(f);
            Equal((p.Width, p.Height, p.Turn), turn >= 5 ? (40, 80, turn) : (80, 40, turn), $"held {turn}: size");
            var to = Into();
            using var b = new Bitmap(Path.Combine(to, Pictures.Bring(f, to)));
            Equal((b.Width, b.Height), turn >= 5 ? (40, 80) : (80, 40), $"held {turn}: upright");
            var c = b.GetPixel(x, y);
            Check(c.R > 180 && c.B < 80, $"held {turn}: the right way round, got {c}");
        }
        foreach (var (name, bytes) in new[] { ("text.jpg", "not a picture"u8.ToArray()), ("empty.png", []), ("start.jpg", File.ReadAllBytes(Path.Combine(root, "phone1.jpg"))[..60]) })
        {
            var f = Path.Combine(root, name);
            File.WriteAllBytes(f, bytes);
            Check(Throws(() => Pictures.Bring(f, Into())), name + " is refused");
        }
        var half = Path.Combine(root, "half.jpg");
        var whole = File.ReadAllBytes(Path.Combine(root, "phone6.jpg"));
        File.WriteAllBytes(half, whole[..(whole.Length * 3 / 4)]);
        var half2 = Into();
        Check(Throws(() => Pictures.Bring(half, half2)) || Directory.GetFiles(half2).Length == 1, "a cut-off download is refused or shown as far as it goes");

        var mixed = Path.Combine(root, "really-a-tiff.jpg");
        Picture(mixed, 30, 20, Color.Orange, ImageFormat.Tiff);
        var at = Into();
        Equal(new Bitmap(Path.Combine(at, Pictures.Bring(mixed, at))).Width, 30, "the wrong ending");
        var locked = Picture(Path.Combine(root, "read only.png"), 30, 20, Color.Orange);
        File.SetAttributes(locked, FileAttributes.ReadOnly);
        at = Into();
        Equal(Pictures.Bring(locked, at), "wallpaper.png", "copied as it is");
        Check((File.GetAttributes(Path.Combine(at, "wallpaper.png")) & FileAttributes.ReadOnly) == 0, "and can be deleted again");
        File.SetAttributes(locked, FileAttributes.Normal);

        Equal(Pictures.Shrink(6000, 3840), 1.0, "big is fine");
        foreach (var (w, h) in new[] { (30000, 20000), (60000, 400), (400, 60000), (20000, 20000) }) { var k = Pictures.Shrink(w, h); Check(w * k <= 16000.5 && h * k <= 16000.5 && w * k * h * k <= 50.1e6, $"{w}x{h} is made smaller"); }
        var huge = Path.Combine(root, "huge.png");
        using (var b = new Bitmap(17000, 400, PixelFormat.Format1bppIndexed)) b.Save(huge, ImageFormat.Png);
        at = Into();
        using (var b = new Bitmap(Path.Combine(at, Pictures.Bring(huge, at)))) Check(b.Width == 16000 && Math.Abs(b.Height - 376) < 2, $"huge: {b.Size}");
    }

    private void Turns()
    {
        Theme T(string id, bool still = false, string mode = "span") => new() { id = id, still = still, mode = mode };
        var all = Core.Round([T("a"), T("b"), T("c"), T("pic", true), T("my-old-setup", mode: "restore")]);
        Equal(all.Select(t => t.id).ToList(), ["a", "b", "c"], "pictures and the old setup aren't in the round");
        Equal(string.Concat(new[] { ("a", 1), ("c", 1), ("a", -1), ("", 1), ("", -1), ("pic", 1) }.Select(x => Core.Beside(all, x.Item1, x.Item2).id)), "baca" + "ca", "next and previous");
        Check(Throws(() => Core.Beside([], "a", 1)) && Throws(() => Core.Any([T("a")], "a", new Random(1))), "nothing to switch to");
        var r = new Random(4);
        Equal(Enumerable.Range(0, 60).Select(_ => Core.Any(all, "b", r).id).Distinct().Order().ToList(), ["a", "c"], "random is always another one");
    }

    /// <summary>Adding, switching and rain from start to end, in the tests' own folder. Nothing on the desktop changes.</summary>
    private void Whole()
    {
        if (!Core.Root.StartsWith(AppPaths.Data, StringComparison.OrdinalIgnoreCase)) { Check(false, "only ever in the tests' own folder"); return; }
        var was = Core.Current();
        var made = new List<Theme>();
        try
        {
            var file = Picture(Path.Combine(Folder("whole"), "a.png"), 300, 200, Color.Orange);
            for (var i = 0; i < 2; i++) made.Add(Core.Add(file, "CON", i == 0 ? "span" : "each", i == 1));
            Equal(made.Select(t => t.id).ToList(), ["look-con", "look-con-2"], "two looks with a reserved name");
            Equal(made[0].name, "CON", "shown as it was typed");
            var before = Core.Themes().Count;
            Check(Throws(() => Core.Add(Path.Combine(Path.GetDirectoryName(file)!, "gone.png"), "Gone", "span", false)), "a file that's gone");
            Equal(Core.Themes().Count, before, "leaves no folder");
            Check(!Directory.Exists(Path.Combine(Core.Root, "themes", "gone")), "none at all");
            foreach (var t in made)
            {
                Core.Apply(t);
                Equal(Core.Current(), t.id, "on");
                using var d = JsonDocument.Parse(File.ReadAllText(Status.FilePath));
                Equal((d.RootElement.GetProperty("current").GetString(), d.RootElement.GetProperty("rain").GetBoolean()), (t.id, t.rain), "status.json follows");
            }
            Core.SetRain(null);
            Check(!Core.Themes().First(t => t.id == made[1].id).rain, "rain the other way round");
            // A look whose picture is damaged doesn't become the current one.
            File.WriteAllText(made[0].Image, "damaged");
            Check(Throws(() => Core.Apply(made[0])), "a damaged picture");
            Equal(Core.Current(), made[1].id, "the look from before stays");
        }
        finally
        {
            foreach (var t in made) Directory.Delete(t.dir, true);
            if (Core.Themes().FirstOrDefault(t => t.id == was) is { } back) Core.Apply(back);
        }
    }

    private static string[] Notes() => File.Exists(AppPaths.File("dry.log")) ? File.ReadAllLines(AppPaths.File("dry.log")) : [];

    /// <summary>Rain on any look, whichever is on.</summary>
    private void Rain()
    {
        if (!Core.Root.StartsWith(AppPaths.Data, StringComparison.OrdinalIgnoreCase)) { Check(false, "only ever in the tests' own folder"); return; }
        var made = new List<Theme>();
        var old = Path.Combine(Core.Root, "themes", "my-old-setup");
        bool On(Theme t) => Core.Themes().First(x => x.id == t.id).rain;
        List<string> During(Action a) { var n = Notes().Length; a(); return [.. Notes().Skip(n)]; }
        try
        {
            var file = Picture(Path.Combine(Folder("rain"), "a.png"), 300, 200, Color.Teal);
            foreach (var n in new[] { "Wet one", "Wet two", "Wet three" }) made.Add(Core.Add(file, n, "span", false));
            if (!Directory.Exists(old)) Look(Path.Combine(Core.Root, "themes"), "my-old-setup", """{"name":"My old setup","image":"wallpaper.jpg","mode":"restore","order":99}""");
            Core.Apply(made[0]);
            Equal(During(() => Core.SetRain(made[1].id, true)), [], "another look: nothing on the desktop changes");
            Check(On(made[1]) && !On(made[0]) && Core.Current() == made[0].id, "only that one, and it isn't switched to");
            using (var d = JsonDocument.Parse(File.ReadAllText(Status.FilePath)))
            {
                Check(!d.RootElement.GetProperty("rain").GetBoolean(), "status.json: not on the current look");
                Check(d.RootElement.GetProperty("looks").EnumerateArray().First(x => x.GetProperty("id").GetString() == made[1].id).GetProperty("rain").GetBoolean(), "but on the other");
            }
            Equal(During(() => Core.SetRain(made[0].id, true)), ["live stop", $"live start {made[0].id} rain"], "the look that's on: right away");
            Equal(During(() => Core.SetRain(made[0].id, false)), ["live stop"], "and it stops");
            Equal(During(() => Core.SetRain(null)), ["live stop", $"live start {made[0].id} rain"], "the same as the switch on top");
            Check(Throws(() => Core.SetRain("my-old-setup", true)), "never on the old setup");
            Check(Throws(() => Core.SetRain("no such look", true)) && Throws(() => Core.SetRain("..", true)), "nor on one that isn't there");

            Equal(During(() => Core.SetRainOnAll(true)).Count, 0, "on all: it rains here already, so it goes on");
            Check(Core.Themes().All(t => t.rain == (t.mode != "restore")), "every look but the old setup");
            Equal(During(() => Core.SetRainOnAll(false)), ["live stop"], "off on all stops it once");
            Check(Core.Themes().All(t => !t.rain), "on none");
            Equal(During(() => Core.SetRainOnAll(false)), [], "again changes nothing");
            // One file that can't be changed.
            var stuck = Path.Combine(made[1].dir, "theme.json");
            using (File.Open(stuck, FileMode.Open, FileAccess.Read, FileShare.Read)) Check(Throws(() => Core.SetRainOnAll(true)), "a file that's in use is told about");
            Check(On(made[0]) && On(made[2]) && !On(made[1]), "and the others are done");
            Equal(LookFile.Read(File.ReadAllText(stuck))["name"].ToString()!, "Wet two", "the file is still whole");
            Equal((Commands.Run(["--rain", "off"]), On(made[0])), (0, false), "--rain off");
            Equal((Commands.Run(["--rain", "toggle"]), On(made[0])), (0, true), "--rain toggle");
            Equal((Commands.Run(["--rain", "on"]), On(made[0])), (0, true), "--rain on");
        }
        finally { foreach (var t in made) Directory.Delete(t.dir, true); if (Directory.Exists(old)) Directory.Delete(old, true); }

        // The drop on a card.
        Exception? wrong = null;
        var said = new List<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var drop = new LooksPage.RainDrop("Café", false, said.Add);
                var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(drop);
                var toggle = (System.Windows.Automation.Provider.IToggleProvider)peer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Toggle);
                Equal(peer.GetName(), "Rain on Café", "what a screen reader says");
                toggle.Toggle();
                toggle.Toggle();
                drop.IsChecked = true;
                Equal(toggle.ToggleState, System.Windows.Automation.ToggleState.On, "lit");
                Check(drop.Focusable && drop.IsTabStop, "the keyboard gets there");
            }
            catch (Exception e) { wrong = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Check(wrong == null, $"the drop: {wrong}");
        Equal(said, [true, false], "only what the person does is passed on");
    }

    /// <summary>A photo from a made-up Unsplash, from the click to the look.</summary>
    private async System.Threading.Tasks.Task FromUnsplash()
    {
        if (!Core.Root.StartsWith(AppPaths.Data, StringComparison.OrdinalIgnoreCase)) { Check(false, "only ever in the tests' own folder"); return; }
        var themes = Path.Combine(Core.Root, "themes");
        string[] Folders() => [.. Directory.GetDirectories(themes).Select(d => Path.GetFileName(d)!).Order()];
        string[] Temps() => Directory.GetFiles(Path.GetTempPath(), "BlockDeck-*.jpg");
        var (before, temps) = (Folders(), Temps());
        try
        {
            var asked = new List<string>();
            var api = UnsplashSample.Make(asked: asked, picture: () => UnsplashSample.Sky(900, 600));
            var photos = (await api.Search("x", 1)).Photos;
            asked.Clear();
            Equal(await Photos.Use(api, photos[0], "fog", true), null, "taken");
            Check(asked.Count == 2 && asked[0].Contains("/photos/p0/download") && asked[1].Contains("fm=jpg"), "Unsplash is told, then asked for the picture");
            var t = Core.Themes().Single(t => t.Unsplash);
            Equal((Core.Current(), t.name, t.category, t.rain, t.mode), (t.id, "Low fog between dark pine trees", "Photos", true, "span"), "on, with its choices");
            Equal((t.Photo("artist"), t.Photo("page"), t.Photo("artistPage"), t.Photo("license")), ("Ada Example", "https://unsplash.com/photos/p0", "https://unsplash.com/@sample", "Unsplash License"), "the credit is kept");
            Equal(((string)t.raw["effect"], (string)t.raw["credit"]), ("fog", "Photo by Ada Example on Unsplash, https://unsplash.com/photos/p0"), "and the effect");
            asked.Clear();
            Equal(await Photos.Use(api, photos[0], "lasers", false), null, "the same one again");
            t = Core.Themes().Single(t => t.Unsplash);
            Equal((asked.Count, (string)t.raw["effect"], t.rain), (0, "auto", false), "isn't downloaded twice, and the new choices count");

            // What can go wrong leaves no folder, no file and the old look on.
            var (had, now) = (Folders(), Core.Current());
            foreach (var (what, bad) in new[] { ("the limit", UnsplashSample.Make(status: 403)), ("not a picture", UnsplashSample.Make(picture: () => new byte[500])),
                ("a damaged picture", UnsplashSample.Make(picture: () => { var d = new byte[500]; (d[0], d[1], d[2], d[498], d[499]) = (0xFF, 0xD8, 0xFF, 0xFF, 0xD9); return d; })) })
            {
                Check(await Photos.Use(bad, photos[1], "auto", false) is { Length: > 10 }, what + " is told about");
                Equal(Folders(), had, what + ": no half look");
                Equal(Core.Current(), now, what + ": the look from before stays");
            }

            // The photo of the day.
            new PhotoWishes { Daily = true, Effect = "snow", Rain = true }.Save();
            Equal(await Photos.NewDaily(UnsplashSample.Make(word: "d", picture: () => UnsplashSample.Sky(900, 600))), null, "today's");
            var first = Core.Themes().Single(t => t.Daily);
            Equal((Core.Current(), (string)first.raw["effect"], first.rain), (first.id, "snow", true), "on, with the chosen effect");
            Check(!PhotoWishes.Load().Due(DateTime.Now), "once a day");
            Equal(await Photos.NewDaily(UnsplashSample.Make(word: "e", picture: () => UnsplashSample.Sky(900, 600))), null, "tomorrow's");
            Check(!Directory.Exists(first.dir) && Core.Themes().Single(t => t.Daily).id == Core.Current(), "takes its place");
            Check(Core.Themes().Any(t => t.id == now), "one that was picked stays");
            var kept = Core.Current();
            Core.Keep(kept);
            Equal(await Photos.NewDaily(UnsplashSample.Make(word: "f", picture: () => UnsplashSample.Sky(900, 600))), null, "the day after");
            Check(Core.Themes().Any(t => t.id == kept), "and so does one that was kept");
            Check(await Photos.NewDaily(UnsplashSample.Make(status: 403)) != null && Core.Themes().Any(t => t.Daily), "a day without one: the last stays");
        }
        finally { foreach (var d in Folders().Except(before)) Directory.Delete(Path.Combine(themes, d), true); }
        Equal(Temps().Except(temps).Count(), 0, "no files left behind");
    }

    /// <summary>Who has the widgets, this app or Glass Widgets.</summary>
    private void Owners()
    {
        var name = "BlockDeck.selftest" + Environment.ProcessId;
        bool Elsewhere() { var yes = false; var t = new Thread(() => { using var o = new OnlyOne(name); yes = o.Yes; }); t.Start(); t.Join(); return yes; }
        using (var first = new OnlyOne(name))
        {
            Check(first.Yes, "free");
            Check(!Elsewhere(), "taken");
        }
        Check(Elsewhere(), "free again");
        Check(!Mutex.TryOpenExisting(Program.Name(name), out _), "nothing is left open");
        // A program that ended without giving it back.
        using var hold = new Mutex(false, Program.Name(name));
        var gone = new Thread(() => hold.WaitOne());
        gone.Start();
        gone.Join();
        using (var after = new OnlyOne(name)) Check(after.Yes, "left behind");
        // Glass Widgets only asks whether it exists.
        var other = new Thread(() => { using var m = new Mutex(true, Program.Name(name + "b"), out _); using var o = new ManualResetEvent(false); Ready.Set(); Done.WaitOne(); });
        other.Start();
        Ready.WaitOne();
        using (var late = new OnlyOne(name + "b")) Check(!late.Yes, "Glass Widgets has it");
        Done.Set();
        other.Join();
        Check(!Mutex.TryOpenExisting(Program.Name(name + "b"), out _), "BlockDeck doesn't keep it from starting again");
    }
    private readonly ManualResetEvent Ready = new(false), Done = new(false);
}
