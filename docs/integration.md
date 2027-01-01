# Using BlockDeck from other programs

Anything that can read a file or start a program can show and control BlockDeck: a widget, a script, a shortcut, a macro
key. There is no server, no port and no account; it all stays on your PC. The BlockDeck widget in
[Glass Widgets](https://github.com/aneeshk35/glass-widgets) uses only what is on this page.

## What is on: status.json

`%LOCALAPPDATA%\BlockDeck\status.json` says where BlockDeck is, which looks there are and which one is on. BlockDeck writes
it when it starts and after every change of look, rain or the list of looks. It is UTF-8 without a byte order mark, and is
swapped in whole, so you never read half a file.

```json
{
  "api": 1,
  "version": "1.0.0",
  "exe": "C:\\Users\\you\\BlockDeck\\BlockDeck.exe",
  "current": "blackhole",
  "rain": true,
  "looks": [
    {
      "id": "blackhole",
      "name": "Event Horizon",
      "category": "Sci-fi",
      "still": false,
      "moving": true,
      "canRain": true,
      "rain": true,
      "thumb": "C:\\Users\\you\\BlockDeck\\themes\\blackhole\\thumb.jpg"
    }
  ]
}
```

| Field | Meaning |
| --- | --- |
| `api` | The version of this contract. Goes up only when something that existing readers use changes. |
| `version` | The version of BlockDeck. |
| `exe` | The program to run commands with. |
| `current` | The `id` of the look that is on, or `""` when none is. |
| `rain` | Whether it rains on the current look. |
| `looks` | Every look, in the order BlockDeck shows them. |
| `looks[].id` | What `--apply` takes. Made from the name of the look's folder, so don't show it to people; show `name`. |
| `looks[].still` | A plain picture that Next, Previous and Random skip. |
| `looks[].moving` | It is a moving scene or a video. |
| `looks[].canRain` | False for "My old setup", which never has rain. |
| `looks[].rain` | Rain is switched on for this look. Each look has its own switch, so this can change while another look is on. |
| `looks[].thumb` | A small picture, or `""`. |

Rules for readers:

- Ignore fields you don't know. New ones may appear without a new `api`.
- Treat a missing or garbled file, or an `exe` that isn't there, as "BlockDeck is not installed". The file stays behind when
  somebody deletes BlockDeck.
- The file says what BlockDeck last did, not whether its window or tray icon is running. Commands work either way.
- To follow changes, watch the folder for `status.json` being created, changed or renamed, and also look now and then.
- Any program of the same user can write this file. Before you start `exe`, check that it is a full path on a local drive that ends in
  `BlockDeck.exe`, and start it directly rather than through a shell.

## Doing things: commands

Run `exe` with one of these. The program ends when the command is done.

| Command | What it does |
| --- | --- |
| `--status` | Prints the same JSON, and refreshes `status.json` |
| `--apply <id>` | Puts on a look |
| `--next`, `--prev` | The next or previous look. Skips still pictures and "My old setup" |
| `--random` | Another look, never a still picture or "My old setup" |
| `--rain on`, `--rain off`, `--rain toggle` | Rain on the glass of the current look |
| `--toggle` | Hides every window, or brings them back |
| `--hide`, `--show` | Only the one or the other |
| `--open` | Opens the BlockDeck window |

| Exit code | Meaning |
| --- | --- |
| 0 | Done |
| 1 | It failed, for example rain when no look is on |
| 2 | Unknown command, value or look |
| 3 | Some windows could not be hidden. Usually they belong to a program that runs as administrator |

Good to know:

- Changing the look can take a few seconds. Wait for the end before you send the next command.
- BlockDeck is a windowed program, so a command prompt doesn't wait for it by itself. The examples below do.
- `--rain` is for the look that is on. People switch rain for the others with the drop on each picture in BlockDeck.
- The first look ever put on saves the person's own wallpaper first, as "My old setup".

## Looks made from Unsplash photos

A photo picked on BlockDeck's Unsplash page is a look like any other, in `themes\<id>` beside `BlockDeck.exe`. Its `theme.json`
also has:

| Field | Meaning |
| --- | --- |
| `photo` | `source` is `"unsplash"`; then `id`, `title`, `artist`, `artistPage`, `license`, `page`, `w` and `h`. If you show the picture, name the artist and Unsplash and link to them |
| `effect` | The moving effect that was chosen: `auto`, `none`, `leaves`, `water`, `snow`, `fog`, `stars`, `embers` or `traffic` |
| `daily` | `true` for the photo of the day, which is removed when the next one comes |

## Examples

### PowerShell

```powershell
$s = Get-Content "$env:LOCALAPPDATA\BlockDeck\status.json" -Raw -Encoding UTF8 | ConvertFrom-Json
"On now: " + ($s.looks | Where-Object id -eq $s.current).name

$p = Start-Process $s.exe -ArgumentList '--apply', 'orbit' -Wait -PassThru
$p.ExitCode
```

To read what it prints, use a pipe, which also makes PowerShell wait:

```powershell
$now = & $s.exe --status | ConvertFrom-Json
```

### A shortcut

Right-click the desktop, New > Shortcut, and enter the path and the command:

```
"C:\Users\you\BlockDeck\BlockDeck.exe" --next
```

In the shortcut's Properties you can also give it a shortcut key. Hide all already has one: Ctrl+Alt+B.

### Stream Deck, macro keys and launchers

Pick the action that starts a program (in many tools "Open" or "Run"), choose `BlockDeck.exe`, and put the command into the
arguments. If there is only one box, write both there as in the shortcut above. `--toggle`, `--random` and `--rain toggle`
make good keys, because one key does both ways.

### C#

```csharp
using System.Diagnostics;
using System.Text.Json;

var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlockDeck", "status.json");
using var status = JsonDocument.Parse(File.ReadAllText(file));
var exe = status.RootElement.GetProperty("exe").GetString()!;
if (!Path.IsPathFullyQualified(exe) || exe.StartsWith(@"\\") || Path.GetFileName(exe) != "BlockDeck.exe" || !File.Exists(exe)) return 1;

using var p = Process.Start(new ProcessStartInfo(exe, ["--rain", "toggle"]) { UseShellExecute = false })!;
await p.WaitForExitAsync();
return p.ExitCode;
```

### Python

```python
import json, os, subprocess

with open(os.path.join(os.environ["LOCALAPPDATA"], "BlockDeck", "status.json"), encoding="utf-8") as f:
    status = json.load(f)

for look in status["looks"]:
    print("*" if look["id"] == status["current"] else " ", look["name"])

code = subprocess.run([status["exe"], "--next"]).returncode
```

## Trying it without touching your desktop

Set the environment variable `BLOCKDECK_TEST` to an empty folder before you start your program or a command. The status is
then `<that folder>\BlockDeck\status.json`, and the commands only pretend: they update the status, but leave your wallpaper
and windows alone. Use a second copy of the BlockDeck folder for this, because each copy notes its own current look.

Your program has to look in that folder too. You can also put a made-up file there to see how it copes: no looks, a very long
name, a higher `api`, half a file.
