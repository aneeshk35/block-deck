using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassLink;
using GlassWidgets.Windows.Features.Day;

namespace GlassWidgets.Windows;

internal sealed class LinkGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("clipboard", s => new LinkStore(s, "clipboard"), s => new ClipboardWidget(s)),
        Feature.Of("dropShelf", s => new LinkStore(s, "dropShelf"), s => new DropShelfWidget(s)),
        Feature.Of("peerStatus", s => new LinkStore(s, "peerStatus"), s => new PeerStatusWidget(s)),
    ];
}

/// <summary>Passes on changes from the link to other computers, and what it holds: the views ask this and not the link, so
/// that the gallery's made-up computer goes through the same drawing.</summary>
internal sealed class LinkStore : WidgetStore
{
    public LinkStore(bool sample, string kind) : base(sample, kind)
    {
        if (sample) { MakeSample(); return; }
        if (App.Link is { } link) link.Changed += () => { if (!_queued) { _queued = true; AppHost.Post(() => { _queued = false; Publish(Remember); }); } };
    }

    private volatile bool _queued;
    public LinkService? Link => IsSample ? null : App.Link;
    public override TimeSpan Interval => Never;

    private IReadOnlyList<PairedDevice> _devices = [];
    private IReadOnlyList<ClipItem> _clips = [];
    private IReadOnlyList<Transfer> _transfers = [];

    public IReadOnlyList<PairedDevice> Devices => Link?.Devices ?? _devices;
    public IReadOnlyList<ClipItem> Clips => Link?.Clips ?? _clips;
    public IReadOnlyList<Transfer> Transfers => Link?.Transfers ?? _transfers;
    public bool IsOnline(string id) => IsSample || Link?.IsOnline(id) == true;
    public bool AnyOnline => IsSample || Link?.AnyOnline == true;
    public PairedDevice? Preferred => Devices is { Count: > 0 } all ? all.FirstOrDefault(d => IsOnline(d.Id)) ?? all[0] : null;
    public PeerStatus? Status => IsSample ? Recent[^1] : Preferred is { } d ? Link?.StatusOf(d.Id) : null;

    /// <summary>What the other computer said in the last minutes, oldest first.</summary>
    public IReadOnlyList<PeerStatus> Recent { get; private set; } = [];
    private string? _whose;
    private const int Kept = 60;

    private void Remember()
    {
        if (Kinds[0] != "peerStatus") return;
        if (Preferred?.Id is var id && id != _whose) (_whose, Recent) = (id, []);
        if (Status is not { } now || (Recent.Count > 0 && ReferenceEquals(Recent[^1], now))) return;
        // A gap of minutes isn't part of the same line.
        Recent = [.. Recent.Where(s => (now.At - s.At).TotalMinutes < 5).TakeLast(Kept - 1), now];
    }

    private void MakeSample()
    {
        const string mac = "MacBook Pro";
        var now = DateTime.UtcNow;
        _devices = [new PairedDevice { Id = "sample", Name = mac, Os = "macOS", Key = "", LastSeen = now }];
        _clips = [new("1", true, mac, "The address is 12 Harbor Street, second floor.", null, now.AddMinutes(-2)), new("2", false, mac, "https://example.com/brief", null, now.AddMinutes(-9)),
            new("3", true, mac, "Oat milk, lemons, rice", null, now.AddMinutes(-34)), new("4", true, mac, "Thanks! Thursday at ten works for everyone, I'll book the big room and send the invite.", null, now.AddMinutes(-71)),
            new("5", false, mac, "#2F6FED", null, now.AddMinutes(-130))];
        Transfer File(string name, double megabytes, bool incoming, TransferState state, double done = 1) => new() { Id = Guid.NewGuid(), Name = name, Size = (long)(megabytes * 1048576), Done = (long)(megabytes * 1048576 * done), Incoming = incoming, Device = mac, State = state };
        _transfers = [File("slides.pdf", 48, false, TransferState.Active, 0.62), File("IMG_2041.heic", 3, true, TransferState.Done), File("poster final.png", 12, false, TransferState.Done), File("notes.txt", 0.01, true, TransferState.Done), File("interview.m4a", 86, false, TransferState.Done)];
        const double gb = 1073741824;
        Recent = [.. Enumerable.Range(0, 40).Select(i => new PeerStatus(i == 39 ? 0.34 : 0.3 + 0.16 * Math.Sin(i / 3.1) + 0.1 * Math.Sin(i * 1.7), 9.8 * gb, 16 * gb, 0.82, false, 1840, null, null,
            1.6e6 * (1.2 + Math.Sin(i / 4.0) + 0.3 * Math.Sin(i * 2.3)), 2.2e5 * (1.3 + Math.Sin(i / 2.6)), now.AddSeconds((i - 39) * 3)))];
    }

