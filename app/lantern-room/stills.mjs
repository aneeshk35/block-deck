/**
 * Draws the pictures the widget shows while the room itself isn't running, from the real room, into stills/: one of each
 * shape with a song of Lantern Room's own, and one without music. `node stills.mjs folder` writes big PNGs there instead.
 */
import { readFileSync, writeFileSync } from 'node:fs';
import { open, wait } from './cdp.mjs';

const folder = process.argv[2], only = process.argv[3]?.split(',');
const shapes = { small: [164, 164], medium: [358, 164], large: [358, 358] };
const cover = `data:image/jpeg;base64,${readFileSync('stills/cover.jpg').toString('base64')}`;
const song = { key: 'still', title: 'Kettle Weather', artist: 'The Quiet Cartographers', album: 'Olive Hours', cover, duration: 48, position: 6.4, playing: true };
const words = '[00:01.80]there\'s a slow rain on the window\n[00:05.00]and the kettle\'s almost warm\n[00:08.10]leave your coat across the chair';

for (const [shape, [width, height]] of Object.entries(shapes)) for (const kind of ['song', 'empty', 'title']) {
  if (only && !only.includes(shape) && !only.includes(kind) || (kind === 'title' && !folder)) continue;
  const page = await open({ width, height });
  try {
    await page.go();
    await page.send({ type: 'look', shape });
    if (kind === 'empty') await page.send({ type: 'song', song: null });
    else {
      await page.send({ type: 'song', song: { ...song, playing: false } });
      if (kind === 'song') await page.send({ type: 'lyrics', key: 'still', text: words });
    }
    await page.said('drawn');
    if (kind === 'song') { await page.send({ type: 'song', song }); await wait(900); await page.send({ type: 'song', song: { ...song, position: 6.9, playing: false } }); await wait(40); }
    await wait(kind === 'song' ? 300 : 900);
    const png = await page.shot();
    if (folder) writeFileSync(`${folder}/${shape}-${kind}.png`, png);
    else writeFileSync(`stills/${shape}-${kind}.jpg`, await page.run(`(async () => { const i = new Image(); i.src = 'data:image/png;base64,${png.toString('base64')}'; await i.decode(); const c = document.createElement('canvas'); c.width = i.width; c.height = i.height; const g = c.getContext('2d'); g.fillStyle = '#4a2c1a'; g.fillRect(0, 0, c.width, c.height); g.drawImage(i, 0, 0); return c.toDataURL('image/jpeg', .86).split(',')[1]; })()`), 'base64');
    if (page.logs.length) console.log(shape, kind, page.logs.join('\n'));
  } finally { await page.close(); }
}
