// Ikona zástupce na ploše: Kryštofova hlava a ramena z Tobiasova spritu (SR.png) a jeho dýka na zdi sklepa.
// Spuštění z kořene repa: node tools/launcher/make-icon.js  ->  tools/launcher/forgotten-cellar.ico
'use strict';
const fs = require('fs'), path = require('path');
const { Cv, readPng } = require('../art/pixelart.js');
const root = path.join(__dirname, '..', '..');
const src = readPng(path.join(root, 'Assets/Textury/zlodej/SR.png')); // pixel kresby má v souboru 370×370 px
const STEP = 370, hero = (x, y) => src.get(x * STEP + STEP / 2, y * STEP + STEP / 2);

const icon = new Cv(16, 16);
icon.rect(0, 0, 16, 16, '#262626');
for (const [x, y, w] of [[1, 2, 3], [11, 2, 3], [13, 5, 2], [1, 8, 2], [12, 9, 3], [1, 13, 2]]) icon.rect(x, y, w, 1, '#454545'); // spáry zdi jako v podlaze sklepa
for (let y = 0; y < 14; y++) for (let x = 0; x < 10; x++) { const c = hero(x, y); if (c[3] > 128) icon.d.set(c, ((y + 2) * 16 + x + 1) * 4); }
const dagger = readPng(path.join(root, 'Assets/Textury/Cursor.png')); // dýka ze stejného obrázku jako kurzor, ve čtvrtině zakryje roh
for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) { const c = dagger.get(x, y); if (c[3] > 128 && x >= 6 && y <= 12) icon.d.set(c, ((y + 3) * 16 + Math.min(15, x)) * 4); }
for (const [x, y] of [[0, 0], [15, 0], [0, 15], [15, 15]]) icon.clear(x, y);

const sizes = [16, 32, 48, 64, 128, 256];
const images = sizes.map(s => { const z = s / 16, c = new Cv(s, s); for (let y = 0; y < s; y++) for (let x = 0; x < s; x++) c.d.set(icon.get(Math.floor(x / z), Math.floor(y / z)), (y * s + x) * 4); return c.png(); });
const head = Buffer.alloc(6 + 16 * sizes.length);
head.writeUInt16LE(1, 2); head.writeUInt16LE(sizes.length, 4);
let at = head.length;
sizes.forEach((s, i) => { const o = 6 + i * 16; head[o] = s % 256; head[o + 1] = s % 256; head.writeUInt16LE(1, o + 4); head.writeUInt16LE(32, o + 6); head.writeUInt32LE(images[i].length, o + 8); head.writeUInt32LE(at, o + 12); at += images[i].length; });
fs.writeFileSync(path.join(__dirname, 'forgotten-cellar.ico'), Buffer.concat([head, ...images]));
if (process.argv[2]) fs.writeFileSync(process.argv[2], images[5]);
console.log('forgotten-cellar.ico: ' + at + ' B');