    public override Glance Glance(DateTime now)
    {
        var icon = new Art.Icon(Icons.Of(Kinds[0]));
        if (IsSample) return Kinds[0] == "peerStatus" ? new("34", "MacBook Pro", "%", new Art.Ring(0.34)) : new("", Kinds[0] == "clipboard" ? "Send clipboard" : "Drop files here", Art: icon);
        if (Preferred is not { } d) return new("", "Pair a computer", Art: icon);
        if (!Link!.IsOnline(d.Id)) return new("", $"{d.Name} is offline", Art: icon);
        if (Kinds[0] == "peerStatus" && Link.StatusOf(d.Id) is { } s) return new($"{Math.Round(s.Cpu * 100)}", d.Name, "%", new Art.Ring(s.Cpu));
        return new("", d.Name, Art: icon);
    }
}

/// <summary>The three link widgets keep what they drew until something on it changes: status messages arrive every few seconds.</summary>
internal abstract class LinkView(LinkStore store) : FeatureView<LinkStore>(store)
{
    private UIElement? _drawn;
    private string _shown = "";
    protected LinkService? Link => Store.Link;

    /// <summary>Everything that can change what's drawn.</summary>
    protected abstract string Signature();
    protected abstract UIElement Draw(Room room);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var signature = $"{room}|{Signature()}";
        if (_drawn != null && signature == _shown) return _drawn;
        _shown = signature;
        return _drawn = Draw(room);
    }

    protected static UIElement PairPrompt(Room room, string kind, string text) =>
        DayUi.Ask(room, Icons.Of(kind), "Pair your other computer", text, "Pair a device", () => App.ShowDevices());

    protected string Devices() => string.Join(",", Store.Devices.Select(d => $"{d.Id}:{d.Name}:{Store.IsOnline(d.Id)}"));

    /// <summary>A computer's name with a dot that's lit while it's connected.</summary>
    protected static FrameworkElement Computer(string name, bool online)
    {
        var dot = W.Dot(online ? Ui.Primary : Ui.Tertiary, 5);
        dot.Margin = new Thickness(0, 0, 6, 0);
        var text = Ui.Text(name, 10.5, online ? Ui.Primary : Ui.Secondary);
        text.VerticalAlignment = VerticalAlignment.Center;
        return new DockPanel { Children = { dot, text }, MaxWidth = 130, ToolTip = online ? $"{name} is connected" : $"{name} is offline" };
    }
}

/// <summary>Send this PC's clipboard to the other computer; show what it sent, ready to copy.</summary>
internal sealed class ClipboardWidget(LinkStore store) : LinkView(store)
{
    private string? _copiedId;
    /// <summary>How sending went, for a moment.</summary>
    private string? _said;
    // The received images' thumbnails, each decoded once.
    private readonly Dictionary<string, BitmapSource?> _thumbs = [];

    // Received images come from another machine: refuse dimensions that would decode to gigabytes.
    private const int MaxImageSide = 16384;
    private const long MaxImagePixels = 64L * 1024 * 1024;

    // "5m ago" moves on also while nothing arrives.
    protected override TimeSpan? Tick => Store.IsSample ? null : TimeSpan.FromSeconds(30);

    protected override string Signature() => $"{Devices()}|{_copiedId}|{_said}|{string.Join(",", Store.Clips.Select(c => $"{c.Id}:{Ui.Ago(c.At)}"))}";

