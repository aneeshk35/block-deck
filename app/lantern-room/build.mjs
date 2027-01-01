/** Builds the page into built/, which is what goes into BlockDeck.exe. */
import { build } from 'esbuild';
import { cpSync, readdirSync, rmSync, statSync } from 'node:fs';

rmSync('built', { recursive: true, force: true });
await build({
  entryPoints: { room: 'src/main.ts' }, outdir: 'built', bundle: true, minify: true, format: 'iife', target: 'chrome120',
  loader: { '.woff2': 'file' }, assetNames: '[name]', legalComments: 'eof',
});
cpSync('page.html', 'built/index.html');
for (const f of readdirSync('built')) console.log(`${(statSync(`built/${f}`).size / 1024).toFixed(0).padStart(5)} KB  ${f}`);
