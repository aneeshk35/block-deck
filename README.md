<img src="logo/blockdeck.svg" width="96" alt="BlockDeck logo">

# BlockDeck

Living wallpapers, 66 desktop widgets and one button that hides every window. For Windows 10 and 11.

![A desktop with the Aurora Village look and widgets on it](docs/pictures/desktop.jpg)

*Drawn from a look and widgets with made-up data, not a screenshot.*

- **Looks.** 77 wallpapers across all your screens, and all of them move: leaves sway, lakes ripple, fog pours through
  valleys, a black hole bends the stars, traffic flies through a city in the rain.
- **Rain on glass.** Every look has its own switch for raindrops.
- **Photos from Unsplash.** Search free photos in the app and click one to make it a look.
- **Widgets.** Weather, music, calendar, tasks, batteries and clipboard history, plus a large set for people who write code
  or work with AI. Drag them to the size you want.
- **Hide all.** Ctrl+Alt+B clears the desk and brings everything back.

## Install

You need 64-bit Windows 11, or Windows 10 version 2004 or later. You don't need to install .NET or anything else.

1. Download a zip from [Releases](https://github.com/aneeshk35/block-deck/releases): the full one (about 920 MB, every
   look) or the lite one (about 190 MB, six looks).
2. Unzip it and put the `BlockDeck` folder somewhere you can write to, such as `C:\Users\<you>\BlockDeck`. Not in Program
   Files, because BlockDeck keeps its looks and settings next to itself.
3. Open `BlockDeck.exe` and click a look. Your own wallpaper is saved first, as "My old setup".