    protected override UIElement Draw(Room room)
    {
        var clips = Store.Clips;
        foreach (var old in _thumbs.Keys.Where(k => clips.All(c => c.Id != k)).ToList()) _thumbs.Remove(old);
        var devices = Store.Devices;
        if (devices.Count == 0) return W.Frame(W.Header("clipboard"), PairPrompt(room, "clipboard", "Copy on this PC, paste on your other computer, and the other way round."));
        if (room == Room.Small)
        {
            var first = Store.Preferred!;
            return DayUi.Dock(W.HeaderNamed("Clipboard", Icons.Of("clipboard")), Computer(first.Name, Store.IsOnline(first.Id)), new Border { Child = Send(false), Margin = new Thickness(0, 10, 0, 10) });
        }
        var header = W.Header("clipboard", [.. devices.Take(2).Select(d => Computer(d.Name, Store.IsOnline(d.Id)))]);
        if (room == Room.Medium)
        {
            UIElement right = clips.FirstOrDefault(c => c.Incoming) is { } received ? Note(received) : DayUi.Ask(Room.Small, "", "Nothing received yet");
            var both = new Grid { ColumnDefinitions = { new() { Width = new GridLength(108) }, new() { Width = new GridLength(16) }, new() }, Children = { Send(false), right } };
            Grid.SetColumn(right, 2);
            return W.Frame(header, both, 10);
        }
        var send = Send(true);
        send.Height = 62;
        if (clips.Count == 0) return W.Frame(header, DayUi.Dock(send, null, DayUi.Ask(room, "paste", "Nothing here yet", "What you send and receive appears here, ready to copy.")), 12);
        var section = DayUi.Section("Recent");
        var rows = new StackPanel();
        foreach (var r in DayUi.Fitting(clips.Select(Line), 326, 326 - 16 - 12 - 62 - 30, 0)) rows.Children.Add(r);
        return W.Frame(header, DayUi.Dock(W.Stack(14, send, section), null, rows), 12);
    }

    /// <summary>The dashed area that sends what was last copied here. `wide` has the icon beside the words.</summary>
    private Grid Send(bool wide)
    {
        var icon = Icons.Make(_said == "Sent" ? "check" : "send", 20);
        var words = W.Wrapped(_said ?? "Send clipboard", wide ? 13 : 12, null, 3);
        words.FontWeight = FontWeights.SemiBold;
        FrameworkElement inside;
        if (wide) inside = W.Line(14, icon, W.Stack(0, words, W.Quiet(Store.AnyOnline ? "Sends what you last copied on this PC" : "Your other computer is offline")));
        else
        {
            words.TextAlignment = TextAlignment.Center;
            words.Margin = new Thickness(6, 0, 6, 0);
            inside = W.Stack(7, icon, words);
        }
        inside.VerticalAlignment = VerticalAlignment.Center;
        inside.HorizontalAlignment = HorizontalAlignment.Center;
        var send = Ui.DashedBox(inside);
        send.Background = Brushes.Transparent;
        send.Cursor = System.Windows.Input.Cursors.Hand;
        send.Opacity = Store.AnyOnline ? 1 : 0.5;
        send.ToolTip = Store.AnyOnline ? "Sends what you last copied on this PC" : "The other computer is offline";
        Ui.OnClick(send, SendClipboard);
        return send;
    }

    private BitmapSource? Thumb(ClipItem item)
    {
        if (!_thumbs.TryGetValue(item.Id, out var thumb)) _thumbs[item.Id] = thumb = Decode(item.Png!, thumbnail: true);
        return thumb;
    }

    private FrameworkElement Shown(ClipItem item, double size, int lines)
    {
        if (item.Png == null) return W.Wrapped((item.Text ?? "").Trim(), size, null, lines);
        if (Thumb(item) is { } thumb) return new Image { Source = thumb, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, MaxHeight = lines * 17 };
        return W.Quiet("This image can't be shown");
    }

    private Button CopyChip(ClipItem item, bool prominent) => W.Chip(_copiedId == item.Id ? "Copied" : "Copy", () => Copy(item), prominent: prominent, tip: "Copy it to this PC's clipboard");

    /// <summary>Medium: the newest thing that arrived.</summary>
    private DockPanel Note(ClipItem item) =>
        DayUi.Dock(null, W.Split(W.Quiet($"{item.Device}, {Ui.Ago(item.At)}"), CopyChip(item, true)), Shown(item, 13, 4));

    /// <summary>Large: one thing that was sent or received.</summary>
    private FrameworkElement Line(ClipItem item)
    {
        var icon = Icons.Make(item.Incoming ? "download" : "upload", 12, Ui.Secondary);
        (icon.Width, icon.Margin, icon.ToolTip) = (16, new Thickness(0, 0, 10, 0), item.Incoming ? "Received" : "Sent");
        var words = W.Stack(0, Shown(item, 12.5, 2), W.Quiet($"{(item.Incoming ? "From" : "To")} {item.Device}, {Ui.Ago(item.At)}"));
        words.VerticalAlignment = VerticalAlignment.Center;
        var row = W.Split(new DockPanel { Children = { icon, words } }, CopyChip(item, false));
        row.Margin = new Thickness(0, 5, 0, 5);
        return row;
    }

