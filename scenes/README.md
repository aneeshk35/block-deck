# How the scenes were made

These are the working scripts behind the looks that were made for BlockDeck. They are here so you can see how it was
done, and borrow from it. They are not a polished tool: they were written for one PC, they are dense, and there is no
single command that rebuilds everything. Nothing here is needed to build or use BlockDeck.

Run everything from this folder (`scenes/`), in Git Bash. Results go to `scenes/looks/<id>/` and `scenes/renders/`.
To try a new layer, copy it over the one in BlockDeck's own `themes/<id>/`.

| Folder | What it does | Needs |
| --- | --- | --- |
| `engine/` | The block worlds: a small path tracer in a web page. `render.py` opens it in a hidden browser and saves the light in separate layers | Python, Chrome or Edge, a good graphics card. Skylands also needs Node (`skylive_pack.cjs`) |
| `blend/` | Everything built in Blender, the black hole and planet maps, and the photo looks | Blender (5.3.1 was used), run through `tools/blender.sh` |
| `tools/` | `bdl.py` writes the layer files (`t0.bdl` to `t7.bdl`). `blender.sh` runs a script in Blender without a window. `gpu.sh` keeps heavy jobs in a queue | |
| `art/` | Draws the app icon | Windows PowerShell |

Which scripts belong to which look:

| Look | Scripts |
| --- | --- |
| Christmas Village, Aurora Village, Lush Cave, Nether Fortress, Sakura Lake, Autumn Castle, Skylands | `engine/`, then `blend/*_glow.py` and `blend/castle_layers.py` for the finishing layers |
| Autumn Gorge, Bamboo Shrine, Birch Rain, Coral Garden, Crystal Cave, Ember Coast, First Light, Giant Woods, Golden Windmill, Harbour Morning, Lavender Hills, Mesa Sunset, Mushroom Hollow, Neon Koi Street, Oasis Temple, Pumpkin Village, River City Dusk, Rooftop Garden, Spring Temple, Void City, Winter Pagoda, Wisteria Canal | `engine/scenes/<id>.js` with its `.json`, and the extra blocks in `engine/more.js`. `render.py <id> span 3840 2458 <samples> <id> fx` saves the picture and the maps for `live/fx.hlsl` |
| Event Horizon | `blend/blackhole_*.py` |
| Orbital Station | `blend/orbit_*.py` |
| Above the Clouds | `blend/cloudsea_*`, start with `cloudsea_all.sh` |
| Neon Rain | `blend/neonrain/` |
| Manhattan Night | `blend/nyc_extract.py`, then `blend/manhattan/` (`geo.py`, `full.sh`) |
| Misty Peaks, Autumn Valley, Stormy Lake, Neon City Rain | `blend/photos_fit.py`, the script with the look's name, `blend/photos_touch.py` |

Not included:

- **The photos.** The four photo looks expect them in `photos/src/`, 3840 pixels wide. [CREDITS.md](../CREDITS.md) links
  to each one. Neon City Rain also used a hand-made crop, `photos/neon-city.jpg`, which isn't here either.
- **The city data.** Manhattan Night reads New York City's 3-D Building Model (the CityGML zip, close to 1 GB) from
  `data/nyc/DA_WISE_GML.zip`.
- **The moving part.** What you see moving is drawn live by `looks/<id>/look.hlsl`, with the helpers in
  `live/kit.hlsl`.

The textures in the block worlds are made by code in `engine/blocks.js`, one pixel at a time. No game files are used.