**About the warning.** BlockDeck isn't signed, so Windows may say "Windows protected your PC"; More info > Run anyway opens it.
The warning means that Windows doesn't know who made the program. It is neither a sign of a virus nor a promise that there
is none. To be sure that you have the file that was released, compare `Get-FileHash <the zip>` in PowerShell with
`SHA256SUMS.txt` on the release page, or [build it yourself](#building-it-yourself).

After that, BlockDeck lives by the clock, maybe behind the small arrow. Click its icon to open it, right-click it for the
menu. General > Start with Windows brings your look and widgets back after a restart.

## Looks

![Twelve of the looks made for BlockDeck](docs/pictures/looks.jpg)

Click a picture to put it on. It spreads over all your screens. Previous and Next go through the looks and skip still
pictures you added yourself. Moving looks pause while windows cover your screens or a full-screen game runs.

These four are made from real photos, cut into layers:

| Misty Peaks | Autumn Valley | Stormy Lake | Neon City Rain |
| --- | --- | --- | --- |
| ![Misty Peaks](looks/misty-peaks/thumb.jpg) | ![Autumn Valley](looks/autumn-valley/thumb.jpg) | ![Stormy Lake](looks/stormy-lake/thumb.jpg) | ![Neon City Rain](looks/neon-city/thumb.jpg) |

And there are 29 from photos on Unsplash, such as these:

| Red Forest | Shinjuku Rain | Emerald Lake | Milky Way |
| --- | --- | --- | --- |
| ![Red Forest](looks/red-forest/thumb.jpg) | ![Shinjuku Rain](looks/shinjuku-rain/thumb.jpg) | ![Emerald Lake](looks/emerald-lake/thumb.jpg) | ![Milky Way](looks/milky-way/thumb.jpg) |

Photos by Jörg Braukmann, Rbrechko, Isiwal (CC BY-SA 4.0) and David Zhang (CC BY-SA 2.0), changed. Every photo, its author
and its licence are in [CREDITS.md](CREDITS.md).

**Rain.** The drop in the corner of each picture turns rain on or off for that look, also your own pictures, without switching
to it. "Rain on glass" does it for the look that is on, "Rain on all" and "Rain off on all" for every one. Only "My old
setup" never has rain.

![Neon Rain with rain on the glass](docs/pictures/rain.jpg)

**Your own.** "Add a picture or video" takes jpg, png, webp, bmp, tiff, mp4, m4v, mov and wmv. Use one at least as large as
all your screens together for full sharpness. It is copied into BlockDeck's `themes` folder; to remove it, choose "Open the
looks folder" and delete its folder.

**Photos from Unsplash.** Looks > Find a photo on Unsplash. The first time you need a free Access Key of your own, which you
make at [unsplash.com/developers](https://unsplash.com/developers); BlockDeck keeps it encrypted on your PC. Then search or
pick a topic and click a photo. It comes in the size of your whole desktop and becomes a look, with the photographer's name.
"Surprise me" picks one for you, and "New photo every day" (off at first) brings another each day in the place of yesterday's,
unless you keep that one. A new key allows 50 requests an hour: each search, page or chosen photo is one, a surprise is two.
The photos have the [Unsplash License](https://unsplash.com/license).

**Your old wallpaper.** "Back to my old setup" on the Looks page restores what you had.

## Widgets

![Some of the widgets, with sample data](docs/pictures/widgets.jpg)

Turn them on in the Widgets page or from the icon by the clock.

- **Move** one by dragging it.
- **Resize** it by dragging its bottom right corner, or right-click it and pick S, M or L.
- **BlockDeck originals** are at the top of the page: the day in huge letters, your PC's numbers as lines of text and a block
  calendar, straight on the wallpaper. "Turn all on" puts all three where the first BlockDeck had them. Right-click one for
  pixel or clean lettering and its color.
- **All at once:** Appearance has Smaller and Bigger for every widget, a simple look, Clean Up to put them in order, and a
  lock for their positions.

## Hide all

The button in BlockDeck, or Ctrl+Alt+B anywhere, minimizes every window so that only the wallpaper and widgets are left.
Press it again and they come back. Windows of programs that run as administrator may stay, because Windows doesn't let
BlockDeck touch them.

## With Glass Widgets

[Glass Widgets](https://github.com/aneeshk35/glass-widgets) is the app these widgets come from. It has a BlockDeck widget that
shows the look that is on and has buttons for the next one, rain and Hide all.

Both apps can run at once. They share the widgets and their settings, so only one shows them: whichever started first. If
that is Glass Widgets, BlockDeck does the looks and Hide all. To have the widgets in BlockDeck instead, quit Glass Widgets,
then quit BlockDeck too and start it again.

## With anything else

Scripts, shortcuts, macro keys and your own widgets can use BlockDeck too. It writes a small status file and takes commands:

```
BlockDeck.exe --next
BlockDeck.exe --apply orbit
BlockDeck.exe --rain toggle
BlockDeck.exe --toggle
```

[docs/integration.md](docs/integration.md) has all of it, with examples for PowerShell, C#, Python and Stream Deck.

## Memory

Measured on one PC: about 120 MB for the app with eight widgets, and about 210 MB more for the
program that draws a moving look. The Lantern Room widget adds about 150 MB while music plays and its room can be seen, and
nothing once it's put away. Yours will differ with the size of your screens, the look and the widgets.

## Privacy

BlockDeck has no account, no ads and no tracking, and the looks, rain and Hide all work without the internet. Only the
Unsplash page goes online, after you gave it a key: what you search for and which photo you take go to Unsplash, and with "New
photo every day" it asks for one each day. Some widgets
go online for what they show, such as the weather or the status of a service, and only while you have them on. What each one
contacts is listed in the [Glass Widgets privacy page](https://github.com/aneeshk35/glass-widgets/blob/main/docs/PRIVACY-WINDOWS.md).
The Lantern Room isn't on that page: for the words on its wall it sends the title, artist, album and length of the song to
[LRCLIB](https://lrclib.net/). Its options turn that off.
BlockDeck's status file holds the names of your looks and where BlockDeck is. It stays on your PC.

## Update it

1. Looks > Back to my old setup, then General > Quit.
2. Put the new BlockDeck folder in the place of the old one. Looks you added are in its `themes` folder: move those along.
3. Open BlockDeck.exe. Your widgets and your saved wallpaper are still there.

## Remove it

1. Looks > Back to my old setup.
2. General > switch off Start with Windows, then Quit.
3. Delete the BlockDeck folder.

Left over are `%LOCALAPPDATA%\BlockDeck` (the status file and your choices for
Unsplash) and `%LOCALAPPDATA%\GlassWidgets` (widget settings, which the
Glass Widgets app uses too). Delete them if you don't need them.

## Building it yourself

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet run -c Release --project app/GlassWidgets.Tests
dotnet publish app/GlassWidgets.Windows -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o out/BlockDeck
dotnet build live -c Release -o out/live
copy out/live/BlockDeckLive.exe out/BlockDeck
copy live/app.ico out/BlockDeck
```

The first line runs the checks. One of them makes links between folders, which Windows only allows with Developer Mode on or
as administrator; without that, the LocalCodeDisk group fails.

The big picture files of the looks aren't in git. Download a release zip and take them from there:

```powershell
powershell -ExecutionPolicy Bypass -File tools\get-looks.ps1 -Zip <the zip> -To out\BlockDeck\themes
```

| Folder | What is in it |
| --- | --- |
| `app` | The app: looks page, widgets, Hide all, commands |
| `live` | The program that draws moving looks and rain |
| `looks` | Settings, shaders and small pictures of each look |
| `scenes` | The scripts that made the scenes |
| `tools` | `pack.ps1` builds the release zips, `get-looks.ps1` fetches the big files |

## Credits and licence

Photos and data by others, and what you may do with them, are in [CREDITS.md](CREDITS.md). They keep their own licences.

Copyright (C) 2026 aneeshk35. BlockDeck's own code, scripts and scenes are free software under the
[GNU General Public License, version 3](LICENSE): you may use, change and share them, and versions you share must come with
their source under the same licence. They come without any warranty.

BlockDeck is not affiliated with, endorsed by or connected to Mojang, Microsoft or Minecraft, and contains no game files.