    /// <summary>
    /// Decodes a received PNG after checking its header dimensions, so a small file that claims to be
    /// 30000x30000 is refused before anything is allocated. The thumbnail is decoded straight to the
    /// size it's shown at (2x for high-DPI screens); only Copy needs the full image.
    /// </summary>
    private static BitmapSource? Decode(byte[] png, bool thumbnail)
    {
        try
        {
            int width, height;
            using (var header = new MemoryStream(png, writable: false))
            {
                // PngBitmapDecoder also rejects anything that isn't a PNG; DelayCreation reads only the header.
                var frame = new PngBitmapDecoder(header, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
                (width, height) = (frame.PixelWidth, frame.PixelHeight);
            }
            if (width <= 0 || height <= 0 || width > MaxImageSide || height > MaxImageSide || (long)width * height > MaxImagePixels) return null;

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = new MemoryStream(png, writable: false);
            if (thumbnail)
            {
                // Scale by whichever side limits it most, and set only that side so the aspect ratio holds.
                // Never scale up: a thin strip decoded to 124px tall could be enormous.
                const double maxW = 480, maxH = 124;
                var scale = Math.Min(maxW / width, maxH / height);
                if (scale < 1)
                {
                    if (maxH / height <= maxW / width) bmp.DecodePixelHeight = Math.Max(1, (int)Math.Round(height * scale));
                    else bmp.DecodePixelWidth = Math.Max(1, (int)Math.Round(width * scale));
                }
            }
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    private void Copy(ClipItem item)
    {
        if (Store.IsSample) return;
        try
        {
            if (item.Png != null)
            {
                if (Decode(item.Png, thumbnail: false) is not { } image) return;
                Clipboard.SetImage(image);
            }
            else Clipboard.SetText(item.Text ?? "");
            _copiedId = item.Id;
            Queue();
            W.Later(1.5, () => { if (_copiedId == item.Id) { _copiedId = null; Queue(); } });
        }
        catch { /* clipboard busy; the user can click again */ }
    }

    private void SendClipboard()
    {
        if (Link == null) return;
        try
        {
            // Password managers tag copied passwords so clipboard tools skip them. Respect that.
            if (Clipboard.ContainsData("ExcludeClipboardContentFromMonitorProcessing") || IsZeroFlag("CanIncludeInClipboardHistory"))
            {
                Flash("Passwords aren't sent");
                return;
            }
            byte[]? png = null;
            string? text = null;
            if (Clipboard.ContainsText()) text = Clipboard.GetText();
            // Empty text isn't sent (the protocol says so, and it crashed older receivers); try the image instead.
            if (string.IsNullOrEmpty(text))
            {
                text = null;
                png = ClipboardPng();
            }
            if (text == null && png == null) { Flash("Clipboard is empty"); return; }
            Flash(Link.SendClip(text, png) switch
            {
                LinkService.ClipResult.Sent => "Sent",
                LinkService.ClipResult.TooLarge => "Too large (8 MB max)",
                _ => "The other computer is offline",
            });
        }
        catch { Flash("Clipboard is busy, try again"); }
    }

    /// <summary>
    /// The clipboard image as PNG. Screenshot tools and browsers put a lossless "PNG" format next to the
    /// bitmap, so that's used as is. Otherwise the DIB is decoded directly: Clipboard.GetImage goes through
    /// CF_BITMAP and treats the unused fourth byte of a 32-bit DIB as alpha, which is usually 0, so the
    /// image arrives fully transparent. GetImage is only the last resort.
    /// </summary>
    private static byte[]? ClipboardPng()
    {
        if (Clipboard.ContainsData("PNG"))
        {
            var bytes = Clipboard.GetData("PNG") switch
            {
                MemoryStream ms => ms.ToArray(),
                byte[] b => b,
                _ => null,
            };
            if (bytes is { Length: > 8 } && bytes.AsSpan(0, 8).SequenceEqual(PngSignature)) return bytes;
        }
        BitmapSource? source = null;
        if (Clipboard.ContainsData(DataFormats.Dib))
        {
            try
            {
                source = Clipboard.GetData(DataFormats.Dib) switch
                {
                    MemoryStream dib => FromDib(dib.ToArray()),
                    BitmapSource b => b,
                    _ => null,
                };
            }
            catch { source = null; }
        }
        if (source == null && Clipboard.ContainsImage()) source = Clipboard.GetImage();
        if (source == null) return null;

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(OpaqueIfAlphaUnused(source)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// Decodes a CF_DIB (a BITMAPINFOHEADER, optional masks and palette, then pixels) by putting the
    /// 14-byte BMP file header in front of it, which is all the BMP decoder is missing.
    /// </summary>
    private static BitmapSource? FromDib(byte[] dib)
    {
        if (dib.Length < 40) return null;
        var headerSize = BitConverter.ToInt32(dib, 0);
        var bitCount = BitConverter.ToUInt16(dib, 14);
        var compression = BitConverter.ToInt32(dib, 16);
        var colorsUsed = BitConverter.ToInt32(dib, 32);
        if (headerSize < 40 || headerSize > dib.Length) return null;
        // A plain BITMAPINFOHEADER with BI_BITFIELDS (3) is followed by three DWORD colour masks; the V4/V5
        // headers carry them inside. Palettes follow for 8 bits per pixel or less.
        var masks = headerSize == 40 && compression == 3 ? 12 : 0;
        // A bit count of 0 means a JPEG/PNG-compressed DIB, which has no palette.
        var paletteEntries = colorsUsed > 0 ? colorsUsed : bitCount is > 0 and <= 8 ? 1 << bitCount : 0;
        long pixelOffset = 14L + headerSize + masks + paletteEntries * 4L;
        if (pixelOffset >= 14L + dib.Length) return null;

        var file = new byte[14 + dib.Length];
        file[0] = (byte)'B';
        file[1] = (byte)'M';
        BitConverter.GetBytes(file.Length).CopyTo(file, 2);
        BitConverter.GetBytes((int)pixelOffset).CopyTo(file, 10);
        dib.CopyTo(file, 14);
        var frame = new BmpBitmapDecoder(new MemoryStream(file), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        frame.Freeze();
        return frame;
    }

    /// <summary>
    /// A 32-bit bitmap whose alpha bytes are all 0 almost always means the alpha channel is unused (screenshots,
    /// browser copies), not a fully transparent image; send it opaque.
    /// </summary>
    private static BitmapSource OpaqueIfAlphaUnused(BitmapSource source)
    {
        if (source.Format != PixelFormats.Bgra32 && source.Format != PixelFormats.Pbgra32) return source;
        var stride = source.PixelWidth * 4;
        var pixels = new byte[(long)stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        for (var i = 3; i < pixels.Length; i += 4)
            if (pixels[i] != 0) return source;
        // Same bytes read as Bgr32. Converting instead would un-premultiply Pbgra32 by an alpha of 0 and go black.
        return BitmapSource.Create(source.PixelWidth, source.PixelHeight,
            source.DpiX > 0 ? source.DpiX : 96, source.DpiY > 0 ? source.DpiY : 96, PixelFormats.Bgr32, null, pixels, stride);
    }

    /// <summary>True when a clipboard format holds a DWORD 0, which apps use to say "keep this out of history".</summary>
    private static bool IsZeroFlag(string format)
    {
        if (!Clipboard.ContainsData(format) || Clipboard.GetData(format) is not MemoryStream ms || ms.Length < 4) return false;
        var bytes = new byte[4];
        ms.Position = 0;
        return ms.Read(bytes, 0, 4) == 4 && BitConverter.ToInt32(bytes, 0) == 0;
    }

    private void Flash(string message)
    {
        _said = message;
        Queue();
        W.Later(1.6, () => { if (ReferenceEquals(_said, message)) { _said = null; Queue(); } });
    }
}

/// <summary>Drop files here to send them to the Mac.</summary>
internal sealed class DropShelfWidget : LinkView
{
    private const string DropIcon = "download", IdleIcon = "file";

    private bool _dragOver;
    // The parts of the drop zone a drag changes, so a drag updates them in place.
    private Grid? _zone;
    private TextBlock? _zoneIcon;

    public DropShelfWidget(LinkStore store) : base(store)
    {
        if (store.IsSample) return;
        Background = Brushes.Transparent;
        AllowDrop = true;
        DragEnter += OnDrag;
        DragOver += OnDrag;
        // DragLeave also bubbles up from child elements as the cursor crosses them, followed at once by a
        // DragEnter. Rebuilding the tree here would detach the element that DragEnter is about to be raised
        // on, so the highlight would flicker off; changing the zone in place leaves no visible gap.
        DragLeave += (_, _) => SetDragVisual(false);
        Drop += OnDrop;
    }

    private void SetDragVisual(bool on)
    {
        if (_dragOver == on) return;
        _dragOver = on;
        if (_zone != null) _zone.Background = on ? Ui.White(0.1) : Brushes.Transparent;
        if (_zoneIcon != null) _zoneIcon.Text = Icons.Codes[on ? DropIcon : IdleIcon].ToString();
    }

    protected override string Signature() => $"{Devices()}|{string.Join(",", Store.Transfers.Select(t => $"{t.Id}:{t.Name}:{t.State}:{Ui.Percent(t.Fraction)}:{t.SavedPath}"))}";

    protected override UIElement Draw(Room room)
    {
        (_zone, _zoneIcon) = (null, null);
        var header = W.Header("dropShelf");
        if (Store.Preferred is not { } device) return W.Frame(header, PairPrompt(room, "dropShelf", "Drop files here to send them to your other computer."));
        var all = Store.Transfers;
        var zone = Zone(device, Store.IsOnline(device.Id), room == Room.Large);
        if (room == Room.Small) return DayUi.Dock(header, all.Count == 0 ? null : Line(all[0], false, 8), new Border { Child = zone, Margin = new Thickness(0, 8, 0, 0) });
        if (room == Room.Medium)
        {
            UIElement list = all.Count > 0 ? W.Stack(0, [.. all.Take(4).Select(t => Line(t, false, 0))]) : DayUi.Ask(Room.Small, "", "Nothing sent or received yet");
            var side = W.Frame(header, list, 10);
            var both = new Grid { ColumnDefinitions = { new() { Width = new GridLength(132) }, new() { Width = new GridLength(18) }, new() }, Children = { zone, side } };
            Grid.SetColumn(side, 2);
            return both;
        }
        zone.Height = 84;
        if (all.Count == 0) return W.Frame(header, DayUi.Dock(zone, null, DayUi.Ask(room, "folder", "Nothing here yet", "Files you send and receive are listed here. Click one that arrived to find it in its folder.")), 12);
        var done = all.Any(t => t.State is TransferState.Done or TransferState.Failed);
        var section = DayUi.Section("Recent", done ? DayUi.Link("Clear", () => Link?.ClearFinishedTransfers(), "Empty this list. The files stay where they are") : null);
        const double left = 326 - 16 - 12 - 84 - 30;
        // A few get a second line each; more than that only fit with one.
        var tall = all.Count * 36 <= left;
        return W.Frame(header, DayUi.Dock(W.Stack(14, zone, section), null, W.Stack(0, [.. DayUi.Fitting(all.Select(t => Line(t, tall, 0)), 326, left, 0)])), 12);
    }

    private Grid Zone(PairedDevice device, bool online, bool wide)
    {
        var icon = (TextBlock)Icons.Make(_dragOver ? DropIcon : IdleIcon, 20, online ? Ui.Primary : Ui.Tertiary);
        var label = W.Wrapped(online ? wide ? $"Drop files to send to {device.Name}" : $"Drop to send to {device.Name}" : $"{device.Name} is offline", 12, online ? Ui.Primary : Ui.Secondary, 3);
        label.FontWeight = FontWeights.SemiBold;
        label.TextAlignment = TextAlignment.Center;
        label.Margin = new Thickness(10, 0, 10, 0);
        var inside = W.Stack(6, icon, label);
        inside.VerticalAlignment = VerticalAlignment.Center;
        var zone = Ui.DashedBox(inside);
        zone.Background = _dragOver ? Ui.White(0.1) : Brushes.Transparent;
        (_zone, _zoneIcon) = (zone, icon);
        return zone;
    }

    /// <summary>One file on its way or there. `tall` has a second line, with its size and where it goes.</summary>
    private static FrameworkElement Line(Transfer t, bool tall, double above)
    {
        var icon = Icons.Make(t.Incoming ? "download" : "upload", tall ? 13 : 10, Ui.Secondary);
        (icon.Width, icon.Margin) = (tall ? 18 : 12, new Thickness(0, 0, tall ? 10 : 6, 0));
        var failed = t.State == TransferState.Failed;
        var name = Ui.Text(t.Name, tall ? 12.5 : 11.5, null, tall ? FontWeights.SemiBold : FontWeights.Normal);
        var active = t.State == TransferState.Active;
        FrameworkElement words = !tall ? name : W.Stack(active ? 5 : 0, name, active ? W.MeterBar(t.Fraction, 3) : W.Quiet($"{Format.Size(t.Size)} {(t.Incoming ? "from" : "to")} {t.Device}"));
        words.VerticalAlignment = VerticalAlignment.Center;
        var row = W.Split(new DockPanel { Children = { icon, words } }, W.Number(Detail(t), 10.5, failed ? Ui.Alert : Ui.Secondary));
        (row.Height, row.Background, row.Margin) = (tall ? 36 : 20, Brushes.Transparent, new Thickness(0, above, 0, 0));
        row.ToolTip = failed && t.Error is { } why ? why : t.Name;
        if (t.SavedPath is not { } path) return row;
        row.Cursor = System.Windows.Input.Cursors.Hand;
        row.ToolTip = $"Show {t.Name} in File Explorer";
        Ui.OnClick(row, () => OpenIn.Explorer(path));
        return row;
    }

    private static string Detail(Transfer t) => t.State switch
    {
        TransferState.Waiting => "preparing",
        TransferState.Active => Ui.Percent(t.Fraction),
        TransferState.Done => t.Incoming ? "received" : "sent",
        _ => "failed",
    };

    private void OnDrag(object sender, DragEventArgs e)
    {
        var device = Store.Preferred;
        var ok = e.Data.GetDataPresent(DataFormats.FileDrop) && device != null && Store.IsOnline(device.Id);
        e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
        SetDragVisual(ok);
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        SetDragVisual(false);
        var device = Store.Preferred;
        if (Link is { } link && device != null && link.IsOnline(device.Id) && e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0)
            _ = link.SendFiles(paths, device.Id);
        e.Handled = true;
    }
}

/// <summary>The other computer's CPU, memory, battery and fan.</summary>
internal sealed class PeerStatusWidget(LinkStore store) : LinkView(store)
{
    // "Last seen 5m ago" moves on also while nothing arrives.
    protected override TimeSpan? Tick => Store.IsSample ? null : TimeSpan.FromSeconds(30);

    protected override string Signature() => $"{Devices()}|{Store.Status?.At.Ticks}|{(Store.Preferred is { LastSeen: { } seen } d && !Store.IsOnline(d.Id) ? Ui.Ago(seen) : "")}";

    protected override UIElement Draw(Room room)
    {
        if (Store.Preferred is not { } device) return W.Frame(W.Header("peerStatus"), PairPrompt(room, "peerStatus", "See your other computer's CPU, memory and battery here."));
        var header = W.HeaderNamed(device.Name, "devices");
        if (!Store.IsOnline(device.Id) || Store.Status is not { } s)
            return W.Frame(header, room == Room.Small ? Away(device) : DayUi.Ask(room, "computer", Store.IsOnline(device.Id) ? "Waiting for its first message" : $"{device.Name} is offline", device.LastSeen is { } seen ? $"Last seen {Ui.Ago(seen)}" : "Waiting to connect"));
        if (room == Room.Small)
        {
            var rows = W.Stack(0, s.MemTotal > 0 ? Stat("RAM", s.MemUsed / s.MemTotal, NumberFormat.Gb(s.MemUsed)) : null,
                s.Battery is { } b ? Stat(s.Charging ? "Batt \u26A1" : "Batt", b, Ui.Percent(b)) : s.Fan is { } fan ? Stat("Fan", fan / 6000, Fan(fan)) : s.Temp is { } temp ? Stat("Temp", (temp - 30) / 70, $"{temp:0}°") : null);
            var unit = Ui.Text("CPU", 12, Ui.Secondary);
            (unit.VerticalAlignment, unit.Margin) = (VerticalAlignment.Bottom, new Thickness(0, 0, 0, 8));
            var big = W.Line(6, DayUi.Big(Ui.Percent(s.Cpu), 42), unit);
            big.VerticalAlignment = VerticalAlignment.Center;
            return DayUi.Dock(header, rows, DayUi.Shrink(big));
        }
        if (room == Room.Medium)
        {
            var foot = W.Split(W.Quiet(s.MemTotal > 0 ? $"{NumberFormat.Gb(s.MemUsed)[..^1]} of {s.MemTotal / 1073741824:0} GB memory used" : ""), W.Number($"\u2193 {Ui.Bits(s.Down)}"), W.Number($"\u2191 {Ui.Bits(s.Up)}"));
            return DayUi.Dock(header, foot, Rings(s, 62));
        }
        var rings = Rings(s, 66);
        rings.Margin = new Thickness(0, 14, 0, 0);
        var recent = Store.Recent;
        Grid Chart(Func<PeerStatus, double> value)
        {
            // A line needs a few points; the first ones come within seconds.
            var line = recent.Count > 2 ? (UIElement)W.SparkLine([.. recent.Select(value)]) : W.Quiet("The line starts in a few seconds");
            return new Grid { Children = { line }, Margin = new Thickness(0, 6, 0, 0) };
        }
        var span = recent.Count > 2 ? $"Last {Format.Duration(Math.Max(5, (recent[^1].At - recent[0].At).TotalSeconds))}" : "";
        var cpu = DayUi.Dock(DayUi.Section("CPU", W.Quiet(span)), null, Chart(r => r.Cpu));
        var net = DayUi.Dock(DayUi.Section("Network", W.Number($"\u2193 {Ui.Bits(s.Down)}", 11, Ui.Primary), W.Number($"\u2191 {Ui.Bits(s.Up)}", 11)), null, Chart(r => r.Down + r.Up));
        var charts = new Grid { RowDefinitions = { new(), new() { Height = new GridLength(14) }, new() }, Children = { cpu, net } };
        Grid.SetRow(net, 2);
        return DayUi.Dock(header, null, DayUi.Dock(W.Stack(0, rings, DayUi.Hair(11)), null, charts));
    }

    /// <summary>Small: there's no room for a sentence with its name in it, which the header says already.</summary>
    private static UIElement Away(PairedDevice device)
    {
        var all = W.Stack(0, DayUi.Big("Offline", 26, Ui.Secondary), W.Quiet(device.LastSeen is { } seen ? $"Last seen {Ui.Ago(seen)}" : "Waiting to connect"));
        all.VerticalAlignment = VerticalAlignment.Bottom;
        return all;
    }

    private static string Fan(double speed) => speed < 50 ? "idle" : $"{speed:0}";

    /// <summary>Everything that has a full and an empty, side by side.</summary>
    private static Grid Rings(PeerStatus s, double size)
    {
        var all = new List<UIElement> { Ring("CPU", s.Cpu, Ui.Percent(s.Cpu), size) };
        if (s.MemTotal > 0) all.Add(Ring("Memory", s.MemUsed / s.MemTotal, Ui.Percent(s.MemUsed / s.MemTotal), size));
        if (s.Battery is { } b) all.Add(Ring(s.Charging ? "Charging" : "Battery", b, Ui.Percent(b), size));
        if (s.Fan is { } fan && all.Count < 4) all.Add(Ring("Fan", fan / 6000, Fan(fan), size));
        if (s.Temp is { } temp && all.Count < 4) all.Add(Ring("Temperature", (temp - 30) / 70, $"{temp:0}°", size));
        // Four in a row keep to the edges; fewer stand in the middle of their part.
        if (all.Count < 4) { var few = W.Columns(0, [.. all]); few.VerticalAlignment = VerticalAlignment.Center; return few; }
        var g = new Grid { VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < all.Count; i++)
        {
            if (i > 0) g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(all[i], i * 2);
            g.Children.Add(all[i]);
        }
        return g;
    }

    private static StackPanel Ring(string name, double value, string text, double size)
    {
        var number = Ui.Text(text, 15, null, FontWeights.SemiBold, Ui.Display);
        (number.HorizontalAlignment, number.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        var label = W.Quiet(name);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return W.Stack(4, new Grid { Width = size, Height = size, Children = { W.Ring(value, size, 5), number } }, label);
    }

    private static StatRow Stat(string name, double fraction, string value)
    {
        var row = new StatRow();
        row.Set(name, fraction, value);
        return row;
    }
}
