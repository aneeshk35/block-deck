# The Lantern Room widget's page

The 3D room that BlockDeck's Lantern Room widget shows. It comes from **Lantern Room**, a cozy 3D listening room by the same
author (three.js and Electron): the turntable, lamp, sleeve, wood, plaster and lettering are that project's, with smaller
textures and shadows, a camera for each of the three widget shapes, and without its library, player and exports.

- `src`: the source. `src/main.ts` has the messages between the widget and the page.
- `built`: what `npm run build` makes of it. BlockDeck.exe carries these files, so build and commit them together.
- `stills`: pictures of the room for the gallery and for when the room isn't running, made by `npm run stills`.

```
npm ci
npm run build
npm run stills
```

The page plays no sound and uses no network. It draws at most 30 pictures a second, and none when nothing moves. The
widget's side is in `app/GlassWidgets.Windows/Features/Lantern`; `BlockDeck.exe --lantern-test <folder>` tries both together
on the real screen and measures what they cost.

Licences of three.js and the fonts: [CREDITS.md](../../CREDITS.md) and [OFL.txt](OFL.txt).
