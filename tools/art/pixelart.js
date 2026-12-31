// Generátor placeholder pixel artu pro MVP (The Forgotten Cellar).
// Spuštění z kořene repa:  node tools/art/pixelart.js
// Výstup: PNG do Assets/Textury/... (názvy a složky podle docs/art-brief.md), tools/art/manifest.json
// a kontaktní listy v tools/art/preview/. Existující PNG, která generátor nevytvořil, se NIKDY nepřepisují.
// Finální grafiku kreslí Tobias nebo Astra: přepsáním PNG zůstane .meta (GUID), reference v assetech přežijí.
'use strict';
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');

const ROOT = path.resolve(__dirname, '..', '..');
const MANIFEST = path.join(__dirname, 'manifest.json');

// ---------- PNG ----------
const crcTable = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
function crc32(buf) { let c = 0xffffffff; for (const b of buf) c = crcTable[(c ^ b) & 0xff] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; }
function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type), data]);
  const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}
function encodePng(w, h, rgba) {
  const raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.from(rgba.buffer, y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); }
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}

// ---------- Paleta (z Krysa.png, Pavouk.png, Truhla, tileset) ----------
const P = {
  k: '#000000', K: '#141414', g: '#302B2B', f: '#343030', G: '#4C4343', w: '#A09E9E', W: '#C0C0C0', r: '#FF0000',
  p: '#C32B5D', P: '#922348', b: '#904111', n: '#843C10', B: '#552609', y: '#E8C23A', Y: '#B08A1E',
  e: '#5C8A2E', E: '#2E4A1A', s: '#E0A672', S: '#B97F4D', h: '#8A5A2B', c: '#E8DDB0', C: '#C9B27A', o: '#C25A1E',
  m: '#7A1E2E', M: '#B83A4A', t: '#6B4A2B', T: '#4A3A22', u: '#5A5E66', U: '#3A3E46', d: '#292929', D: '#242424', L: '#464646',
  a: '#6B5A4A', A: '#4F4236', z: '#8FB8D8',
  // The Elven Crypts: kosti, elfí kov a látka, zlato, duch, sliz
  1: '#DDE7D8', 2: '#9DB3A0', 3: '#D9B84A', 4: '#D8D0B8', 5: '#A89F86', 6: '#6E6754', 7: '#CFE6EA', 8: '#8FB4BD', 9: '#7DB554', 0: '#4C7A34',
  q: '#2B2626', i: '#3A4636', I: '#27301F', j: '#566652', v: '#3E352E', V: '#26201C', O: '#3B4430', N: '#2A3222', Z: '#66705A',
};
function rgba(hex, alpha) {
  const h = P[hex] || hex;
  return [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16), alpha === undefined ? 255 : alpha];
}

class Cv {
  constructor(w, h) { this.w = w; this.h = h; this.d = new Uint8Array(w * h * 4); }
  get(x, y) { if (x < 0 || y < 0 || x >= this.w || y >= this.h) return [0, 0, 0, 0]; const i = (y * this.w + x) * 4; return [this.d[i], this.d[i + 1], this.d[i + 2], this.d[i + 3]]; }
  px(x, y, c, a) { x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= this.w || y >= this.h) return this; const v = rgba(c, a); const i = (y * this.w + x) * 4; this.d.set(v, i); return this; }
  clear(x, y) { if (x < 0 || y < 0 || x >= this.w || y >= this.h) return this; this.d.fill(0, (y * this.w + x) * 4, (y * this.w + x) * 4 + 4); return this; }
  rect(x, y, w, h, c, a) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) this.px(x + i, y + j, c, a); return this; }
  ellipse(cx, cy, rx, ry, c, a) {
    for (let y = Math.floor(cy - ry - 1); y <= Math.ceil(cy + ry + 1); y++)
      for (let x = Math.floor(cx - rx - 1); x <= Math.ceil(cx + rx + 1); x++) {
        const dx = (x - cx) / (rx + 0.35), dy = (y - cy) / (ry + 0.35);
        if (dx * dx + dy * dy <= 1) this.px(x, y, c, a);
      }
    return this;
  }
  ring(cx, cy, rx, ry, t, c, a) {
    for (let y = Math.floor(cy - ry - 1); y <= Math.ceil(cy + ry + 1); y++)
      for (let x = Math.floor(cx - rx - 1); x <= Math.ceil(cx + rx + 1); x++) {
        const dx = (x - cx) / (rx + 0.35), dy = (y - cy) / (ry + 0.35);
        const dx2 = (x - cx) / Math.max(0.3, rx - t + 0.35), dy2 = (y - cy) / Math.max(0.3, ry - t + 0.35);
        if (dx * dx + dy * dy <= 1 && dx2 * dx2 + dy2 * dy2 > 1) this.px(x, y, c, a);
      }
    return this;
  }
  line(x0, y0, x1, y1, c, th, a) {
    th = th || 1; x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1);
    const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1; let err = dx + dy;
    for (;;) {
      this.rect(x0 - Math.floor((th - 1) / 2), y0 - Math.floor((th - 1) / 2), th, th, c, a);
      if (x0 === x1 && y0 === y1) break; const e2 = 2 * err; if (e2 >= dy) { err += dy; x0 += sx; } if (e2 <= dx) { err += dx; y0 += sy; }
    }
    return this;
  }
  poly(pts, c, a) {
    let minX = 1e9, maxX = -1e9, minY = 1e9, maxY = -1e9;
    for (const [x, y] of pts) { minX = Math.min(minX, x); maxX = Math.max(maxX, x); minY = Math.min(minY, y); maxY = Math.max(maxY, y); }
    for (let y = Math.floor(minY); y <= Math.ceil(maxY); y++) for (let x = Math.floor(minX); x <= Math.ceil(maxX); x++) {
      let inside = false;
      for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
        const [xi, yi] = pts[i], [xj, yj] = pts[j];
        if ((yi > y + 0.5) !== (yj > y + 0.5) && x + 0.5 < ((xj - xi) * (y + 0.5 - yi)) / (yj - yi) + xi) inside = !inside;
      }
      if (inside) this.px(x, y, c, a);
    }
    return this;
  }
  outline(c) {
    const add = [];
    for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) {
      if (this.get(x, y)[3] > 0) continue;
      if (this.get(x - 1, y)[3] > 0 || this.get(x + 1, y)[3] > 0 || this.get(x, y - 1)[3] > 0 || this.get(x, y + 1)[3] > 0) add.push([x, y]);
    }
    for (const [x, y] of add) this.px(x, y, c);
    return this;
  }
  /** Zrcadlí levou polovinu do pravé (obrys pak dělej až po zrcadlení). */
  mirror() {
    for (let y = 0; y < this.h; y++) for (let x = 0; x < Math.floor(this.w / 2); x++) {
      const v = this.get(x, y); if (v[3] > 0) this.d.set(v, (y * this.w + (this.w - 1 - x)) * 4);
    }
    return this;
  }
  /** Vloží jiné plátno na pozici. */
  blit(o, ox, oy) {
    for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const v = o.get(x, y); if (v[3] > 0 && x + ox >= 0 && y + oy >= 0 && x + ox < this.w && y + oy < this.h) this.d.set(v, ((y + oy) * this.w + x + ox) * 4); }
    return this;
  }
  copy() { const c = new Cv(this.w, this.h); c.d.set(this.d); return c; }
  shifted(dx, dy) { const c = new Cv(this.w, this.h); c.blit(this, dx, dy); return c; }
  /** Překreslí barvy: map {z:do}, klíč a hodnota jsou hex. */
  png() { return encodePng(this.w, this.h, this.d); }
}
function strip(frames) { const w = frames[0].w, h = frames[0].h; const c = new Cv(w * frames.length, h); frames.forEach((f, i) => c.blit(f, i * w, 0)); return c; }
let seed = 12345; function rnd() { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; }
function setSeed(s) { seed = s >>> 0; }

const out = {}; // relativní cesta -> Cv
function add(rel, cv) { out[rel] = cv; }
const ENEMY = 'Assets/Textury/Nepřátelé/', ITEMS = 'Assets/Textury/Items/', DNG = 'Assets/Textury/Dungeon/', VIL = 'Assets/Textury/Village/', UI = 'Assets/Textury/UI/', MVP = 'Assets/Textury/MVP/';

// ---------- Nepřátelé (15x15, pohled shora, hlava dolů jako Krysa.png / Pavouk.png) ----------
// Tmavá tlumená paleta jako Tobiasovy sprity: téměř černá těla, 1px černý obrys, drobné barevné akcenty.
// Pomocník: sprite z textové mapy. '.' = průhledné, ostatní znaky = klíče do palety P.
// mirror = true: řádky mají 8 znaků (levá polovina včetně středového sloupce), pravá se zrcadlí.
function mapCv(rows, mirror) {
  const c = new Cv(15, 15);
  rows.forEach((row, y) => {
    for (let x = 0; x < row.length; x++) {
      const ch = row[x]; if (ch === '.') continue;
      c.px(x, y, ch); if (mirror) c.px(14 - x, y, ch);
    }
  });
  return c;
}

// Netopýr shora: malé tělo, hlava dole s ouškami a červenýma očima, křídla roztažená do stran.
// up = false: křídla široce rozpažená, up = true: křídla zdvižená (užší, špičky vzhůru).
function bat(up) {
  const rows = up ? [
    '........',
    '..G.....',
    '..GG....',
    '.GGGG...',
    '.GGGGGgg',
    '..GGGGgg',
    '..GGGGgg',
    '...GGGgg',
    '....Gggg',
    '.....Ggg',
    '.....ggg',
    '......gg',
    '........',
  ] : [
    '........',
    '........',
    'G.......',
    'GGG.....',
    'GGGGG.gg',
    'GGGGGGgg',
    '.GGGGGgg',
    '.G.GGGgg',
    '.....Ggg',
    '.....Ggg',
    '.....ggg',
    '......gg',
    '........',
  ];
  const c = mapCv(rows, true);
  c.px(6, 10, 'r').px(8, 10, 'r'); // oči
  c.px(7, 6, 'q'); // tmavší skvrna na zádech
  c.px(7, 12, 'P'); // čumáček
  return c.outline('k');
}
add(ENEMY + 'Bat.png', bat(false));
add(ENEMY + 'Bat_Move.png', strip([bat(false), bat(true)]));

// Had shora, stočený do S, hlava dole. Tlumená zelenošedá, tmavé pruhy na hřbetě, rozdvojený jazyk.
add(ENEMY + 'Snake.png', (() => {
  const c = new Cv(15, 15);
  // trup po cestě S (ocas vpravo nahoře -> hlava dole), ocas je tenčí
  const path = [[12, 1, 1], [9, 2, 2], [5, 2, 3], [3, 4, 3], [5, 6, 3], [10, 7, 3], [12, 9, 3], [9, 11, 3]];
  for (let i = 0; i < path.length - 1; i++) {
    const [x0, y0, t0] = path[i], [x1, y1] = path[i + 1];
    c.line(x0, y0, x1, y1, 'i', t0);
  }
  c.rect(6, 10, 4, 3, 'i'); c.px(6, 13, 'i').px(7, 13, 'i').px(8, 13, 'i'); // hlava
  // hřbetní vzor: tmavé proužky přes trup
  [[8, 2], [5, 2], [3, 4], [5, 6], [8, 7], [11, 8], [12, 9]].forEach(([x, y]) => c.px(x, y, 'I'));
  [[6, 3], [4, 5], [7, 6]].forEach(([x, y]) => c.px(x, y, 'j'));
  c.px(6, 12, 'r').px(8, 12, 'r'); // oči
  c.px(7, 14, 'P'); // jazyk
  return c.outline('k');
})());

// Sklepní pes shora: zavalitý, tmavá šedohnědá, hlava dole s klopenýma ušima a vyceněnými tesáky.
// stunned = true: stejná silueta, oči jako X, vyplazený jazyk a hvězdičky u hlavy.
function dog(stunned) {
  const c = mapCv([
    '.......A',
    '.......A',
    '.....vvv',
    '...AAvvv',
    '...AAvAv',
    '.....vvv',
    '.....vAv',
    '...AAvvv',
    '...AAvvv',
    '..VVvvvv',
    '..VVvvvv',
    '..Vvvvvv',
    '.....aaa',
    '......aa',
  ], true);
  if (stunned) {
    // oči jako X (světlé), vyplazený jazyk
    [[3, 9], [5, 9], [4, 10], [3, 11], [5, 11]].forEach(([x, y]) => { c.px(x, y, 'w'); c.px(14 - x, y, 'w'); });
    c.px(7, 13, 'p').px(7, 14, 'P');
    c.px(1, 8, 'y').px(13, 8, 'y').px(7, 8, 'y'); // hvězdičky
  } else {
    c.px(5, 10, 'r').px(9, 10, 'r'); // rudé oči
    c.px(6, 13, 'W').px(8, 13, 'W'); // tesáky
  }
  c.px(7, 12, 'k'); // nos
  return c.outline('k');
}
add(ENEMY + 'Dog.png', dog(false));
add(ENEMY + 'Dog_Stunned.png', dog(true));
add(ENEMY + 'TelegraphMark.png', (() => { const c = new Cv(7, 15); c.rect(2, 0, 3, 9, 'r'); c.rect(2, 11, 3, 3, 'r'); return c.outline('k'); })());

// Obří ropucha shora: široká a zavalitá, tmavě olivová, bledší skvrny, vypouklé oči u hlavy (dole).
add(ENEMY + 'Toad.png', (() => {
  const c = new Cv(15, 15);
  c.ellipse(7, 7, 5, 4, 'O'); c.ellipse(7, 11, 3, 2, 'O'); // trup a hlava
  c.ellipse(2, 4, 2, 3, 'N'); c.rect(0, 6, 3, 2, 'N'); // zadní noha (stehno a chodidlo)
  c.ellipse(3, 10, 1, 1, 'N'); // přední noha
  c.ellipse(4, 9, 1, 1, 'O'); // vypouklé oko
  c.mirror();
  [[5, 3], [9, 4], [6, 6], [8, 6], [10, 7]].forEach(([x, y]) => c.px(x, y, 'Z')); // bledší skvrny
  [[7, 4], [4, 6], [10, 5], [7, 8]].forEach(([x, y]) => c.px(x, y, 'N')); // tmavé skvrny
  c.px(4, 9, 'Y').px(10, 9, 'Y'); c.px(4, 10, 'k').px(10, 10, 'k'); // oči (žlutavé, černá zornice)
  for (let x = 5; x <= 9; x++) c.px(x, 12, 'k'); // tlama
  return c.outline('k');
})());
add(ENEMY + 'Toad_Tongue.png', (() => { const c = new Cv(15, 5); c.rect(0, 1, 11, 3, 'p'); c.ellipse(12, 2, 2, 2, 'p'); c.px(12, 2, 'P'); return c.outline('k'); })());

function boss(f) {
  const c = new Cv(48, 48);
  const o = f ? 2 : 0;
  const legs = [[18, 18, 6, 4 + o, 2, 14 + o], [18, 22, 3, 18, 4, 28 - o], [19, 26, 4, 32 + o, 6, 44], [20, 30, 8, 40 - o, 10, 47]];
  for (const [x0, y0, x1, y1, x2, y2] of legs) { c.line(x0, y0, x1, y1, 'G', 2); c.line(x1, y1, x2, y2, 'G', 2); }
  c.mirror();
  c.ellipse(24, 31, 12, 14, 'g'); c.ellipse(24, 13, 8, 7, 'g');
  // vajíčka na zádech
  [[19, 36], [24, 39], [29, 36], [21, 31], [27, 31]].forEach(([x, y]) => { c.ellipse(x, y, 2, 2, 'c'); c.px(x - 1, y - 1, 'W'); c.px(x + 1, y + 1, 'C'); });
  c.px(23, 22, 'r').px(24, 22, 'r').px(25, 22, 'r').px(24, 23, 'r').px(24, 24, 'r').px(23, 25, 'r').px(25, 25, 'r');
  [[19, 11], [22, 9], [26, 9], [29, 11], [21, 13], [27, 13]].forEach(([x, y]) => { c.rect(x, y, 2, 2, 'r'); });
  c.rect(21, 19, 2, 3, 'W').rect(26, 19, 2, 3, 'W');
  return c.outline('k');
}
add(ENEMY + 'MotherOfSpiders.png', boss(0));
add(ENEMY + 'MotherOfSpiders_Move.png', strip([boss(0), boss(1)]));

add(ENEMY + 'Spiderling.png', (() => {
  const c = new Cv(9, 9);
  c.line(1, 1, 3, 3, 'G').line(7, 1, 5, 3, 'G').line(0, 4, 3, 4, 'G').line(8, 4, 5, 4, 'G').line(1, 7, 3, 5, 'G').line(7, 7, 5, 5, 'G');
  c.ellipse(4, 4, 2, 2, 'g').px(3, 5, 'r').px(5, 5, 'r');
  return c;
})());
function egg(crack) {
  const c = new Cv(11, 11); c.ellipse(5, 5, 4, 4, 'c'); c.px(3, 3, 'W').px(4, 3, 'W'); c.px(7, 7, 'C').px(6, 8, 'C').px(7, 6, 'C');
  if (crack) { [[5, 1], [4, 2], [5, 3], [4, 4], [5, 5], [6, 6]].forEach(([x, y]) => c.px(x, y, 'k')); c.px(6, 5, 'r'); }
  return c.outline('k');
}
add(ENEMY + 'SpiderEgg.png', egg(false));
add(ENEMY + 'SpiderEgg_Cracking.png', egg(true));
add(ENEMY + 'WebProjectile.png', (() => { const c = new Cv(7, 7); c.ellipse(3, 3, 2, 2, 'W'); c.line(0, 3, 6, 3, 'w').line(3, 0, 3, 6, 'w').line(1, 1, 5, 5, 'w').line(5, 1, 1, 5, 'w'); c.px(3, 3, 'W'); return c; })());
add(ENEMY + 'WebZone.png', (() => {
  const c = new Cv(30, 30); const col = '#D0D0D0', a = 150;
  for (let i = 0; i < 8; i++) { const ang = (i * Math.PI) / 4; c.line(14.5, 14.5, 14.5 + Math.cos(ang) * 14, 14.5 + Math.sin(ang) * 14, col, 1, a); }
  for (const r of [5, 9, 13]) c.ring(14.5, 14.5, r, r, 1, col, a);
  return c;
})());
// 2. snímek pohybu pro existující sprity (originály se nemění)
function readPng(file) { // minimální dekodér jen pro 8bit RGBA/RGB bez prokládání (potřebné pro Krysa.png/Pavouk.png)
  const b = fs.readFileSync(file); let pos = 8; let w = 0, h = 0, ct = 6; const idat = [];
  while (pos < b.length) { const len = b.readUInt32BE(pos); const type = b.toString('ascii', pos + 4, pos + 8); const data = b.subarray(pos + 8, pos + 8 + len);
    if (type === 'IHDR') { w = data.readUInt32BE(0); h = data.readUInt32BE(4); ct = data[9]; if (data[8] !== 8) throw new Error('bit depth'); } if (type === 'IDAT') idat.push(data); pos += 12 + len; }
  const bpp = ct === 6 ? 4 : ct === 2 ? 3 : (() => { throw new Error('colortype ' + ct); })();
  const raw = zlib.inflateSync(Buffer.concat(idat)); const stride = w * bpp; const img = Buffer.alloc(stride * h);
  for (let y = 0; y < h; y++) { const f = raw[y * (stride + 1)]; for (let x = 0; x < stride; x++) { const v = raw[y * (stride + 1) + 1 + x]; const a = x >= bpp ? img[y * stride + x - bpp] : 0; const up = y ? img[(y - 1) * stride + x] : 0; const ul = y && x >= bpp ? img[(y - 1) * stride + x - bpp] : 0;
    let r; if (f === 0) r = v; else if (f === 1) r = v + a; else if (f === 2) r = v + up; else if (f === 3) r = v + ((a + up) >> 1); else { const p = a + up - ul, pa = Math.abs(p - a), pb = Math.abs(p - up), pc = Math.abs(p - ul); r = v + (pa <= pb && pa <= pc ? a : pb <= pc ? up : ul); } img[y * stride + x] = r & 255; } }
  const c = new Cv(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * stride + x * bpp; c.d.set([img[i], img[i + 1], img[i + 2], bpp === 4 ? img[i + 3] : 255], (y * w + x) * 4); }
  return c;
}
for (const [n, f] of [['Krysa', 'Krysa.png'], ['Pavouk', 'Pavouk.png']]) {
  const src = path.join(ROOT, ENEMY, f);
  if (fs.existsSync(src)) { const a = readPng(src); add(ENEMY + n + '_Move.png', strip([a, a.shifted(0, 1)])); }
}

// ---------- Předměty (plátno 15x15) ----------
// Měřítko podle Tobiasových předmětů: CapOfStealth má 7x5 px, PantsOfStealth 7x8, HealingPotion 7x11, Dagger 4x9. Hra je kreslí
// 1:1 s rámem inventáře, takže výbava musí sedět na siluety v Hrac_INV.png (hlava 7x5, tělo 11x8 i s rukávy, nohy 7x8).
// Řádky mapy mají 15 znaků, tečka je průhledná; kresba je uprostřed plátna a dostane černý obrys.
function item(top, rows) {
  const c = new Cv(15, 15);
  rows.forEach((row, y) => { if (row.length !== 15) throw new Error('řádek nemá 15 znaků: ' + row); for (let x = 0; x < 15; x++) if (row[x] !== '.') c.px(x, top + y, row[x]); });
  return c.outline('k');
}
add(ITEMS + 'LeatherCap.png', item(5, [
  '......hhh......',
  '.....hhttt.....',
  '....ttttttt....',
  '....TTTTTTT....',
  '....T.....T....',
]));
add(ITEMS + 'PatchedVest.png', item(3, [
  '....tt...tt....',
  '...tttt.tttt...',
  '...ttttTtttt...',
  '....tttTttt....',
  '....tttThht....',
  '....tttThht....',
  '....tttTttt....',
  '....TTTTTTT....',
]));
add(ITEMS + 'PatchedTrousers.png', item(4, [
  '....uuuuuuu....',
  '....UUUUUUU....',
  '....uuu.uuu....',
  '....uhh.uuu....',
  '....uhh.uuu....',
  '....uuu.uuu....',
  '....uuu.uuu....',
  '....UUU.UUU....',
]));
add(ITEMS + 'HandAxe.png', item(2, [
  '.......WWb.....',
  '......WWWb.....',
  '.....wWWWb.....',
  '.....wWWWb.....',
  '......WWWb.....',
  '.......wwb.....',
  '.........b.....',
  '.........b.....',
  '.........b.....',
  '.........n.....',
  '.........n.....',
]));
add(ITEMS + 'Bread.png', item(5, [
  '.....nnnnn.....',
  '....nCnCnCn....',
  '...nCnCnCnCn...',
  '...nnnnnnnnn...',
  '....BBBBBBB....',
]));
add(ITEMS + 'Rusk.png', item(5, [
  '...CCCCCCCCC...',
  '...CcncccncC...',
  '...CccccnccC...',
  '...CcnccccnC...',
  '...BBBBBBBBB...',
]));
add(ITEMS + 'RawMeat.png', item(5, [
  '....MMMM.......',
  '...McccMM..cc..',
  '...MmmmMMccc...',
  '...McccMM..cc..',
  '....MMMM.......',
]));
add(ITEMS + 'Coin.png', (() => { const c = new Cv(7, 7); c.ellipse(3, 3, 2, 2, 'y'); c.px(2, 2, 'c'); c.px(3, 2, 'Y').px(3, 3, 'Y').px(3, 4, 'Y'); return c.outline('k'); })());

// ---------- UI a ikony ----------
add(UI + 'Skill_Melee.png', (() => { const c = new Cv(15, 15); c.line(2, 2, 11, 11, 'W', 2); c.line(12, 2, 3, 11, 'W', 2); c.line(10, 12, 13, 13, 'b', 2); c.line(1, 13, 4, 12, 'b', 2); c.px(12, 12, 'B'); return c.outline('k'); })());
add(UI + 'Skill_Defense.png', (() => { const c = new Cv(15, 15); c.poly([[2, 2], [12, 2], [12, 8], [7, 13], [2, 8]], 'w'); c.rect(6, 3, 2, 9, 'W'); c.rect(3, 5, 9, 2, 'W'); c.line(2, 2, 2, 8, 'G'); return c.outline('k'); })());
add(UI + 'Skill_Walking.png', (() => { const c = new Cv(15, 15); c.rect(4, 2, 5, 7, 't').rect(4, 2, 5, 2, 'h').rect(4, 8, 8, 3, 't').rect(9, 8, 3, 1, 'h').rect(3, 11, 10, 2, 'B'); c.px(5, 5, 'c').px(7, 5, 'c').px(6, 6, 'c').px(5, 7, 'c').px(7, 7, 'c'); return c.outline('k'); })());
add(UI + 'Skill_Looting.png', (() => { const c = new Cv(15, 15); c.ellipse(7, 9, 5, 4, 'h').rect(5, 3, 5, 2, 't').rect(4, 2, 2, 1, 'h').rect(9, 2, 2, 1, 'h').rect(5, 5, 5, 1, 'c'); c.rect(6, 7, 3, 5, 'y').px(6, 7, 'h').px(8, 7, 'h').px(6, 11, 'h').px(8, 11, 'h').px(7, 9, 'Y'); return c.outline('k'); })());
add(UI + 'Status_Poison.png', (() => { const c = new Cv(9, 9); c.poly([[4, 0], [7, 5], [6, 8], [2, 8], [1, 5]], 'e'); c.px(3, 5, 'c').px(3, 4, 'c'); return c.outline('k'); })());
add(UI + 'Status_Slow.png', (() => { const c = new Cv(9, 9); c.line(4, 0, 4, 8, 'W').line(0, 4, 8, 4, 'W').line(1, 1, 7, 7, 'W').line(7, 1, 1, 7, 'W').ring(4, 4, 2, 2, 1, 'W'); return c; })());
add(UI + 'HungerIcon.png', (() => { const c = new Cv(9, 9); c.ellipse(5, 3, 3, 3, 'b'); c.line(3, 5, 1, 7, 'c', 2); c.px(1, 8, 'c').px(0, 7, 'c'); c.px(5, 2, 'o'); return c.outline('k'); })());
add(UI + 'Hunger.png', (() => { const c = new Cv(52, 6); c.rect(0, 0, 52, 6, 'k'); c.rect(1, 1, 50, 4, 'g'); c.rect(1, 1, 50, 4, 'o'); c.rect(1, 1, 50, 1, 'y'); return c; })());
add(UI + 'ShopPanel.png', (() => { const c = new Cv(129, 100); c.rect(0, 0, 129, 100, 'k'); c.rect(1, 1, 127, 98, 'd'); for (let x = 4; x < 125; x += 18) for (let y = 14; y < 90; y += 18) { c.rect(x, y, 16, 16, 'k'); c.rect(x + 1, y + 1, 14, 14, 'f'); } c.rect(2, 2, 125, 8, 'L'); return c; })());

// Tutoriál: myš se zvýrazněným levým tlačítkem a s kolečkem, prsten z příběhu (po smrti táhne hráče domů).
function mouse(rows) { const c = new Cv(11, 13); rows.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') c.px(x, y, ch); })); return c; }
add(UI + 'MouseLeft.png', mouse([
  '...kkkkk...', '..kookCCk..', '.koookCCCk.', '.koookCCCk.', '.kbbbkCCCk.', '.kkkkkkkkk.', '.kCCCCCCCk.',
  '.kCCCCCCCk.', '.kCCCCCCCk.', '.kCCCCCCCk.', '.kcCCCCCck.', '..kcccCCk..', '...kkkkk...',
]));
add(UI + 'MouseWheel.png', mouse([
  '...kkkkk...', '..kCkokCk..', '.kCCkokCCk.', '.kCCkokCCk.', '.kCCkbkCCk.', '.kkkkkkkkk.', '.kCCCCCCCk.',
  '.kCCCCCCCk.', '.kCCCCCCCk.', '.kCCCCCCCk.', '.kcCCCCCck.', '..kcccCCk..', '...kkkkk...',
]));
add(UI + 'Ring.png', (() => { const c = new Cv(13, 13); c.ring(6, 7, 4, 4, 2, 'y'); c.px(3, 5, 'Y').px(2, 7, 'Y').px(3, 9, 'Y').rect(5, 2, 3, 2, '#6FB7D6').px(5, 2, '#C9EAF5'); return c.outline('k'); })());
// Kurzor pro hru: Tobiasova dýka z menu (Cursor.png) dvakrát zvětšená a zrcadlená, aby hrot mířil doleva nahoru jako běžná šipka.
add(UI + 'CursorGame.png', (() => { const src = readPng(path.join(ROOT, 'Assets/Textury/Cursor.png')), c = new Cv(32, 32); for (let y = 0; y < 32; y++) for (let x = 0; x < 32; x++) c.d.set(src.get(15 - (x >> 1), y >> 1), (y * 32 + x) * 4); return c; })());

// ---------- Efekty (hráč je Tobiasův zloděj v Assets/Textury/zlodej, ne placeholder) ----------
add(MVP + 'Slash.png', (() => { const c = new Cv(15, 15); c.ring(7, 7, 7, 7, 2, 'W', 220); for (let y = 0; y < 15; y++) for (let x = 0; x < 15; x++) if (y < 7) c.clear(x, y); return c; })());
// Šipka nad schody: bílá, hra ji obarví (dolů oranžová, nahoru zelená) a pro cestu nahoru převrátí.
add(MVP + 'ExitArrow.png', (() => { const c = new Cv(11, 11); c.rect(4, 1, 3, 4, '#FFFFFF'); for (let i = 0; i < 5; i++) c.rect(1 + i, 5 + i, 9 - 2 * i, 1, '#FFFFFF'); c.rect(6, 1, 1, 4, '#C8C8C8'); for (let i = 0; i < 4; i++) c.px(9 - i, 5 + i, '#C8C8C8'); return c.outline('k'); })());
add(MVP + 'Pixel.png', (() => { const c = new Cv(4, 4); c.rect(0, 0, 4, 4, '#FFFFFF'); return c; })());

// ---------- Dungeon ----------
setSeed(7);
function well(stoneA, stoneB, water) { const c = new Cv(30, 30); c.ellipse(15, 18, 13, 9, stoneB); c.ellipse(15, 15, 13, 9, stoneA); c.ellipse(15, 15, 9, 6, 'K'); c.ellipse(15, 15, 8, 5, water); for (let a = 0; a < 16; a++) { const ang = (a * Math.PI) / 8; c.px(15 + Math.cos(ang) * 11, 15 + Math.sin(ang) * 7.5, stoneB); } c.rect(6, 4, 2, 10, 'b').rect(22, 4, 2, 10, 'b'); c.rect(5, 3, 20, 2, 'n'); c.line(15, 5, 15, 12, 'w'); c.rect(14, 12, 3, 3, 'b'); return c.outline('k'); }
add(DNG + 'DungeonWell.png', well('#7D766F', '#544F4B', '#2C5570')); // stejný kámen jako bloky, voda světlejší: tmavá studna vypadala jako díra
add(VIL + 'VillageWell.png', well('#8A7E6A', '#5E5444', '#2A4A66'));
// Vstup do sklepa: kamenný rám, schody mizící do tmy a dvě otevřená křídla poklopu.
add(VIL + 'CellarEntrance.png', (() => {
  const c = new Cv(30, 30);
  c.rect(4, 5, 22, 23, '#5E5444').rect(4, 5, 22, 1, '#8A7E6A').rect(4, 26, 22, 2, '#8A7E6A');
  for (let x = 8; x < 26; x += 6) c.rect(x, 5, 1, 2, '#4A4236').rect(x - 2, 26, 1, 2, '#6B6152');
  c.rect(7, 8, 16, 18, '#0A0705');
  [['#1C1713', '#2A231D'], ['#332C25', '#453C32'], ['#52483B', '#6A5E4D'], ['#73674F', '#8F8265']].forEach(([step, lip], i) => c.rect(7, 10 + i * 4, 16, 4, step).rect(7, 10 + i * 4, 16, 1, lip));
  for (const [x, dark] of [[0, 3], [26, 0]]) { // křídla
    c.rect(x, 7, 4, 20, 't').rect(x + dark, 7, 1, 20, 'T').rect(x, 12, 4, 1, 'T').rect(x, 21, 4, 1, 'T');
    c.px(x + (dark ? 1 : 2), 16, 'Y').px(x + (dark ? 1 : 2), 17, 'Y');
  }
  return c.outline('k');
})());
for (let i = 1; i <= 3; i++) {
  add(DNG + (i === 1 ? 'Rubble.png' : 'Rubble_' + i + '.png'), (() => { setSeed(100 + i); const c = new Cv(15, 15); for (let k = 0; k < 6 + i; k++) { const x = 3 + Math.floor(rnd() * 9), y = 5 + Math.floor(rnd() * 7); c.ellipse(x, y, 1 + Math.floor(rnd() * 2) + 0.5, 1.5, rnd() < 0.5 ? 'G' : 'w'); c.px(x - 1, y - 1, 'W'); } return c.outline('k'); })());
}

// Kamenný blok: překážky v místnostech (sloupy, příčky). Černá dlaždice z tilemapy znamená „tady nic není“, takže
// uprostřed místnosti vypadala jako díra. Blok má světlou horní plochu, tmavší čelní stěnu a obrys, čte se jako věc na podlaze.
// List 4x4 dlaždic po 15 px. Sloupec: 0 levý kraj, 1 střed, 2 pravý kraj, 3 šířka jedné dlaždice.
// Řádek: 0 horní kraj, 1 střed, 2 dolní kraj (s čelní stěnou), 3 výška jedné dlaždice (s čelní stěnou).
function stoneBlock(col, row) {
  const c = new Cv(15, 15);
  const n = row === 1 || row === 2, s = row === 0 || row === 1, w = col === 1 || col === 2, e = col === 0 || col === 1;
  // shora je vidět hlavice, u spodního kraje pod ní užší dřík a patka, takže i jedna dlaždice vypadá jako sloup, který něco nese
  const topEnd = s ? 15 : 5;
  c.rect(0, 0, 15, topEnd, '#69635D');
  setSeed(900 + row * 4 + col);
  for (let i = 0; i < 14; i++) c.px(Math.floor(rnd() * 15), Math.floor(rnd() * topEnd), rnd() < 0.6 ? '#5F5A54' : '#746E67');
  if (n || s) { // osazení: linka 2 px od volného kraje větší desky
    const x0 = w ? 0 : 3, x1 = e ? 15 : 12, y1 = s ? 15 : 3;
    if (!n) c.rect(x0, 2, x1 - x0, 1, '#4F4A46');
    if (!w) c.rect(2, n ? 0 : 2, 1, y1 - (n ? 0 : 2), '#4F4A46');
    if (!e) c.rect(12, n ? 0 : 2, 1, y1 - (n ? 0 : 2), '#4F4A46');
  }
  if (!n) c.rect(0, 1, 15, 1, '#8A827A');
  if (!w) c.rect(1, n ? 0 : 1, 1, topEnd - (n ? 0 : 1), '#827B74');
  if (!e) c.rect(13, n ? 0 : 1, 1, topEnd - (n ? 0 : 1), '#57524D');
  if (n) c.rect(0, 0, 15, 1, '#57524D'); // spára k sousednímu bloku
  if (w) c.rect(0, 0, 1, topEnd, '#57524D');
  if (!n) c.rect(0, 0, 15, 1, 'k');
  if (!w) c.rect(0, 0, 1, topEnd, 'k');
  if (!e) c.rect(14, 0, 1, topEnd, 'k');
  if (s) return c;
  const l = w ? 0 : 2, r = e ? 15 : 13; // dřík je z volných stran o 2 px užší
  c.rect(0, 4, 15, 1, '#9A9188').rect(0, 5, 15, 1, '#3B3734'); // osvětlená hrana hlavice a stín pod ní
  c.rect(l, 6, r - l, 6, '#2B2826');
  for (let y = 6, k = 0; y < 12; y += 2, k++) // tři řady kvádrů, dole tmavší
    for (let x = l - 6 + (k % 2) * 3; x < r; x += 6) { const x0 = Math.max(l, x), x1 = Math.min(r, x + 5); if (x1 > x0) c.rect(x0, y, x1 - x0, 1, ['#5A544E', '#524C47', '#47423D'][k]).rect(x0, y + 1, x1 - x0, 1, ['#4E4944', '#47423D', '#3B3733'][k]); }
  if (!w) c.rect(2, 6, 1, 6, 'k').rect(3, 6, 1, 6, '#665F59').rect(0, 6, 2, 6, 'k', 70); // vedle dříku leží na podlaze stín hlavice
  if (!e) c.rect(12, 6, 1, 6, 'k').rect(11, 6, 1, 6, '#332F2C').rect(13, 6, 2, 6, 'k', 110);
  c.rect(0, 12, 15, 1, '#857D75').rect(0, 13, 15, 1, '#57514C').rect(0, 14, 15, 1, 'k'); // patka
  if (!w) c.rect(0, 4, 1, 2, 'k').rect(0, 12, 1, 3, 'k');
  if (!e) c.rect(14, 4, 1, 2, 'k').rect(14, 12, 1, 3, 'k');
  return c;
}
add(DNG + 'StoneBlock.png', (() => { const c = new Cv(60, 60); for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) c.blit(stoneBlock(k, r), k * 15, r * 15); return c; })());

// ---------- Vesnice ----------
add(VIL + 'Martin.png', (() => { const c = new Cv(18, 27); c.ellipse(9, 7, 4, 4, 's'); c.rect(4, 2, 10, 3, 'T'); c.rect(6, 0, 6, 3, 'T'); c.line(6, 9, 12, 9, 'B', 2); c.px(7, 7, 'k').px(11, 7, 'k'); c.rect(4, 12, 10, 11, 'b'); c.rect(6, 14, 6, 9, 'c'); c.rect(2, 13, 3, 7, 'b').rect(13, 13, 3, 7, 'b'); c.px(2, 20, 's').px(15, 20, 's'); c.rect(5, 23, 3, 3, 'B').rect(10, 23, 3, 3, 'B'); return c.outline('k'); })());
add(VIL + 'Martin_Idle.png', (() => { const a = readMartin(); return strip([a, a.shifted(0, 1)]); })());
function readMartin() { return out[VIL + 'Martin.png']; }
// Runotepec za kamenným stolem se zářící runou (předběžný).
add(VIL + 'Runesmith.png', (() => {
  const c = new Cv(28, 29);
  c.ellipse(13, 7, 5, 5, '#3E4A63').rect(8, 8, 11, 12, '#3E4A63').rect(6, 12, 15, 8, '#3E4A63').rect(9, 3, 9, 1, '#55648A').rect(6, 12, 1, 7, '#2C3548').rect(20, 12, 1, 7, '#2C3548'); // kápě a plášť
  c.rect(10, 6, 7, 5, 's').px(11, 7, 'k').px(15, 7, 'k').rect(10, 9, 7, 3, 'W').rect(11, 12, 5, 3, 'W').rect(12, 15, 3, 1, 'w'); // obličej a vousy
  c.rect(4, 18, 4, 2, 's').rect(19, 18, 4, 2, 's').rect(21, 11, 2, 8, 'b').rect(19, 9, 6, 3, 'u').rect(19, 9, 6, 1, 'w'); // ruce a kladivo
  c.rect(1, 20, 26, 3, '#8A8378').rect(1, 20, 26, 1, '#A9A195').rect(3, 23, 22, 5, '#5F5952').rect(3, 23, 22, 1, '#46413C').rect(9, 23, 1, 5, '#4E4943').rect(18, 23, 1, 5, '#4E4943'); // stůl
  c.rect(11, 17, 6, 4, 'U').rect(12, 18, 4, 2, '#7FE0D0').px(13, 17, '#CFFFF5').px(14, 20, '#CFFFF5'); // runa v práci
  return c.outline('k');
})());
// Stánek má dvě vrstvy. Zadní (tmavý vnitřek, police, sloupky) je v pozadí vesnice. Přední (plachta, stín pod ní, pult a zboží)
// je StallFront.png a ve hře se kreslí PŘES Martina, takže Martin stojí za pultem a ne na něm.
// STALL = levý horní roh předního spritu v pixelech pozadí .
const STALL = { x: 165, y: 39, w: 62, h: 60 };
function stallBack(c) {
  c.rect(168, 50, 56, 28, '#261C14'); // vnitřek
  for (let x = 174; x < 224; x += 7) c.rect(x, 50, 1, 28, '#1D150F'); // prkna zadní stěny
  c.rect(168, 50, 56, 8, '#17100B'); // stín pod plachtou
  c.rect(168, 58, 56, 3, '#1E1610');
  for (const x of [173, 208]) { // police s tlumeným zbožím
    c.rect(x, 69, 12, 1, '#4A3A22').rect(x, 70, 12, 1, '#17100B');
    c.rect(x + 1, 65, 2, 4, 'E').px(x + 1, 64, 'E').rect(x + 5, 66, 3, 3, '#5A3A22').rect(x + 9, 65, 2, 4, '#5E2330').px(x + 10, 64, '#5E2330');
  }
  for (const x of [168, 221]) c.rect(x, 50, 3, 28, '#4A3A22').rect(x, 50, 1, 28, '#5E4A2C').rect(x, 50, 3, 7, '#2E2415');
}
function stallFront() {
  const c = new Cv(STALL.w, STALL.h);
  // pult: horní deska (světlá), hrana, čelo z prken
  const counter = new Cv(STALL.w, STALL.h);
  counter.rect(3, 37, 56, 6, '#8A5A2B').rect(3, 37, 56, 1, '#A8713A').rect(3, 42, 56, 1, '#744A22');
  counter.rect(3, 43, 56, 12, '#6B4A2B').rect(3, 43, 56, 1, '#3E2A16');
  for (let x = 10; x < 59; x += 8) counter.rect(x, 44, 1, 11, '#543820');
  counter.rect(3, 53, 56, 2, '#573B22');
  counter.outline('k');
  // stín pultu na zemi
  c.rect(4, 56, 54, 2, 'k', 90).rect(7, 58, 48, 1, 'k', 50);
  // stín vrhaný na Martina: pod plachtou a těsně nad pultem
  c.rect(6, 15, 50, 4, 'k', 120).rect(6, 19, 50, 3, 'k', 75).rect(6, 22, 50, 2, 'k', 35);
  c.rect(6, 34, 50, 2, 'k', 70);
  c.blit(counter, 0, 0);
  // zboží stojí na desce, uprostřed (kde je Martin) je volno
  const goods = new Cv(STALL.w, STALL.h);
  goods.ellipse(10, 37, 4, 2, 'C').line(8, 36, 9, 38, 'n').line(11, 36, 12, 38, 'n'); // bochník
  goods.rect(17, 34, 3, 6, '#C02020').rect(18, 32, 1, 2, 'C').px(17, 35, '#E86A5A'); // lektvar
  goods.rect(44, 36, 12, 5, 't').rect(44, 36, 12, 1, 'h'); // bedýnka s jablky
  for (const [x, y, k] of [[45, 34, 'M'], [48, 33, 'e'], [51, 34, 'M'], [54, 33, 'M']]) goods.rect(x, y, 2, 2, k);
  goods.outline('k');
  goods.rect(38, 40, 3, 1, 'y').rect(39, 39, 2, 1, 'Y'); // pár mincí
  c.blit(goods, 0, 0);
  // plachta se zoubky
  const awning = new Cv(STALL.w, STALL.h);
  for (let i = 0; i < 10; i++) {
    const x = 1 + i * 6, light = i % 2 === 0;
    awning.rect(x, 1, 6, 12, light ? '#E8DDB0' : '#C25A1E').rect(x, 1, 6, 2, light ? '#F2EAC8' : '#D8702E').rect(x, 11, 6, 2, light ? '#C9B27A' : '#9A4414');
    awning.rect(x + 1, 13, 4, 1, light ? '#C9B27A' : '#9A4414');
  }
  awning.outline('k');
  c.blit(awning, 0, 0);
  return c;
}
add(VIL + 'StallFront.png', stallFront());
// ---------- Rytíř (druhá třída, předběžný) ----------
// Stejně kreslený a stejně vysoký (25 px) jako Tobiasův zloděj (Assets/Textury/zlodej): bez obrysu, pohled z boku, KR doprava, KL doleva.
const KNIGHT = 'Assets/Textury/rytir/';
function knight() {
  const pal = { S: '#7C8590', T: '#4C535C', U: '#363B42', E: '#FFCD94', D: '#D69767', C: '#E5AA7A', F: '#4C2D17', H: '#CC3F3F', R: '#6E2430', Q: '#551A24', Y: '#D9B84A', B: '#3A2A1A' };
  const rows = [
    '...SSS....', '..SSSSS...', '.SSSSSSS..', '.STTTTTS..', '.STDEFEC..', '.STEEEEC..', '..TDEHH...', '..UTTTU...',
    '.SSTTTSS..', 'SSTRRRTSS.', 'STURRRUTS.', 'STURYRUTS.', 'STUYYYUTS.', 'STURYRUTS.', 'STURRRUTS.', 'TTUBBBUTT.', '.TURRRUCC.',
    '.TURRRUC..', '..QRRRQ...', '..QRRRQ...', '..TT.TT...', '..ST.ST...', '..ST.ST...', '..TT.TT...', '..UUU.UUU.',
  ];
  const c = new Cv(10, rows.length);
  rows.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') c.px(x, y, pal[ch]); }));
  return c;
}
function flipped(o) { const c = new Cv(o.w, o.h); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) c.d.set(o.get(o.w - 1 - x, y), (y * o.w + x) * 4); return c; }
add(KNIGHT + 'KR.png', knight());
add(KNIGHT + 'KL.png', flipped(knight()));
add(ITEMS + 'OldSword.png', item(1, [
  '.......w.......', '......WWw......', '......WWw......', '......WWw......', '......WWw......', '......WWw......', '......WWw......', '......WWw......',
  '....hhhhhhh....', '.......b.......', '.......b.......', '......nnn......',
]));

// ---------- Mág a lukostřelec (předběžní) ----------
// Stejné proporce jako rytíř a zloděj: 10×25 px, bez obrysu, KR doprava, KL doleva.
function hero(rows, pal) { const c = new Cv(10, rows.length); rows.forEach((row, y) => [...row].forEach((ch, x) => { if (ch !== '.') c.px(x, y, pal[ch]); })); return c; }
const MAGE = hero([
  '.....HH...', '....HHh...', '...HHHh...', '..HHHHhh..', '.YYYYYYYY.', 'HHHHHHHHHH', '..NDEFEC..', '..NEEEEC..', '...WWWE...',
  '..RRWWRR..', '.RRRWWRRR.', '.RSRRRRSR.', '.RSRYYRSR.', '.RSRRRRSR.', '.RSRRRRSR.', '.CCRRRRCC.', '..SRRRRS..', '..SRRRRS..', '..SRRRRS..',
  '..SRRRRS..', '..SRRRRRS.', '..SRRRRRS.', '.SSRRRRRS.', '.YYYYYYYY.', '..BB..BB..',
], { H: '#3B4FA0', h: '#2A3872', Y: '#D9B84A', D: '#D69767', E: '#FFCD94', C: '#E5AA7A', F: '#4C2D17', N: '#5B4632', W: '#CFC8BE', R: '#4A5FB8', S: '#33448C', B: '#3A2A1A' });
const ARCHER = hero([
  '...GGG....', '..GGGGG...', '.GGGGGGG..', '.GgHHHGG..', '.GgDEFEC..', '.GgEEEEC..', '..gDEEE...', '...ggg....',
  'Q.GGGGGG..', 'QQGLLLGGG.', 'QBGLLLGGG.', 'QBGLLLgGG.', 'QBGLLLgGG.', '.BGLLLgGG.', '.BGLLLgGG.', '.TTTYTTCC.', '..GLLLG...',
  '..GGLGG...', '..TT.TT...', '..TT.TT...', '..TT.TT...', '..TT.TT...', '..BB.BB...', '..BB.BB...', '..BBB.BBB.',
], { G: '#4E7A3A', g: '#355427', H: '#B8722E', D: '#D69767', E: '#FFCD94', C: '#E5AA7A', F: '#4C2D17', L: '#6B8F4A', Q: '#E8DDB0', B: '#5A3A22', T: '#6B4A2B', Y: '#D9B84A' });
for (const [dir, who] of [['mag', MAGE], ['lukostrelec', ARCHER]]) { add('Assets/Textury/' + dir + '/R.png', who); add('Assets/Textury/' + dir + '/L.png', flipped(who)); }

// ---------- Luky, hole a střely hráče ----------
// Zbraň se v ruce drží hrotem nahoru; luk má tětivu vlevo (k hráči).
function bow(wood, dark, tip) {
  return item(1, ['.......t.......', '......gtw......', '......g.ww.....', '......g..w.....', '......g..wd....', '......g..dd....', '......g..dd....', '......g..wd....', '......g..w.....', '......g.ww.....', '......gtw......', '.......t.......']
    .map(r => r.replace(/t/g, '@').replace(/w/g, '%').replace(/d/g, '&').replace(/g/g, 'W')).map(r => r.replace(/@/g, tip).replace(/%/g, wood).replace(/&/g, dark)));
}
function staff(wood, gem, glow) {
  return item(0, ['.......g.......', '......gGg......', '.....wgggw.....', '.....w.g.w.....', '......www......', '.......w.......', '.......w.......', '.......w.......', '.......w.......', '.......w.......', '.......w.......', '.......w.......', '.......w.......']
    .map(r => r.replace(/G/g, '@').replace(/g/g, '%').replace(/w/g, wood).replace(/@/g, glow).replace(/%/g, gem)));
}
add(ITEMS + 'ShortBow.png', bow('b', 'B', 'n'));
add(ITEMS + 'HuntingBow.png', bow('h', 'B', 'y'));
add(ITEMS + 'ElvenBow.png', bow('1', '2', '3'));
add(ITEMS + 'OldStaff.png', staff('t', 'z', 'W'));
add(ITEMS + 'OakStaff.png', staff('h', 'o', 'y'));
add(ITEMS + 'ElvenStaff.png', staff('2', '9', '1'));
add(ITEMS + 'CookedMeat.png', item(5, ['....bbbb.......', '...bnnnbb..cc..', '...bnnobbccc...', '...bnnnbb..cc..', '....bbbb.......']));
add(MVP + 'MagicBolt.png', (() => { const c = new Cv(9, 7); c.ellipse(5, 3, 2, 2, '#6FA8F0').rect(4, 2, 3, 3, '#CFE4FF').rect(0, 3, 3, 1, '#4A6FC0').px(1, 2, '#4A6FC0').px(2, 4, '#6FA8F0'); return c; })());
add(MVP + 'Fireball.png', (() => { const c = new Cv(13, 11); c.ellipse(8, 5, 4, 4, '#C24A1E').ellipse(8, 5, 3, 3, '#E8742E').ellipse(9, 5, 1, 1, '#FFE08A').rect(1, 4, 4, 1, '#E8742E').rect(0, 6, 4, 1, '#C24A1E').px(3, 2, '#C24A1E').px(4, 8, '#E8742E'); return c; })());
add(MVP + 'Lightning.png', (() => { const c = new Cv(15, 5); [2, 1, 1, 2, 3, 3, 2, 1, 2, 3, 4, 3, 2, 1, 2].forEach((y, x) => { c.px(x, y, '#FFFFFF'); c.px(x, y === 0 ? 1 : y - 1, '#9AD0FF'); }); return c; })());
add(MVP + 'Snare.png', (() => { const c = new Cv(13, 9); c.ring(6, 4, 5, 3, 1, 'u'); for (const x of [2, 5, 8, 11]) c.px(x, 2, 'W').px(x - 1, 6, 'W'); c.rect(5, 4, 3, 1, 'w'); return c.outline('k'); })());
add(MVP + 'IceTrap.png', (() => { const c = new Cv(17, 13); c.ellipse(8, 6, 7, 5, '#5E9CC0', 150).ring(8, 6, 7, 5, 1, '#CFEFFF').line(3, 6, 13, 6, '#CFEFFF').line(8, 2, 8, 10, '#CFEFFF').line(5, 3, 11, 9, '#93D3F2').line(11, 3, 5, 9, '#93D3F2'); return c; })());
add(MVP + 'Crosshair.png', (() => { const c = new Cv(9, 9); c.rect(4, 0, 1, 3, 'c').rect(4, 6, 1, 3, 'c').rect(0, 4, 3, 1, 'c').rect(6, 4, 3, 1, 'c').px(4, 4, 'o'); return c.outline('k'); })());
add(UI + 'MouseRight.png', mouse([
  '...kkkkk...', '..kCCkook..', '.kCCCkoook.', '.kCCCkoook.', '.kCCCkbbbk.', '.kkkkkkkkk.', '.kCCCCCCCk.',
  '.kCCCCCCCk.', '.kCCCCCCCk.', '.kCCCCCCCk.', '.kcCCCCCck.', '..kcccCCk..', '...kkkkk...',
]));
add(UI + 'Skill_Ranged.png', (() => { const c = new Cv(15, 15); c.line(4, 1, 9, 4, 'h', 2).line(9, 4, 9, 10, 'h', 2).line(9, 10, 4, 13, 'h', 2).line(4, 2, 4, 13, 'W').line(1, 7, 13, 7, 'c').px(12, 6, 'W').px(12, 8, 'W'); return c.outline('k'); })());
add(UI + 'Skill_Magic.png', (() => { const c = new Cv(15, 15); c.line(7, 1, 7, 13, '#8FB8F0').line(1, 7, 13, 7, '#8FB8F0').ellipse(7, 7, 3, 3, '#4A6FC0').rect(6, 6, 3, 3, '#CFE4FF').px(3, 3, '#8FB8F0').px(11, 3, '#8FB8F0').px(3, 11, '#8FB8F0').px(11, 11, '#8FB8F0'); return c.outline('k'); })());

// ---------- Ikony schopností (A8) ----------
// Tmavá destička v barvě skillu a znak 9×9. Soubory Ability_<AbilityId>.png.
const ABILITIES = {
  Walking: ['#5E9A5A', {
    Dodge: '......##.|.#...##..|##..####.|.#...##..|..#.####.|.#....#..|##...#.#.|.#..#...#|.........',
    Sprint: '....##...|....##...|.######..|#..##..#.|..###....|..#.##...|.#....##.|#......#.|.........',
    SilentStep: '.........|..###....|.#####...|.#####...|..####...|....###..|.....###.|#.#.#....|.........',
    Endurance: '.##...##.|####.####|#########|#########|.#######.|..#####..|...###...|....#....|.........',
    LightFoot: '.......#.|.....###.|...#####.|..####.#.|.####.##.|.###.##..|##.###...|#........|.........',
    Orientation: '....#....|...###...|..#.#.#..|.#..#..#.|####.####|.#..#..#.|..#.#.#..|...###...|....#....',
  }],
  Looting: ['#C9A13A', {
    ThiefsEye: '.........|..#####..|.#..#..#.|#..###..#|#..###..#|.#..#..#.|..#####..|.........|.........',
    LuckyHand: '.##...##.|####.####|####.####|.#######.|....#....|.#######.|####.####|.##.#.##.|.....#...',
    TrapDetector: '#...#...#|##.###.##|#########|.........|..#...#..|...#.#...|....#....|...#.#...|..#...#..',
    Lockpick: '..###....|.#...#...|.#...#...|..###....|...#.....|...#.....|...###...|...#.....|...###...',
    Pickpocket: '....#....|...###...|..#...#..|.#######.|#.......#|#..###..#|#...#...#|#.......#|.#######.',
    Butcher: '.######..|########.|########.|######.#.|########.|.....##..|......#..|......##.|.......##',
  }],
  Melee: ['#B8543A', {
    HeavyStrike: '..#####..|.#######.|.#######.|..#####..|....#....|....#....|.#..#..#.|#.#.#.#.#|.........',
    Spin: '..####...|.#....#..|#......#.|#..##..##|#..##.###|#......#.|.#...#...|..###....|.........',
    CritChance: '....#....|....#....|..#.#.#..|...###...|#########|...###...|..#.#.#..|....#....|....#....',
    CritBonus: '#...#...#|.#..#..#.|..#####..|..#####..|#########|..#####..|..#####..|.#..#..#.|#...#...#',
    ShieldBash: '.#####.#.|.#####..#|.#####.##|.#####..#|.#####.#.|..###....|..###....|...#.....|.........',
    Counterattack: '..#......|.##......|########.|.##....##|..#....##|......#..|.########|......#..|.........',
    Bleeding: '....#....|...##....|...###...|..####...|..#####..|.######..|.######..|..####.#.|......###',
  }],
  Ranged: ['#6B9A3A', {
    Aiming: '...###...|..#.#.#..|.#..#..#.|#.......#|####.####|#.......#|.#..#..#.|..#.#.#..|...###...',
    PiercingShot: '...#.....|...#...#.|...#...##|#########|...#...##|...#...#.|...#.....|.........|.........',
    DoubleShot: '......#..|......##.|########.|......##.|..#......|..##.....|########.|..##.....|..#......',
    PoisonArrows: '......###|.......##|......#.#|.....#...|..#.#....|.####....|#####....|####.....|.##......',
    Backstep: '...#.....|..##.....|.#######.|..##....#|...#....#|........#|......##.|.........|.........',
    LayTrap: '#.......#|##.#.#.##|.#.#.#.#.|.#######.|....#....|.#######.|.#.#.#.#.|##.#.#.##|#.......#',
  }],
  Magic: ['#5A74C8', {
    SecondSpell: '.#.......|###......|.#...#...|....###..|...#####.|....###..|.#...#...|###......|.#.......',
    ChargedSpell: '....#....|.#..#..#.|..#...#..|...###...|##.###.##|...###...|..#...#..|.#..#..#.|....#....',
    Fireball: '....#....|...##....|...###.#.|.#.#####.|.#######.|.#######.|.###.###.|..##.##..|...###...',
    ChainLightning: '.....##..|....##...|...##....|..#####..|....##...|...##....|..##.....|..#......|.........',
    IceTrap: '....#....|.#..#..#.|..#.#.#..|...###...|#########|...###...|..#.#.#..|.#..#..#.|....#....',
    Heal: '...###...|...###...|...###...|#########|#########|#########|...###...|...###...|...###...',
    Light: '....#....|#..###..#|.#.....#.|...###...|#..###..#|...###...|.#.....#.|#..###..#|....#....',
    Cooking: '..#...#..|...#...#.|..#...#..|.........|#########|.#######.|.#######.|..#####..|.........',
    MagicShield: '#########|#...#...#|#..###..#|#.#####.#|#..###..#|#...#...#|.#.....#.|..#...#..|...###...',
  }],
  Defense: ['#7C8590', {
    Block: '#########|####.####|####.####|#.......#|####.####|####.####|.###.###.|..##.##..|...###...',
    LastStand: '...###...|..#####..|.#.###.#.|.#######.|..##.##..|..#####..|.........|.#.#.#.#.|#########',
    Regeneration: '.##...##.|####.####|#########|####.####|.##...##.|..##.##..|...###...|....#....|.........',
    Thorns: '#...#...#|.#.###.#.|..#####..|.#######.|#########|.#######.|..#####..|.#.###.#.|#...#...#',
    FirmStance: '...###...|...###...|....#....|..#####..|....#....|...#.#...|..#...#..|.##...##.|#########',
    PoisonResistance: '....#..#.|...##.#..|...###...|..###.#..|..##.##..|.##.####.|.#.#####.|..#####..|.#.......',
  }],
};
for (const [skill, [color, list]] of Object.entries(ABILITIES)) for (const [id, map] of Object.entries(list)) {
  const rows = map.split('|');
  if (rows.length !== 9 || rows.some(r => r.length !== 9)) throw new Error('ikona schopnosti nemá 9×9: ' + skill + ' ' + id);
  const c = new Cv(15, 15);
  c.rect(0, 0, 15, 15, 'k').rect(1, 1, 13, 13, color).rect(2, 2, 11, 11, '#241F1E');
  rows.forEach((r, y) => [...r].forEach((ch, x) => { if (ch === '#') c.px(3 + x, 3 + y, y < 4 ? '#F2EAD0' : 'C'); }));
  add(UI + 'Ability_' + id + '.png', c);
}

// ---------- Specialisté a jejich ulice ----------
/** Vesničan zepředu, 18×27 px jako Martin. Barvy: oděv, stín oděvu, vlasy nebo pokrývka hlavy; doplněk domaluje funkce. */
function villager(cloth, shade, hair, extra) {
  const c = new Cv(22, 29);
  c.rect(8, 23, 3, 4, 'B').rect(12, 23, 3, 4, 'B');
  c.rect(6, 12, 11, 12, cloth).rect(6, 21, 11, 3, shade).rect(4, 13, 2, 7, cloth).rect(17, 13, 2, 7, cloth).rect(4, 13, 1, 7, shade).rect(18, 13, 1, 7, shade);
  c.rect(4, 20, 2, 2, 's').rect(17, 20, 2, 2, 's').rect(6, 18, 11, 1, 'B').rect(11, 18, 1, 1, 'y');
  c.rect(7, 4, 9, 8, 's').rect(7, 3, 9, 3, hair).px(7, 6, hair).px(15, 6, hair).rect(9, 7, 1, 2, 'k').rect(13, 7, 1, 2, 'k').rect(10, 10, 3, 1, 'S');
  extra(c);
  return c.outline('k');
}
add(VIL + 'Tracker.png', villager('#5C6B3A', '#454F2B', '#5A3A22', c => { c.rect(6, 3, 11, 2, '#454F2B').rect(8, 1, 7, 2, '#5C6B3A').line(15, 0, 17, 2, 'M').line(19, 8, 19, 26, 'h'); }));
add(VIL + 'Fence.png', villager('#4A3C52', '#362B3C', '#241F1E', c => { c.rect(6, 2, 11, 3, '#362B3C').rect(6, 5, 1, 7, '#362B3C').rect(16, 5, 1, 7, '#362B3C').rect(8, 9, 7, 3, '#6E2430').ellipse(3, 22, 2, 2, 'h').px(3, 21, 'y'); }));
add(VIL + 'OldKnight.png', villager('#7C8590', '#4C535C', '#A09E9E', c => { c.rect(9, 12, 5, 10, '#6E2430').rect(10, 14, 3, 1, 'y').rect(4, 12, 3, 3, '#A7B0BA').rect(16, 12, 3, 3, '#A7B0BA').rect(8, 10, 7, 2, '#A09E9E').rect(20, 9, 1, 12, 'W').rect(19, 20, 3, 1, 'y').rect(20, 21, 1, 3, 'b'); }));
add(VIL + 'Bowman.png', villager('#8A5A2B', '#6B4A2B', '#B8722E', c => { c.rect(7, 2, 9, 2, '#B8722E').line(1, 8, 3, 12, 'h').line(3, 12, 3, 19, 'h').line(3, 19, 1, 23, 'h').line(1, 9, 1, 22, 'W').rect(14, 11, 3, 1, 'c').line(8, 13, 14, 20, '#4A3A22'); }));
add(VIL + 'Mage.png', villager('#4A5FB8', '#33448C', '#CFC8BE', c => { c.poly([[5, 5], [11, 0], [18, 5]], '#3B4FA0').rect(4, 4, 15, 1, '#D9B84A').rect(8, 10, 7, 5, '#CFC8BE').rect(9, 15, 5, 1, '#A89F86').line(20, 7, 20, 26, 't').rect(19, 5, 3, 3, '#6FA8F0').px(20, 6, '#FFFFFF'); }));
add(VIL + 'Priest.png', villager('#E0D8C4', '#B0A68E', '#6B4A2B', c => { c.rect(10, 12, 3, 12, '#B8923A').rect(11, 14, 1, 5, '#FFF0C0').rect(10, 15, 3, 1, '#FFF0C0').rect(7, 3, 9, 1, '#E0D8C4').rect(18, 17, 3, 4, '#6E2430').rect(19, 18, 1, 2, 'y'); }));
add(VIL + 'Disenchanter.png', villager('#2E5A5C', '#1F3F42', '#D8D0B8', c => { c.rect(6, 2, 11, 3, '#1F3F42').rect(6, 5, 1, 8, '#1F3F42').rect(16, 5, 1, 8, '#1F3F42').rect(3, 17, 4, 5, '#6FD0C8').rect(4, 18, 2, 2, '#E8FFFC').rect(4, 16, 2, 1, 'y').rect(9, 13, 5, 1, '#6FD0C8'); }));
add(VIL + 'Guard.png', villager('#6E2430', '#4E1820', '#7C8590', c => { c.rect(6, 1, 11, 4, '#7C8590').rect(6, 5, 1, 4, '#7C8590').rect(16, 5, 1, 4, '#7C8590').rect(6, 1, 11, 1, '#A7B0BA').rect(7, 13, 9, 5, '#7C8590').rect(8, 14, 7, 1, '#A7B0BA').line(20, 2, 20, 27, 'h').poly([[18, 5], [20, 0], [22, 5]], 'W'); }));
// Pasti (15×15, jedna dlaždice)
add('Assets/Textury/Dungeon/SpikesDown.png', (() => { const c = new Cv(15, 15); c.rect(1, 1, 13, 13, 'w').rect(2, 2, 11, 11, 'u'); for (let y = 0; y < 3; y++) for (let x = 0; x < 3; x++) c.rect(3 + x * 4, 3 + y * 4, 2, 2, 'k'); return c; })());
add('Assets/Textury/Dungeon/SpikesUp.png', (() => { const c = new Cv(15, 15); c.rect(1, 1, 13, 13, 'w').rect(2, 2, 11, 11, 'U'); for (let y = 0; y < 3; y++) for (let x = 0; x < 3; x++) { const X = 3 + x * 4, Y = 4 + y * 4; c.rect(X, Y - 3, 1, 4, 'W').rect(X + 1, Y - 2, 1, 3, 'w').px(X - 1, Y, 'w').px(X, Y - 3, '#FFFFFF'); } return c; })());
add('Assets/Textury/Dungeon/Pit.png', (() => { const c = new Cv(15, 15); c.ellipse(7, 7, 6, 6, '#6B5A4A').ellipse(7, 7, 5, 5, '#4F4236'); c.line(7, 7, 2, 2, 'k').line(7, 7, 12, 3, 'k').line(7, 7, 3, 12, 'k').line(7, 7, 11, 12, 'k').line(2, 2, 1, 6, 'k').line(12, 3, 13, 8, 'k').line(3, 12, 8, 13, 'k').line(4, 4, 9, 4, 'k').line(5, 9, 10, 10, 'k').rect(6, 6, 3, 3, 'K'); return c; })());
add('Assets/Textury/Dungeon/DartHole.png', (() => { const c = new Cv(15, 15); c.rect(1, 3, 6, 9, 'u').rect(1, 3, 6, 1, 'w').rect(1, 11, 6, 1, 'U').rect(3, 5, 4, 2, 'P').rect(3, 8, 4, 2, 'P').rect(5, 5, 2, 2, 'k').rect(5, 8, 2, 2, 'k'); return c.outline('k'); })());
// Opravy, stavební materiál a obyčejné oblečení (15×15 jako předměty)
add(UI + 'Repair_Storage.png', (() => { const c = new Cv(15, 15); c.rect(2, 4, 11, 9, 'h').rect(2, 4, 11, 3, 't').rect(2, 7, 11, 1, 'B').rect(7, 6, 2, 3, 'y'); return c.outline('k'); })());
add(UI + 'Repair_Bed.png', (() => { const c = new Cv(15, 15); c.rect(1, 4, 2, 9, 't').rect(12, 7, 2, 6, 't').rect(3, 8, 9, 3, 'M').rect(3, 7, 3, 2, 'c').rect(1, 11, 13, 1, 'T'); return c.outline('k'); })());
add(UI + 'Repair_Workshop.png', (() => { const c = new Cv(15, 15); c.rect(2, 7, 11, 3, 'u').rect(4, 10, 7, 1, 'U').rect(5, 11, 5, 2, 'u').line(4, 6, 9, 2, 'h').rect(8, 1, 4, 3, 'W'); return c.outline('k'); })());
add(UI + 'Repair_Well.png', (() => { const c = new Cv(15, 15); c.ring(7, 6, 4, 4, 2, 'C').rect(6, 9, 2, 4, 'C').px(6, 10, 'h').px(7, 12, 'h').px(4, 5, 'h').px(9, 7, 'h'); return c.outline('k'); })());
add(UI + 'Repair_WellLock.png', (() => { const c = new Cv(15, 15); c.ring(7, 5, 3, 3, 1, 'W').rect(3, 7, 9, 6, 'y').rect(3, 11, 9, 2, 'Y').rect(7, 9, 1, 2, 'k'); return c.outline('k'); })());
add(ITEMS + 'Material.png', (() => { const c = new Cv(15, 15); c.rect(1, 9, 13, 3, 'h').rect(1, 11, 13, 1, 't').rect(2, 5, 11, 3, 'C').rect(2, 7, 11, 1, 'h').rect(3, 2, 8, 2, 'h'); return c.outline('k'); })());
add(ITEMS + 'PlainClothes.png', item(3, ['....CC...CC....', '...CCCCcCCCC...', '...CCCCcCCCC...', '....CCCcCCC....', '....CCCcCCC....', '....CCCcCCC....', '....CCCcCCC....', '....ttttttt....']));
// ---------- Dvorek, vesnice a barák (15 px = 1 dlaždice, pohled shora, domy zepředu) ----------
function grass(w, h, sd) {
  setSeed(sd); const c = new Cv(w, h); c.rect(0, 0, w, h, '#39452B');
  for (let i = 0; i < w * h / 14; i++) c.px(Math.floor(rnd() * w), Math.floor(rnd() * h), rnd() < 0.5 ? '#334026' : '#42502F');
  for (let i = 0; i < w * h / 420; i++) { const x = Math.floor(rnd() * w), y = Math.floor(rnd() * h); c.line(x, y, x - 1, y - 2, '#56683A').line(x + 1, y, x + 2, y - 2, '#4B5C34'); }
  return c;
}
/** Hliněná cesta s rozježděnými kraji. */
function dirt(c, x, y, w, h) {
  c.rect(x, y, w, h, '#6A5638');
  for (let i = 0; i < w * h / 9; i++) c.px(x + Math.floor(rnd() * w), y + Math.floor(rnd() * h), rnd() < 0.5 ? '#5D4B30' : '#776344');
  for (let i = 0; i < w; i++) for (const e of [y, y + h - 1]) if (rnd() < 0.45) c.px(x + i, e, '#4B4A2C');
  for (let i = 0; i < h; i++) for (const e of [x, x + w - 1]) if (rnd() < 0.45) c.px(e, y + i, '#4B4A2C');
  return c;
}
/** Dlažba. Vzor je ukotvený k celému obrázku a barva kamene plyne z jeho místa, takže na sebe ulice navazují beze švu, ať se kreslí v jakémkoli pořadí. */
function cobbles(c, x, y, w, h) {
  for (let b = y; b < y + h; b++) for (let a = x; a < x + w; a++) {
    const r = Math.floor(b / 6), shift = a + (r & 1) * 4, i = Math.floor(shift / 8);
    const gap = b % 6 === 5 || shift % 8 === 7, k = Math.imul(i * 73856093 ^ r * 19349663, 2654435761) >>> 0;
    c.px(a, b, gap ? '#4A4438' : ['#6B6353', '#635B4C', '#726A59'][(k >>> 16) % 3]);
  }
  return c;
}
function tree(c, x, y) { c.ellipse(x, y + 1, 9, 4, '#27311E').rect(x - 1, y - 5, 3, 6, '#3A2A1A').ellipse(x, y - 12, 8, 8, '#1E2D1C').ellipse(x - 1, y - 13, 7, 7, '#2A3D25').ellipse(x - 3, y - 16, 3, 3, '#3A5230'); return c; }
function fenceH(c, x, y, w) { c.rect(x, y - 6, w, 2, '#7A5C38').rect(x, y - 2, w, 2, '#6B4F30').rect(x, y, w, 1, '#2A3320'); for (let i = 0; i < w; i += 10) c.rect(x + i, y - 9, 3, 10, '#8A6A42').rect(x + i + 2, y - 9, 1, 10, '#5A4228'); return c; }
function fenceV(c, x, y, h) { c.rect(x, y, 2, h, '#7A5C38').rect(x + 2, y, 1, h, '#4A3822'); for (let i = 0; i < h; i += 10) c.rect(x - 1, y + i, 4, 7, '#8A6A42').rect(x + 2, y + i, 1, 7, '#5A4228').rect(x - 1, y + i, 4, 1, '#A07E52'); return c; }
function flowers(c, x, y, n, col) { for (let i = 0; i < n; i++) { const a = x + Math.floor(rnd() * 14), b = y + Math.floor(rnd() * 8); c.px(a, b + 1, '#56683A').px(a, b, col); } return c; }

// Dvorek podle Tobiasova náčrtu: vlevo cesta, plot kolem baráku, pěšina brankou k baráku, studna pod pěšinou.
add(VIL + 'YardBackground.png', (() => {
  const c = grass(240, 135, 311);
  dirt(c, 22, 0, 45, 135); for (const x of [33, 54]) for (let y = 0; y < 135; y++) if (rnd() < 0.8) c.rect(x, y, 3, 1, '#574529');
  dirt(c, 66, 69, 92, 14); dirt(c, 146, 69, 13, 42); dirt(c, 146, 106, 40, 14);
  for (const y of [14, 40, 66, 92, 118]) tree(c, 9, y + 4);
  flowers(c, 92, 20, 7, '#D9B84A'); flowers(c, 126, 34, 6, '#C86A5A'); flowers(c, 210, 122, 6, '#D9B84A'); flowers(c, 86, 56, 4, '#CFC8E0');
  fenceV(c, 76, 9, 58); fenceV(c, 76, 86, 49); fenceH(c, 76, 12, 164);
  c.rect(74, 62, 6, 8, '#A07E52').rect(74, 62, 6, 1, '#C49A66').rect(74, 83, 6, 8, '#A07E52').rect(74, 83, 6, 1, '#C49A66'); // sloupky branky
  return c;
})());

// Městečko 40×27 dlaždic: od jihu vede ulice mezi domy na náměstí s kašnou, tři příčné ulice, domy stojí těsně vedle sebe.
const TOWN = { w: 600, h: 405 };
add(VIL + 'VillageBackground.png', (() => {
  const { w: W, h: H } = TOWN, c = grass(W, H, 512), Y = v => H - Math.round(v * 15), X = v => Math.round(v * 15);
  const street = (x0, x1, y0, y1) => cobbles(c, X(x0), Y(y1), X(x1) - X(x0), Y(y0) - Y(y1));
  c.rect(0, Y(23), W, Y(4) - Y(23), '#4A4330'); // udusaná hlína mezi domy
  for (let k = 0; k < 2600; k++) c.px(Math.floor(rnd() * W), Y(23) + Math.floor(rnd() * (Y(4) - Y(23))), rnd() < 0.5 ? '#3F3928' : '#565038');
  street(0, 40, 1.9, 4.8); street(0, 40, 9.4, 12.6); street(0, 40, 16.3, 19.4); street(16.9, 23.1, 0, 19.4); street(11.4, 28.6, 9.4, 19.4);
  // náměstí: světlejší kruhová dlažba kolem kašny
  for (let r = 46; r > 0; r -= 6) for (let a = 0; a < r * 1.3; a++) { const g = a / (r * 1.3) * Math.PI * 2; c.rect(300 + Math.cos(g) * r * 1.25, Y(13.7) + Math.sin(g) * r * 0.8, 4, 3, ['#7D7462', '#756C5B', '#857B68'][Math.floor(rnd() * 3)]); }
  for (const y of [1.9, 9.4]) for (let x = 0; x < W; x += 9) if (Math.abs(x - 300) > 50) c.rect(x, Y(y), 8, 2, '#8A8170'); // obrubník
  for (let k = 0; k < 90; k++) { const x = Math.floor(rnd() * W), y = [Y(3), Y(11), Y(17.6)][k % 3] + Math.floor(rnd() * 30) - 15; c.px(x, y, '#56683A').px(x + 1, y, '#4B5C34'); }
  for (let x = 6; x < W; x += 15) tree(c, x, 22 + (x % 4) * 4);
  for (let x = 6; x < W; x += 16) if (Math.abs(x - 300) > 56) tree(c, x, H - 3 + (x % 3));
  return c;
})());

/** Dům zepředu: stěna w×wall, sedlová střecha, dveře a okna (x od levého kraje stěny). gable = štít jako na náčrtu, jinak střecha okapem dopředu. */
function house(o) {
  const over = 4, W = o.w + over * 2 + 2, H = o.wall + o.roof + 2, c = new Cv(W, H), x0 = over + 1, y0 = o.roof + 1;
  c.rect(x0, y0, o.w, o.wall, o.color);
  if (o.stone) for (let y = 0, r = 0; y < o.wall; y += 5, r++) { c.rect(x0, y0 + y, o.w, 1, o.line); for (let x = (r % 2) * 4 + 2; x < o.w; x += 9) c.rect(x0 + x, y0 + y, 1, 5, o.line); }
  else for (let y = 4; y < o.wall; y += 5) c.rect(x0, y0 + y, o.w, 1, o.line);
  c.rect(x0, y0 + o.wall - 3, o.w, 3, '#5E574C').rect(x0, y0 + o.wall - 3, o.w, 1, '#7A7264');
  c.rect(x0, y0, o.w, 5, 'k', 255).rect(x0, y0, o.w, 5, o.line); // stín pod okapem
  if (o.gable) {
    c.poly([[0, y0 + 2], [W / 2, 1], [W, y0 + 2]], o.roofColor);
    c.poly([[9, y0 + 1], [W / 2, 7], [W - 9, y0 + 1]], o.color); for (let y = y0 - 3; y > 9; y -= 5) { const t = (y - 7) / (y0 - 6), h = (W / 2 - 9) * t - 1; if (h > 1) c.rect(W / 2 - h, y, h * 2, 1, o.line); }
    c.line(0, y0 + 2, W / 2, 1, o.roofLight, 1).line(W - 1, y0 + 2, W / 2, 1, o.roofLight, 1);
  } else {
    c.poly([[0, y0 + 3], [9, 1], [W - 9, 1], [W, y0 + 3]], o.roofColor);
    for (let y = 4; y < y0 + 2; y += 4) { const i = Math.round(9 * (1 - (y - 1) / (y0 + 2))) + 1; c.rect(i, y, W - i * 2, 1, o.roofLight); for (let x = i + (y % 8 ? 2 : 5); x < W - i; x += 7) c.rect(x, y + 1, 1, 3, o.roofLight); }
    c.rect(1, y0 + 2, W - 2, 1, 'k');
  }
  if (o.timber) { // hrázdění: tmavé trámy na světlé omítce
    const t = o.timber, mid = o.wall > 44 ? 24 : 0;
    c.rect(x0, y0, 2, o.wall, t).rect(x0 + o.w - 2, y0, 2, o.wall, t).rect(x0, y0 + 4, o.w, 2, t);
    if (mid) { c.rect(x0, y0 + mid, o.w, 3, t); for (let x = 14; x < o.w - 8; x += 18) c.rect(x0 + x, y0 + 5, 2, mid - 4, t); c.line(x0 + 2, y0 + mid, x0 + 13, y0 + 6, t, 2).line(x0 + o.w - 3, y0 + mid, x0 + o.w - 14, y0 + 6, t, 2); }
    else c.rect(x0 + Math.floor(o.w / 2) - 1, y0 + 5, 2, 8, t);
    c.rect(x0, y0 + o.wall - 3, o.w, 3, '#5E574C');
  }
  const d = o.door; if (d !== undefined) { c.rect(x0 + d - 1, y0 + o.wall - 24, 15, 24, '#241A10').rect(x0 + d, y0 + o.wall - 23, 13, 23, o.doorColor || '#5A3A22'); for (const i of [4, 8]) c.rect(x0 + d + i, y0 + o.wall - 23, 1, 23, '#3E2816'); c.rect(x0 + d + 10, y0 + o.wall - 12, 2, 2, 'y'); }
  for (const x of o.windows || []) c.rect(x0 + x, y0 + 11, 12, 11, '#33261A').rect(x0 + x + 1, y0 + 12, 10, 9, o.glass || '#E8C23A').rect(x0 + x + 5, y0 + 12, 1, 9, '#5A4228').rect(x0 + x + 1, y0 + 16, 10, 1, '#5A4228');
  for (const x of o.upper || []) c.rect(x0 + x, y0 + 8, 11, 13, '#33261A').rect(x0 + x + 1, y0 + 9, 9, 11, o.glass || '#E8C23A').rect(x0 + x + 5, y0 + 9, 1, 11, '#5A4228').rect(x0 + x + 1, y0 + 14, 9, 1, '#5A4228').rect(x0 + x - 1, y0 + 21, 13, 2, '#6B4320').rect(x0 + x, y0 + 20, 3, 1, '#C86A5A').rect(x0 + x + 5, y0 + 20, 2, 1, '#D9B84A').rect(x0 + x + 9, y0 + 20, 2, 1, '#C86A5A');
  for (const x of o.lower || []) c.rect(x0 + x, y0 + o.wall - 19, 12, 10, '#33261A').rect(x0 + x + 1, y0 + o.wall - 18, 10, 8, o.glass || '#E8C23A').rect(x0 + x + 5, y0 + o.wall - 18, 1, 8, '#5A4228');
  if (o.chimney !== undefined) c.rect(x0 + o.chimney, 0, 8, 12, '#6B4A3E').rect(x0 + o.chimney, 0, 8, 2, '#8A6454').rect(x0 + o.chimney, 6, 8, 1, '#523830');
  if (o.extra) o.extra(c, x0, y0);
  return c.outline('k');
}
/** Dům a vedle něj něco na dvorku; obojí stojí na spodní hraně obrázku. */
function beside(h, prop, gap) { const c = new Cv(h.w + prop.w + gap, Math.max(h.h, prop.h)); c.blit(h, 0, c.h - h.h).blit(prop, h.w + gap, c.h - prop.h); return c; }

// Barák hráče: opuštěný, zašlý, s přibitými prkny přes okno.
add(VIL + 'HomeHouse.png', house({ w: 75, wall: 50, roof: 27, gable: true, color: '#6B5A3A', line: '#574829', roofColor: '#3A2A22', roofLight: '#5A4234', door: 7, windows: [32, 55], glass: '#1D1A22', extra: (c, x, y) => {
  c.line(x + 53, y + 13, x + 68, y + 20, '#8A6A42', 2).line(x + 53, y + 20, x + 68, y + 12, '#7A5C38', 2);
  c.rect(x + 26, y + 32, 14, 4, '#7F6C48').rect(x + 60, y + 34, 11, 4, '#4E4026').rect(x + 34, y - 14, 9, 8, '#1D1A22').rect(x + 38, y - 14, 1, 8, '#574829');
  for (const [a, b] of [[44, 44], [47, 40], [49, 45], [71, 42], [73, 38]]) c.rect(x + a, y + b, 1, 47 - b, '#56683A'); } }));
add(VIL + 'House_Tracker.png', house({ w: 62, wall: 34, roof: 30, color: '#5A4630', line: '#463622', roofColor: '#2F3A26', roofLight: '#435238', door: 24, windows: [6, 44], extra: (c, x, y) => c.line(x + 28, y - 11, x + 24, y - 16, 'c').line(x + 32, y - 11, x + 36, y - 16, 'c') }));
add(VIL + 'House_Knight.png', beside(house({ w: 54, wall: 34, roof: 30, stone: true, color: '#7C7568', line: '#676055', roofColor: '#6E2430', roofLight: '#8A3440', door: 21, windows: [4, 38] }),
  (() => { const c = new Cv(18, 30); c.rect(8, 12, 2, 17, 'B').rect(1, 13, 16, 2, 'B').ellipse(9, 6, 3, 3, 'C').rect(5, 11, 8, 11, 'C').rect(5, 16, 8, 1, 'h'); return c.outline('k'); })(), 1));
add(VIL + 'House_Archer.png', beside(house({ w: 54, wall: 34, roof: 30, color: '#7A5630', line: '#624423', roofColor: '#8A5A2B', roofLight: '#A8713A', door: 21, windows: [4, 38] }),
  (() => { const c = new Cv(20, 30); c.line(5, 28, 9, 14, 'B', 2).line(15, 28, 11, 14, 'B', 2).ellipse(10, 11, 8, 8, 'C').ring(10, 11, 6, 6, 2, 'M').ellipse(10, 11, 1, 1, 'M').line(10, 11, 16, 5, 'h'); return c.outline('k'); })(), 1));
add(VIL + 'House_Mage.png', house({ w: 40, wall: 48, roof: 34, gable: true, stone: true, color: '#5F6470', line: '#4C515C', roofColor: '#3B4FA0', roofLight: '#5A70C8', door: 13, windows: [3, 25], glass: '#7FB0F0', extra: (c, x, y) => c.rect(x + 16, y - 14, 8, 8, '#22283A').rect(x + 17, y - 13, 6, 6, '#BFE0FF').rect(x + 20, y - 33, 1, 3, 'y') }));
add(VIL + 'House_Priest.png', house({ w: 72, wall: 40, roof: 36, gable: true, stone: true, color: '#A39A88', line: '#8A8172', roofColor: '#4A2E2A', roofLight: '#6B4640', door: 29, doorColor: '#6B4226', windows: [7, 53], glass: '#D88A3A', extra: (c, x, y) => c.ellipse(x + 36, y - 9, 6, 6, '#33261A').ellipse(x + 36, y - 9, 5, 5, '#D88A3A').rect(x + 36, y - 14, 1, 11, '#6E2430').rect(x + 31, y - 9, 11, 1, '#6E2430') }));
add(VIL + 'House_Runesmith.png', house({ w: 64, wall: 34, roof: 30, stone: true, color: '#5F5952', line: '#4B4640', roofColor: '#33373F', roofLight: '#4A505B', door: 8, windows: [], extra: (c, x, y) => { c.rect(x + 32, y + 12, 26, 19, '#1A120E').rect(x + 34, y + 24, 22, 7, '#6E2A14').rect(x + 37, y + 21, 15, 8, '#E07A24').rect(x + 41, y + 19, 7, 8, '#F8C84A').rect(x + 31, y + 10, 28, 2, '#8A8378'); c.rect(x + 45, 0, 10, 12, '#4B4640').rect(x + 45, 0, 10, 2, '#6B655C'); } }));
add(VIL + 'House_Disenchanter.png', house({ w: 62, wall: 34, roof: 30, color: '#3A4F50', line: '#2C3E3F', roofColor: '#1F3F42', roofLight: '#2F5A5C', door: 24, doorColor: '#2A2233', windows: [6, 44], glass: '#6FD0C8' }));
// Překupník bydlí ve voze s plachtou.
add(VIL + 'House_Fence.png', (() => { const c = new Cv(74, 60); c.ellipse(37, 24, 31, 21, '#4A3C52').rect(5, 24, 65, 18, '#4A3C52'); for (const x of [16, 27, 48, 59]) c.rect(x, 7, 1, 35, '#362B3C'); c.ellipse(37, 26, 11, 13, '#15101A').rect(26, 26, 23, 16, '#15101A').rect(33, 33, 8, 8, 'h').rect(33, 33, 8, 3, 't').rect(36, 35, 2, 2, 'y'); c.rect(3, 41, 69, 8, '#5A3A22').rect(3, 41, 69, 1, '#7A5230').rect(3, 45, 69, 1, '#3E2816'); for (const x of [16, 58]) c.ellipse(x, 50, 8, 8, '#2A1C10').ring(x, 50, 8, 8, 2, '#7A5230').rect(x - 7, 50, 15, 1, '#7A5230').rect(x, 43, 1, 15, '#7A5230').ellipse(x, 50, 1, 1, 'y'); return c.outline('k'); })());
// Obyčejné domy, které vyplňují ulice (hospoda, pekárna a měšťanské domky). Komín je vždy vlevo na 9. pixelu stěny.
const TOWNHOUSES = [
  { w: 62, wall: 52, roof: 26, color: '#CDBF9C', line: '#BCAE8B', timber: '#4A3220', roofColor: '#7A3A2A', roofLight: '#96503C', door: 25, upper: [7, 26, 45], lower: [6, 44], chimney: 9 },
  { w: 58, wall: 36, roof: 28, color: '#B8A27E', line: '#A8926F', timber: '#54361F', roofColor: '#4A5236', roofLight: '#606A48', door: 6, lower: [24, 41], chimney: 9 },
  { w: 58, wall: 52, roof: 34, gable: true, color: '#C9B48A', line: '#B6A178', timber: '#3E2A1A', roofColor: '#5A3A2E', roofLight: '#7A5242', door: 38, upper: [10, 36], lower: [6, 21], chimney: 19 },
  { w: 60, wall: 50, roof: 26, stone: true, color: '#8F8778', line: '#7B7466', roofColor: '#3E4656', roofLight: '#56607A', door: 24, upper: [6, 25, 44], lower: [6, 43], chimney: 9 },
  // pekárna: pruhovaná stříška a preclík na štítu
  { w: 62, wall: 40, roof: 28, color: '#D8C49A', line: '#C6B186', timber: '#6B4226', roofColor: '#8A4A2A', roofLight: '#A8623C', door: 6, chimney: 9, extra: (c, x, y) => { c.rect(x + 24, y + 18, 32, 14, '#33261A').rect(x + 25, y + 19, 30, 12, '#E8C23A'); for (const b of [27, 35, 43, 50]) c.ellipse(x + b + 1, y + 28, 2, 1, '#B07A42'); for (let i = 0; i < 6; i++) c.rect(x + 23 + i * 6, y + 13, 6, 5, i % 2 ? '#E8DDB0' : '#B8462E').rect(x + 23 + i * 6, y + 17, 6, 1, i % 2 ? '#C9B27A' : '#8A3220'); c.ring(x + 40, y + 6, 4, 3, 1, '#D8A05A'); } },
  // hospoda: široká, vývěsní štít s korbelem
  { w: 78, wall: 54, roof: 28, color: '#BFA878', line: '#AD9768', timber: '#3E2716', roofColor: '#5E2E2A', roofLight: '#7C443C', door: 32, doorColor: '#6E3A1C', upper: [7, 25, 43, 61], lower: [8, 58], chimney: 9, extra: (c, x, y) => c.rect(x + 49, y + 27, 9, 10, '#8A5A2B').rect(x + 50, y + 28, 7, 8, '#E8DDB0').rect(x + 51, y + 30, 4, 5, '#D89A2A').rect(x + 51, y + 29, 4, 1, '#FFFFFF').rect(x + 55, y + 31, 1, 3, '#D89A2A') },
];
TOWNHOUSES.forEach((o, i) => add(VIL + 'Town_House' + i + '.png', house(o)));

// Věci na ulici. Pořadí drží ArtTools (GameArt.townProps).
const prop = (n, w, h, draw) => add(VIL + 'Town_' + n + '.png', (() => { const c = new Cv(w, h); draw(c); return c.outline('k'); })());
prop('Fountain', 60, 48, c => { c.ellipse(29, 33, 27, 12, '#6B655C').ellipse(29, 30, 27, 12, '#9A9184').ellipse(29, 30, 23, 9, '#5E574C').ellipse(29, 31, 22, 8, '#3A6A8C'); for (const [x, y] of [[14, 30], [20, 35], [40, 34], [44, 29], [33, 37]]) c.rect(x, y, 4, 1, '#7FB0D0'); c.rect(26, 12, 7, 20, '#8A8174').rect(26, 12, 2, 20, '#A79E90').ellipse(29, 14, 11, 4, '#9A9184').ellipse(29, 13, 9, 2, '#4A7A9C').rect(27, 4, 5, 9, '#8A8174').ellipse(29, 4, 3, 3, '#A79E90').line(19, 16, 18, 27, '#A8D0E8').line(39, 16, 40, 27, '#A8D0E8').line(24, 17, 23, 30, '#A8D0E8').line(35, 17, 36, 30, '#A8D0E8'); });
const market = (a, b, goods) => c => { c.rect(4, 12, 2, 24, 'b').rect(36, 12, 2, 24, 'b').rect(3, 24, 36, 5, '#8A5A2B').rect(3, 24, 36, 1, '#B07A42').rect(3, 29, 36, 8, '#6B4320'); for (let x = 9; x < 38; x += 6) c.rect(x, 30, 1, 7, '#54341A'); goods.forEach((g, i) => c.ellipse(8 + i * 5, 23, 2, 2, g).px(7 + i * 5, 22, '#FFFFFF', 255)); for (let i = 0; i < 7; i++) c.rect(i * 6, 3, 6, 9, i % 2 ? a : b).rect(1 + i * 6, 12, 4, 2, i % 2 ? a : b); };
prop('MarketRed', 42, 38, market('#E8DDB0', '#A03A30', ['#C04030', '#C04030', '#D89A2A', '#D89A2A', '#7A9A3A', '#7A9A3A']));
prop('MarketBlue', 42, 38, market('#E8DDB0', '#3A5A8A', ['#8FA8B8', '#8FA8B8', '#B8C8D0', '#C86A5A', '#8FA8B8', '#B8C8D0']));
prop('Barrel', 15, 18, c => c.rect(2, 2, 11, 14, '#8A5A2B').rect(1, 5, 13, 8, '#8A5A2B').rect(1, 5, 13, 1, '#5E574C').rect(1, 12, 13, 1, '#5E574C').rect(5, 2, 1, 14, '#6B4320').rect(9, 2, 1, 14, '#6B4320').rect(3, 2, 9, 2, '#A8713A'));
prop('Crates', 26, 26, c => c.rect(1, 12, 13, 13, '#8A6A42').rect(2, 13, 11, 11, '#7A5C38').line(2, 13, 12, 23, '#8A6A42', 2).rect(14, 14, 11, 11, '#9A7A4E').rect(15, 15, 9, 9, '#8A6A42').rect(5, 2, 12, 10, '#9A7A4E').rect(6, 3, 10, 8, '#7A5C38').line(6, 10, 15, 3, '#9A7A4E', 1));
prop('HayCart', 46, 32, c => { c.ellipse(22, 11, 18, 9, '#C9A24A').rect(4, 11, 36, 7, '#B8923A'); for (let k = 0; k < 40; k++) c.px(5 + (k * 13) % 34, 5 + (k * 7) % 12, k % 2 ? '#E0BE6A' : '#9A7828'); c.rect(2, 17, 40, 5, '#7A5230').rect(2, 17, 40, 1, '#9A7046').line(40, 19, 45, 25, '#7A5230', 2).ring(13, 24, 6, 6, 2, '#5A3A1C').ring(32, 24, 6, 6, 2, '#5A3A1C').rect(8, 24, 11, 1, '#5A3A1C').rect(27, 24, 11, 1, '#5A3A1C'); });
prop('Bench', 30, 14, c => c.rect(1, 1, 28, 3, '#9A7046').rect(1, 6, 28, 3, '#8A6038').rect(3, 4, 2, 9, '#4A3822').rect(25, 4, 2, 9, '#4A3822'));
prop('Lamp', 13, 42, c => c.rect(5, 11, 3, 29, '#2A2018').rect(3, 38, 7, 3, '#3A2E20').rect(2, 2, 9, 9, '#2A2018').rect(3, 3, 7, 7, '#E8C23A').rect(5, 4, 3, 4, '#FFF0A8').rect(4, 0, 5, 2, '#2A2018'));
prop('Laundry', 58, 28, c => { c.rect(1, 1, 2, 26, 'b').rect(55, 1, 2, 26, 'b').line(2, 4, 29, 7, '#C8C0B0').line(29, 7, 56, 4, '#C8C0B0'); [['#E0D8C4', 8, 10], ['#6E8AA8', 7, 13], ['#B85A4A', 8, 9], ['#E0D8C4', 6, 12], ['#8A9A5A', 7, 10]].forEach(([k, w, h], i) => c.rect(6 + i * 10, 6, w, h, k)); });
prop('Notice', 24, 28, c => c.rect(3, 8, 2, 19, 'b').rect(19, 8, 2, 19, 'b').rect(1, 4, 22, 14, '#8A5A2B').rect(0, 1, 24, 3, '#5A3A2E').rect(4, 7, 6, 7, '#E8DDB0').rect(12, 6, 7, 5, '#D8CDA0').rect(13, 12, 5, 4, '#E8DDB0').rect(5, 9, 4, 1, '#6B5A3A').rect(13, 8, 5, 1, '#6B5A3A'));
prop('Tree', 40, 50, c => { c.rect(17, 30, 6, 17, '#5A4228').rect(17, 30, 2, 17, '#6E5434').ellipse(20, 20, 17, 17, '#2A3D25').ellipse(18, 17, 14, 13, '#3A5230').ellipse(14, 12, 6, 5, '#4E6B3E').ellipse(26, 20, 5, 4, '#466038').ellipse(20, 47, 9, 1, '#5E574C'); });
prop('Flowers', 26, 13, c => { c.rect(1, 6, 24, 6, '#8A8170').rect(2, 7, 22, 4, '#5A4630'); ['#C86A5A', '#D9B84A', '#CFC8E0', '#C86A5A', '#D9B84A'].forEach((k, i) => c.rect(3 + i * 4, 4, 2, 4, '#56683A').rect(2 + i * 4, 2, 4, 3, k)); });
prop('Smoke', 9, 9, c => c.ellipse(4, 4, 3, 3, '#B8B0A8')); add(VIL + 'Town_Smoke.png', (() => { const c = new Cv(9, 9); c.ellipse(4, 4, 4, 4, '#B8B0A8', 90).ellipse(4, 4, 2, 2, '#CFC8C0', 140); return c; })());
prop('Bubble', 17, 12, c => { c.rect(1, 1, 14, 7, '#F2EAD0').rect(4, 8, 3, 2, '#F2EAD0'); for (const x of [4, 7, 10]) c.rect(x, 4, 2, 2, '#4A4438'); });

// Tlačítka na displeji telefonu
const touch = (n, draw) => add(UI + 'Touch_' + n + '.png', (() => { const c = new Cv(15, 15); draw(c); return c.outline('k'); })());
touch('Use', c => c.rect(4, 6, 8, 7, 's').rect(4, 2, 2, 5, 's').rect(6, 1, 2, 6, 's').rect(8, 2, 2, 5, 's').rect(10, 3, 2, 4, 's').rect(2, 7, 2, 4, 's').rect(4, 11, 8, 2, 'S'));
touch('Pause', c => c.rect(3, 2, 3, 11, '#FFFFFF').rect(9, 2, 3, 11, '#FFFFFF'));
touch('Close', c => c.line(3, 3, 11, 11, '#FFFFFF', 2).line(11, 3, 3, 11, '#FFFFFF', 2));
touch('Map', c => c.rect(1, 3, 13, 9, '#E8DDB0').rect(5, 3, 1, 9, '#C9B27A').rect(9, 3, 1, 9, '#C9B27A').line(3, 9, 7, 6, '#A03A20').line(7, 6, 11, 8, '#A03A20'));
touch('Abilities', c => c.poly([[7, 0], [9, 5], [14, 5], [10, 9], [12, 14], [7, 11], [2, 14], [4, 9], [0, 5], [5, 5]], '#E8C23A'));

// Obyvatelé, kteří jen tak chodí po městě.
const skirt = (c, k, d) => { c.rect(5, 17, 13, 8, k).rect(5, 23, 13, 2, d); };
add(VIL + 'Folk_0.png', villager('#8A4A5A', '#6E3646', '#6B4226', c => { skirt(c, '#8A4A5A', '#6E3646'); c.rect(8, 15, 7, 9, '#E0D8C4').rect(6, 4, 1, 7, '#6B4226').rect(16, 4, 1, 7, '#6B4226'); }));
add(VIL + 'Folk_1.png', villager('#6B7A8A', '#526070', '#3A2A1C', c => { c.rect(5, 2, 13, 2, '#7A5C38').rect(8, 0, 7, 2, '#7A5C38').rect(9, 12, 1, 7, '#4A3A28').rect(13, 12, 1, 7, '#4A3A28'); }));
add(VIL + 'Folk_2.png', villager('#D8CDB4', '#B8AC90', '#8A5A2B', c => { c.rect(7, 0, 9, 4, '#F2EAD8').rect(8, 14, 7, 9, '#F2EAD8').rect(9, 10, 5, 1, '#8A5A2B'); }));
add(VIL + 'Folk_3.png', villager('#5A7A5A', '#466046', '#B8B0A4', c => { skirt(c, '#5A7A5A', '#466046'); c.rect(6, 2, 11, 3, '#B85A4A').rect(6, 5, 1, 6, '#B85A4A').rect(16, 5, 1, 6, '#B85A4A').rect(2, 18, 5, 4, '#9A7046').rect(3, 17, 3, 1, '#C04030'); }));
add(VIL + 'Folk_4.png', villager('#7A6248', '#5E4A36', '#CFC8BE', c => { c.rect(8, 10, 7, 4, '#CFC8BE').line(20, 12, 20, 27, 't').rect(18, 12, 3, 1, 't'); }));
add(VIL + 'Folk_5.png', villager('#A8763A', '#8A5E2C', '#1F1A18', c => { c.rect(6, 11, 11, 2, '#3A5A8A').rect(7, 1, 9, 3, '#3A5A8A'); }));
const child = (cloth, hair, dress) => { const c = new Cv(15, 20); c.rect(5, 15, 2, 4, 'B').rect(8, 15, 2, 4, 'B').rect(4, 9, 7, 7, cloth).rect(3, 10, 1, 4, 's').rect(11, 10, 1, 4, 's').rect(4, 3, 7, 6, 's').rect(4, 2, 7, 2, hair).px(5, 5, 'k').px(9, 5, 'k').rect(6, 7, 3, 1, 'S'); if (dress) c.rect(3, 13, 9, 4, cloth).rect(3, 3, 1, 5, hair).rect(11, 3, 1, 5, hair); return c.outline('k'); };
add(VIL + 'Folk_6.png', child('#B85A4A', '#D8A84A', true));
add(VIL + 'Folk_7.png', child('#4A7A9C', '#6B4226', false));
add(VIL + 'Folk_8.png', (() => { const c = new Cv(22, 15); c.rect(4, 5, 11, 5, '#8A6A42').rect(4, 8, 11, 2, '#A8885A').rect(14, 2, 5, 5, '#8A6A42').rect(18, 5, 2, 2, '#5A4228').rect(14, 1, 2, 3, '#5A4228').px(17, 3, 'k').rect(5, 10, 2, 4, '#6B4F30').rect(12, 10, 2, 4, '#6B4F30').line(3, 5, 1, 2, '#8A6A42'); return c.outline('k'); })()); // pes
add(VIL + 'Folk_9.png', (() => { const c = new Cv(13, 12); c.ellipse(5, 6, 3, 2, '#E8E0D0').rect(8, 2, 2, 4, '#E8E0D0').rect(8, 1, 2, 1, '#C04030').rect(10, 3, 1, 1, '#D89A2A').px(9, 3, 'k').rect(1, 3, 2, 3, '#CFC6B4').rect(5, 9, 1, 2, '#D89A2A').rect(7, 9, 1, 2, '#D89A2A'); return c.outline('k'); })()); // slepice
add(VIL + 'StallBack.png', (() => { const t = new Cv(240, 135); stallBack(t); return new Cv(56, 28).blit(t, -168, -50); })());
// Cedule se jménem: vlevo políčko na obrázek řemesla, vpravo místo na text.
add(VIL + 'NameBoard.png', (() => { const c = new Cv(70, 17); c.rect(1, 1, 68, 15, '#8A5A2B').rect(1, 1, 68, 1, '#B07A42').rect(1, 14, 68, 2, '#6B4320').rect(2, 2, 13, 12, '#E8DDB0').rect(17, 8, 51, 1, '#7F5226'); return c.outline('k'); })());

// Vnitřek baráku (jedna obrazovka, kolem je tma) a zařízení: rozbité a opravené.
const ROOM = { x: 45, y: 22, w: 150, h: 91, wall: 26 };
add(VIL + 'HomeInterior.png', (() => {
  setSeed(645); const c = new Cv(240, 135); c.rect(0, 0, 240, 135, '#0B0908'); const { x, y, w, h, wall } = ROOM;
  c.rect(x - 5, y - 5, w + 10, h + 10, '#2B2018').rect(x - 5, y - 5, w + 10, 1, '#4A3A2A');
  c.rect(x, y, w, wall, '#5B4A32'); for (let i = 0; i < w; i += 9) c.rect(x + i, y, 1, wall, '#483A26'); c.rect(x, y, w, 3, '#3A2D1D').rect(x, y + wall - 3, w, 3, '#3E3020');
  c.rect(x, y + wall, w, h - wall, '#6E5433'); for (let r = 0; r * 8 < h - wall; r++) { c.rect(x, y + wall + r * 8, w, 1, '#573F24'); for (let i = (r * 23) % 40; i < w; i += 40) c.rect(x + i, y + wall + r * 8, 1, Math.min(8, h - wall - r * 8), '#573F24'); }
  for (let i = 0; i < 260; i++) c.px(x + Math.floor(rnd() * w), y + wall + Math.floor(rnd() * (h - wall)), rnd() < 0.5 ? '#644B2C' : '#7A5F3C');
  c.rect(x, y + wall, w, 3, '#4A3720');
  for (const a of [40, 98]) c.rect(x + a, y + 6, 14, 13, '#2A2018').rect(x + a + 1, y + 7, 12, 11, '#33405E').rect(x + a + 6, y + 7, 1, 11, '#2A2018').rect(x + a + 1, y + 12, 12, 1, '#2A2018').px(x + a + 3, y + 9, '#CFC8E0');
  c.line(x + 148, y + 3, x + 138, y + 3, '#8A8378').line(x + 149, y + 12, x + 138, y + 3, '#8A8378').line(x + 149, y + 7, x + 143, y + 3, '#6B655C'); // pavučina
  c.rect(x + 67, y + h, 16, 5, '#33402A').rect(x + 66, y + h, 1, 5, '#8A6A42').rect(x + 83, y + h, 1, 5, '#8A6A42'); // dveře ven
  c.rect(x + 65, y + h - 9, 20, 8, '#6E2430').rect(x + 66, y + h - 8, 18, 1, '#8A3440').rect(x + 66, y + h - 3, 18, 1, '#8A3440');
  return c;
})());
add(VIL + 'Home_Storage0.png', (() => { const c = new Cv(26, 22); c.rect(2, 9, 22, 11, '#5A4228').rect(2, 9, 22, 2, '#3E2C18').rect(6, 11, 3, 6, '#1A120A').line(3, 8, 21, 2, '#6B4F30', 2).rect(16, 14, 5, 2, '#3E2C18'); return c.outline('k'); })());
add(VIL + 'Home_Storage1.png', (() => { const c = new Cv(26, 22); c.rect(2, 4, 22, 16, '#8A5A2B').rect(2, 4, 22, 6, '#A06A34').rect(2, 4, 22, 1, '#C08848').rect(2, 10, 22, 1, '#4A2E14').rect(5, 4, 2, 16, '#7C8590').rect(19, 4, 2, 16, '#7C8590').rect(11, 8, 4, 5, 'y').rect(12, 10, 2, 2, 'k'); return c.outline('k'); })());
add(VIL + 'Home_Bed0.png', (() => { const c = new Cv(24, 34); c.rect(2, 2, 20, 5, '#5A4228').rect(2, 7, 2, 24, '#5A4228').rect(20, 7, 2, 20, '#5A4228').rect(4, 10, 16, 2, '#4A3620').rect(4, 17, 16, 2, '#4A3620').line(5, 23, 18, 29, '#4A3620', 2).rect(6, 8, 7, 3, '#8A8064').px(9, 14, '#8A8064').px(14, 21, '#8A8064'); return c.outline('k'); })());
add(VIL + 'Home_Bed1.png', (() => { const c = new Cv(24, 34); c.rect(2, 2, 20, 5, '#8A5A2B').rect(2, 2, 20, 1, '#B07A42').rect(2, 7, 20, 24, '#D8D0B8').rect(5, 8, 14, 6, '#F2EAD0').rect(5, 13, 14, 1, '#B8AE94').rect(2, 16, 20, 15, '#7A2C38').rect(2, 16, 20, 2, '#9A4450').rect(2, 24, 20, 1, '#5E2030').rect(2, 30, 20, 2, '#6B4320'); return c.outline('k'); })());
add(VIL + 'Home_Workshop0.png', (() => { const c = new Cv(38, 24); c.line(3, 9, 34, 13, '#6B4F30', 3).rect(5, 12, 3, 10, '#5A4228').line(30, 14, 34, 21, '#5A4228', 2).rect(12, 19, 6, 2, '#4A3620').rect(20, 17, 3, 3, '#5E574C'); return c.outline('k'); })());
add(VIL + 'Home_Workshop1.png', (() => { const c = new Cv(38, 24); c.rect(2, 9, 34, 4, '#A06A34').rect(2, 9, 34, 1, '#C08848').rect(4, 13, 3, 9, '#6B4320').rect(31, 13, 3, 9, '#6B4320').rect(7, 17, 24, 2, '#5A3A1C').rect(5, 5, 8, 4, '#7C8590').rect(4, 5, 10, 1, '#A7B0BA').line(18, 8, 24, 3, 'h').rect(23, 1, 5, 3, 'W').rect(29, 6, 5, 3, '#6E2430'); return c.outline('k'); })());

// ---------- The Elven Crypts: výbava ----------
// Přilba, zbroj a holenice sedí na siluety v Hrac_INV.png stejně jako výbava ze sklepa (7x5, 11x8, 7x8).
add(ITEMS + 'ElvenBlade.png', item(1, [
  '........1......', '.......11......', '......112......', '......112......', '.....1112......', '.....1122......', '.....112.......', '.....112.......',
  '....33333......', '......e........', '......E........', '......3........',
]));
add(ITEMS + 'ElvenHelm.png', item(5, [
  '.......3.......', '.....11111.....', '....1122211....', '....12...21....', '....2.....2....',
]));
add(ITEMS + 'ElvenMail.png', item(3, [
  '....11...11....', '...1121.1211...', '...211232112...', '....2113112....', '....1213121....', '....2112112....', '....1211121....', '....eeeeeee....',
]));
add(ITEMS + 'ElvenGreaves.png', item(4, [
  '....eeeeeee....', '....1121211....', '....112.211....', '....121.121....', '....132.231....', '....112.211....', '....121.121....', '....222.222....',
]));
// Lektvar z truhly: menší a zaprášený, aby si ho hráč nespletl s Tobiasovým lektvarem od Martina.
add(ITEMS + 'DustyPotion.png', item(3, [
  '......BBB......', '......wGw......', '.....wmmmw.....', '....wmmMmmw....', '....wmMmmmw....', '....wGmmmGw....', '.....GGGGG.....',
]));
add(ITEMS + 'ElvenBread.png', item(5, [
  '.....ccccc.....', '....cCcCcCc....', '...eecCcCcee...', '...eeeeeeeee...', '....EEEEEEE....',
]));

// ---------- Runy (A8) ----------
// Kamenná destička se znakem v barvě runy, dole tečky podle stupně (1-3). Soubory Rune_Fire1.png až Rune_Wind3.png.
const RUNES = {
  Fire: ['#E8742E', ['..#..', '.##..', '.###.', '##.##', '.###.']],
  Poison: ['#8FCB5E', ['..#..', '..#..', '.###.', '#####', '.###.']],
  Ice: ['#93D3F2', ['#.#.#', '.###.', '#####', '.###.', '#.#.#']],
  Blood: ['#D8414F', ['.#.#.', '#####', '#####', '.###.', '..#..']],
  Stone: ['#C9C1B4', ['#####', '#...#', '#.#.#', '#...#', '#####']],
  Wind: ['#CDEBDD', ['.###.', '....#', '####.', '...#.', '.##..']],
};
for (const [name, [color, glyph]] of Object.entries(RUNES)) for (let tier = 1; tier <= 3; tier++) {
  const c = new Cv(15, 15);
  c.rect(3, 1, 9, 13, 'U').rect(2, 2, 11, 11, 'U').rect(3, 2, 9, 1, 'u').rect(2, 3, 1, 9, 'u').rect(3, 12, 9, 1, '#2A2E35');
  glyph.forEach((row, y) => [...row].forEach((ch, x) => { if (ch === '#') c.px(5 + x, 4 + y, color); }));
  for (let i = 0; i < tier; i++) c.px(8 - tier + 2 * i, 11, color);
  add(ITEMS + 'Rune_' + name + tier + '.png', c.outline('k'));
}

// ---------- The Elven Crypts: nepřátelé ----------
// Postavy stojí a hledí doleva (hra je zrcadlí), jsou velké jako hráč a pivot mají u nohou (seznam Standing v ArtTools.cs).
function skeletonBase() {
  const c = new Cv(15, 27);
  c.rect(4, 3, 7, 5, '4').rect(5, 2, 5, 1, '4').rect(5, 8, 5, 1, '5'); // lebka a čelist
  c.rect(5, 5, 2, 2, 'k').rect(8, 5, 2, 2, 'k').px(7, 7, 'k'); // oči a nos
  c.px(6, 8, 'k').px(8, 8, 'k'); // zuby
  c.rect(7, 9, 1, 9, '5'); // páteř
  c.rect(3, 10, 9, 1, '4').rect(4, 12, 7, 1, '4').rect(4, 14, 7, 1, '4').rect(5, 16, 5, 1, '5'); // ramena a žebra
  c.rect(5, 18, 5, 1, '4').rect(5, 19, 2, 1, '4').rect(8, 19, 2, 1, '4'); // pánev
  c.rect(5, 20, 1, 4, '4').rect(9, 20, 1, 4, '4').rect(4, 24, 2, 1, '4').rect(8, 24, 2, 1, '4'); // nohy
  return c;
}
add(ENEMY + 'SkeletonSoldier.png', (() => {
  const c = skeletonBase();
  c.rect(4, 2, 7, 2, '2').rect(5, 1, 5, 1, '2').rect(6, 0, 3, 1, '3').px(3, 4, '2').px(11, 4, '2').px(3, 3, '2').px(11, 3, '2'); // elfí přilba
  c.rect(5, 11, 5, 1, 'e').rect(5, 13, 5, 1, 'e').rect(6, 15, 3, 1, 'E'); // zbytky pláště pod žebry
  c.rect(2, 11, 1, 5, '4').rect(12, 11, 1, 3, '4').px(12, 14, '5');
  return c.outline('k');
})());
add(ENEMY + 'SkeletonSword.png', (() => {
  const c = new Cv(7, 17);
  c.px(3, 1, 'w').rect(2, 2, 3, 10, 'W').rect(2, 3, 1, 8, 'w').rect(4, 3, 1, 8, 'u');
  c.rect(1, 12, 5, 1, '3').rect(3, 13, 1, 3, 'b').px(3, 15, '3');
  return c.outline('k');
})());
add(ENEMY + 'SkeletonArcher.png', (() => {
  const c = skeletonBase();
  c.rect(4, 1, 7, 2, 'O').rect(3, 3, 1, 6, 'O').rect(11, 3, 1, 6, 'O').rect(10, 3, 1, 2, 'O').rect(5, 0, 5, 1, 'O').rect(4, 9, 7, 1, 'N'); // kápě
  c.rect(12, 11, 1, 4, '4').rect(3, 11, 1, 2, '4').px(2, 12, '4').px(1, 13, '4'); // ruka s lukem
  for (const [x, y] of [[3, 7], [2, 8], [1, 9], [1, 10], [0, 11], [0, 12], [0, 13], [0, 14], [1, 15], [1, 16], [2, 17], [3, 18]]) c.px(x, y, 'h'); // luk
  c.rect(11, 9, 2, 8, 'b').px(11, 8, 'c').px(12, 8, 'c'); // toulec
  return c.outline('k');
})());
add(ENEMY + 'SkeletonShield.png', (() => { // štít shora, vypouklý doprava (0 stupňů); hra ho otáčí
  const c = new Cv(7, 15);
  for (let y = 1; y < 14; y++) { const x = Math.round(4 - Math.pow((y - 7) / 6, 2) * 2.6); c.px(x, y, y % 4 === 3 ? '3' : '1').px(x - 1, y, '2'); }
  c.px(3, 7, '3').px(5, 7, '3');
  return c.outline('k');
})());
// Štít hráče při bloku, zepředu: celý, nalomený, skoro rozbitý.
for (let crack = 0; crack < 3; crack++) add(MVP + 'PlayerShield' + crack + '.png', (() => {
  const c = new Cv(13, 15);
  c.poly([[1, 1], [12, 1], [12, 8], [10, 11], [6.5, 14], [3, 11], [1, 8]], 'n').rect(1, 1, 11, 1, 'W').rect(1, 1, 1, 7, 'W').rect(11, 1, 1, 7, 'u');
  c.rect(4, 2, 1, 9, 'B').rect(8, 2, 1, 9, 'B').rect(2, 6, 9, 1, 'u').ellipse(6, 6, 1, 1, 'w').px(6, 6, 'y');
  if (crack > 0) c.line(9, 1, 7, 4, 'k').line(7, 4, 9, 8, 'k').line(9, 8, 8, 10, 'k');
  if (crack > 1) { c.line(2, 3, 4, 5, 'k').line(4, 5, 3, 9, 'k').line(5, 9, 7, 12, 'k'); c.clear(11, 1).clear(10, 1).clear(11, 2).clear(1, 8).clear(2, 9); }
  return c.outline('k');
})());
add(ENEMY + 'Arrow.png', (() => { const c = new Cv(13, 5); c.rect(2, 2, 7, 1, 'h').rect(9, 1, 1, 3, 'W').rect(10, 2, 2, 1, 'W'); c.px(1, 1, 'c').px(1, 3, 'c').px(2, 1, 'c').px(2, 3, 'c'); return c.outline('k'); })());
add(ENEMY + 'Bones.png', (() => {
  const c = new Cv(17, 11);
  c.line(2, 8, 13, 4, '5', 2).line(3, 4, 14, 8, '4', 2).px(1, 8, '4').px(2, 9, '4').px(14, 4, '5').px(2, 3, '4').px(15, 8, '4');
  c.rect(6, 1, 5, 4, '4').rect(7, 5, 3, 1, '5').px(7, 3, 'k').px(9, 3, 'k');
  return c.outline('k');
})());
function slime(w, h) {
  const c = new Cv(w, h), cx = (w - 1) / 2, base = h - 2;
  c.ellipse(cx, base - (h - 4) / 2, cx - 1.4, (h - 4) / 2, '9'); c.rect(1, base - 1, w - 2, 1, '9').rect(2, base, w - 4, 1, '0');
  c.ellipse(cx - w * 0.16, base - h * 0.5, w * 0.12, h * 0.1, '#A9D67F'); // lesk
  for (const s of [-1, 1]) c.rect(Math.round(cx + s * w * 0.17), Math.round(base - h * 0.34), 1, Math.max(1, Math.round(h * 0.16)), 'k');
  return c.outline('k');
}
add(ENEMY + 'Slime.png', slime(17, 14));
add(ENEMY + 'SmallSlime.png', slime(11, 9));
add(ENEMY + 'Ghost.png', (() => {
  const c = new Cv(17, 24);
  c.ellipse(8, 7, 5, 5, '7').rect(3, 7, 11, 10, '7'); // hlava a tělo
  c.rect(2, 11, 1, 4, '7').rect(14, 11, 1, 4, '7').px(1, 14, '7').px(15, 14, '7'); // ruce
  [[3, 21], [4, 19], [5, 20], [6, 18], [7, 20], [8, 22], [9, 19], [10, 18], [11, 20], [12, 19], [13, 21]].forEach(([x, y]) => c.rect(x, 16, 1, y - 16, '7')); // roztřepený konec
  c.rect(11, 6, 2, 11, '8').rect(4, 14, 9, 1, '8'); // stín
  c.rect(4, 6, 2, 3, 'k').rect(8, 6, 2, 3, 'k').rect(6, 10, 2, 3, 'k'); // oči a ústa
  c.px(4, 6, '#3E6C78').px(8, 6, '#3E6C78');
  return c.outline('#31474D');
})());
add(ENEMY + 'Gravedigger.png', (() => {
  const c = new Cv(20, 26);
  c.ellipse(7, 7, 4, 4, 't').rect(3, 9, 9, 5, 't').rect(2, 13, 11, 9, 't').rect(3, 22, 9, 1, 'T'); // kápě a dlouhý kabát, shrbený
  c.rect(2, 14, 2, 8, 'T').rect(11, 12, 2, 10, 'T').rect(7, 14, 1, 8, 'T'); // záhyby
  c.rect(4, 6, 5, 4, 'k').px(5, 7, '9').px(7, 7, '9'); // tvář ve tmě, zelené oči
  c.rect(3, 17, 9, 1, 'B').px(6, 17, 'Y'); // opasek
  c.rect(4, 23, 3, 2, 'B').rect(8, 23, 3, 2, 'B'); // boty
  c.rect(12, 14, 4, 1, 's'); // ruka
  return c.outline('k');
})());
add(ENEMY + 'GravediggerShovel.png', (() => {
  const c = new Cv(9, 24);
  c.rect(4, 8, 1, 14, 'b').rect(2, 22, 5, 1, 'b');
  c.rect(1, 3, 7, 5, 'u').rect(2, 2, 5, 1, 'u').rect(3, 1, 3, 1, 'u')
    .rect(1, 3, 1, 4, 'w').px(2, 2, 'w').rect(4, 3, 1, 5, 'U').rect(1, 8, 7, 1, 'U');
  return c.outline('k');
})());
// Mimik = Tobiasova otevřená truhla se zuby, jazykem a očima. Zavřený vypadá přesně jako jeho truhla (Truhla_Zavrena.png).
add(ENEMY + 'Mimic.png', (() => {
  const c = readPng(path.join(ROOT, 'Assets/Textury/Truhla_Otevrena.png'));
  c.rect(2, 7, 11, 4, '#1A0A0A');
  for (let x = 2; x < 13; x += 2) c.px(x, 7, 'c').px(x, 8, 'c').px(x + (x < 12 ? 1 : 0), 10, 'c');
  c.rect(6, 9, 3, 4, 'p').px(7, 13, 'P').px(6, 9, 'P'); // jazyk
  c.rect(3, 3, 3, 2, 'c').rect(9, 3, 3, 2, 'c').px(4, 4, 'r').px(10, 4, 'r'); // oči
  return c;
})());
// Kostěný rytíř: velký kostlivec v elfí zbroji s korunou, pláštěm a obouručním mečem. Hledí doleva.
add(ENEMY + 'BoneKnight.png', (() => {
  const c = new Cv(38, 46);
  c.poly([[12, 15], [30, 15], [34, 42], [27, 38], [22, 43], [16, 39], [10, 42]], 'E'); // plášť
  c.poly([[13, 15], [16, 15], [14, 38], [11, 41]], 'e');
  c.rect(14, 5, 12, 9, '4').rect(15, 14, 9, 2, '5'); // lebka
  c.rect(15, 8, 4, 3, 'k').rect(21, 8, 4, 3, 'k').px(16, 9, '9').px(17, 9, '9').px(22, 9, '9').px(23, 9, '9').rect(19, 12, 2, 1, 'k');
  for (let x = 16; x < 24; x += 2) c.px(x, 14, 'k'); // zuby
  c.rect(13, 3, 14, 3, '3').rect(13, 1, 2, 2, '3').rect(19, 0, 2, 3, '3').rect(25, 1, 2, 2, '3').px(20, 4, 'r'); // koruna
  c.ellipse(11, 19, 4, 3, '2').ellipse(28, 19, 4, 3, '2').rect(8, 18, 6, 1, '1').rect(26, 18, 6, 1, '1'); // nárameníky
  c.rect(13, 17, 14, 11, '2').rect(14, 18, 12, 2, '1').rect(19, 18, 2, 10, '1').rect(15, 22, 3, 1, '3').rect(22, 22, 3, 1, '3').rect(13, 27, 14, 2, '3'); // kyrys
  c.rect(9, 22, 3, 7, '4').rect(28, 22, 3, 6, '4').rect(9, 25, 3, 2, '2').rect(28, 24, 3, 2, '2'); // paže
  c.rect(14, 29, 5, 6, '2').rect(21, 29, 5, 6, '2').rect(15, 35, 3, 7, '4').rect(22, 35, 3, 7, '4').rect(13, 41, 5, 3, '2').rect(20, 41, 5, 3, '2'); // nohy
  c.rect(5, 3, 3, 25, 'W').rect(7, 3, 1, 25, 'w').px(6, 1, 'W').rect(5, 2, 2, 1, 'W').rect(2, 28, 10, 2, '3').rect(6, 30, 2, 5, 'b').rect(5, 35, 4, 2, '3'); // meč
  return c.outline('k');
})());
function urn() {
  const c = new Cv(17, 21);
  c.ellipse(8, 13, 6, 6, '2').ellipse(7, 12, 4, 5, '1').rect(5, 5, 7, 3, '2').rect(4, 4, 9, 1, '1').rect(6, 2, 5, 2, '2').px(8, 1, '3').rect(5, 19, 7, 1, '2');
  c.rect(3, 12, 11, 1, '3').rect(3, 15, 11, 1, '3').px(6, 13, 'e').px(8, 14, 'e').px(10, 13, 'e'); // zlaté pásy a runy
  return c.outline('k');
}
add(ENEMY + 'Urn.png', urn());
add(ENEMY + 'Urn_Broken.png', (() => {
  const c = new Cv(17, 21); const u = urn();
  for (let y = 13; y < 21; y++) for (let x = 0; x < 17; x++) if (y > 13 + ((x * 5) % 4)) { const v = u.get(x, y); if (v[3]) c.d.set(v, (y * 17 + x) * 4); }
  c.rect(1, 18, 3, 1, '1').px(14, 19, '2').px(15, 18, '1').rect(12, 17, 2, 1, '2').ellipse(8, 18, 3, 1, 'G'); // střepy a popel
  return c.outline('k');
})());

// ---------- The Elven Crypts: místnosti ----------
// Podlaha a okraje jsou Tobiasovy dlaždice, jen v tónu bílého kamene: každý odstín šedé se převede podle téhle stupnice.
const CRYPT_TONE = [[0, 0, 0, 0], [20, 34, 39, 35], [26, 48, 55, 48], [36, 76, 83, 74], [41, 87, 94, 84], [70, 122, 131, 117], [255, 235, 240, 228]];
function toned(v, table) {
  for (let i = 1; i < table.length; i++) {
    const [v0, ...a] = table[i - 1], [v1, ...b] = table[i];
    if (v <= v1) return a.map((p, k) => Math.round(p + (b[k] - p) * (v - v0) / (v1 - v0)));
  }
}
const TILESET = 'Assets/Tilemaps/netilemap_cesta-rozborena 1.png';
/** Obdélníky dlaždic podle čísla v názvu spritu, ze stejného importu, který používá hra (y v .meta je odspodu). */
function tileRects() {
  const meta = fs.readFileSync(path.join(ROOT, TILESET + '.meta'), 'utf8'), rects = [];
  for (const m of meta.matchAll(/name: netilemap_cesta-rozborena 1_(\d+)\s+rect:\s+serializedVersion: \d+\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)/g)) rects[+m[1]] = m.slice(2).map(Number);
  return rects;
}
// List 10x4 dlaždic po 15 px, pořadí = TileIdx (0-37), poslední dvě pole jsou prázdná.
function themedTiles(table) {
  const src = readPng(path.join(ROOT, TILESET)), c = new Cv(150, 60);
  tileRects().forEach(([x, y, w, h], i) => {
    for (let py = 0; py < h; py++) for (let px = 0; px < w; px++) {
      const v = src.get(x + px, src.h - y - h + py); if (v[3] === 0) continue;
      c.d.set([...toned(v[0], table), v[3]], ((Math.floor(i / 10) * 15 + py) * 150 + (i % 10) * 15 + px) * 4);
    }
  });
  return c;
}
add(DNG + 'CryptTiles.png', themedTiles(CRYPT_TONE));
// Sloup krypt: stejné rozložení listu jako StoneBlock.png, bílý kámen obrostlý kořeny.
add(DNG + 'CryptPillar.png', (() => {
  const c = new Cv(60, 60);
  for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) {
    const b = stoneBlock(k, r);
    for (let y = 0; y < 15; y++) for (let x = 0; x < 15; x++) {
      const v = b.get(x, y); if (v[3] !== 255 || v[0] + v[1] + v[2] === 0) continue;
      const g = Math.min(232, Math.round((v[0] + v[1] + v[2]) / 3 * 1.45 + 18)); b.d.set([g, Math.min(255, g + 4), g - 8, 255], (y * 15 + x) * 4);
    }
    setSeed(500 + r * 4 + k);
    for (let i = 0; i < 2; i++) { // kořeny shora dolů s lístky
      let x = 3 + Math.floor(rnd() * 9);
      for (let y = 0; y < 14; y++) {
        const v = b.get(x, y);
        if (v[3] === 255 && v[0] + v[1] + v[2] > 0) { b.px(x, y, y % 3 ? '#5B4A34' : '#6F5B40'); if (rnd() < 0.35) b.px(x + (rnd() < 0.5 ? 1 : -1), y, rnd() < 0.5 ? 'e' : 'E'); }
        if (rnd() < 0.45) x = Math.max(2, Math.min(12, x + (rnd() < 0.5 ? 1 : -1)));
      }
    }
    c.blit(b, k * 15, r * 15);
  }
  return c;
})());
// ---------- The Shadow Chapel (předběžné) ----------
add(ENEMY + 'Shadow.png', (() => { // zahalená postava, dole se rozplývá
  const c = new Cv(17, 26);
  c.ellipse(8, 7, 4, 5, '#2B2140').rect(4, 9, 9, 10, '#2B2140').rect(3, 12, 11, 6, '#221A33').rect(9, 5, 3, 13, '#1A1428');
  [[3, 21], [4, 23], [5, 20], [6, 24], [7, 21], [8, 23], [9, 20], [10, 24], [11, 21], [12, 22], [13, 19]].forEach(([x, y]) => c.rect(x, 17, 1, y - 17, x % 2 ? '#2B2140' : '#1A1428'));
  c.rect(1, 13, 3, 1, '#3A2C57').px(0, 14, '#5A4785').px(1, 15, '#5A4785').px(0, 12, '#5A4785'); // spár
  c.rect(5, 7, 2, 1, '#C08BFF').rect(9, 7, 2, 1, '#C08BFF').px(5, 8, '#7C4FC0').px(9, 8, '#7C4FC0');
  return c.outline('#0D0A14');
})());
add(ENEMY + 'Cultist.png', (() => {
  const c = new Cv(17, 26);
  c.ellipse(8, 6, 4, 5, 'm').rect(4, 9, 9, 14, 'm').rect(3, 14, 11, 9, 'm').rect(11, 6, 2, 17, '#571623').rect(6, 14, 1, 9, '#571623');
  c.rect(5, 5, 5, 4, 'k').px(6, 6, 'y').px(8, 6, 'y'); // tvář v kápi
  c.rect(4, 12, 9, 1, 'Y').rect(7, 13, 2, 3, 'Y').px(7, 16, 'y'); // zlatý pás a znak
  c.rect(1, 12, 3, 2, 'm').rect(0, 10, 2, 2, 's').rect(0, 6, 2, 4, 'c').px(0, 5, 'y').px(1, 4, 'o'); // svíce v ruce
  c.rect(5, 23, 2, 1, 'k').rect(9, 23, 2, 1, 'k');
  return c.outline('k');
})());
add(ENEMY + 'Imp.png', (() => {
  const c = new Cv(17, 18);
  c.poly([[11, 6], [16, 2], [16, 9], [13, 11]], '#7E1F1A').line(11, 7, 15, 3, '#A83226'); // křídlo
  c.ellipse(7, 6, 4, 3, '#C2402C').rect(5, 9, 6, 5, '#C2402C').rect(9, 9, 2, 5, '#8E2A1E');
  c.px(4, 2, 'c').px(3, 1, 'c').px(10, 2, 'c').px(11, 1, 'c'); // rohy
  c.rect(4, 6, 2, 1, 'y').rect(8, 6, 2, 1, 'y').rect(5, 8, 4, 1, 'k').px(6, 8, 'W');
  c.rect(5, 14, 2, 2, '#8E2A1E').rect(9, 14, 2, 2, '#8E2A1E').line(11, 13, 14, 15, '#8E2A1E').px(15, 14, 'y').rect(2, 10, 3, 1, '#C2402C');
  return c.outline('k');
})());
add(ENEMY + 'StoneGolem.png', (() => {
  const c = new Cv(27, 29);
  c.rect(7, 9, 14, 11, '#7C7884').rect(8, 9, 12, 2, '#9A95A3').rect(17, 11, 4, 9, '#5D5966'); // trup
  c.rect(9, 2, 9, 7, '#7C7884').rect(9, 2, 9, 1, '#9A95A3').rect(15, 3, 3, 6, '#5D5966').rect(10, 5, 2, 1, '#FF9A3C').rect(14, 5, 2, 1, '#FF9A3C'); // hlava
  c.rect(8, 20, 5, 7, '#5D5966').rect(15, 20, 5, 7, '#4A4752');
  c.line(10, 12, 13, 15, '#FF9A3C').line(13, 15, 11, 18, '#C25A1E').line(18, 13, 16, 16, '#3A3742'); // žhnoucí prasklina
  return c.outline('k');
})());
add(ENEMY + 'GolemArm.png', (() => {
  const c = new Cv(9, 19);
  c.poly([[2, 1], [6, 1], [7, 3], [6, 10], [4, 12], [1, 9]], '#7C7884').line(2, 2, 5, 2, '#9A95A3');
  c.poly([[2, 11], [7, 10], [8, 14], [6, 17], [2, 17], [1, 13]], '#5D5966').line(2, 12, 6, 12, '#9A95A3');
  return c.outline('k');
})());
add(ENEMY + 'Worm.png', (() => {
  const c = new Cv(21, 27);
  c.ellipse(10, 23, 9, 3, 'A').ellipse(10, 22, 7, 2, 'a'); // rozrytá zem
  c.rect(6, 6, 9, 16, '#B98A86').rect(12, 6, 3, 16, '#8C605F');
  for (let y = 9; y < 22; y += 3) c.rect(6, y, 9, 1, '#7A4E50');
  c.ellipse(10, 5, 5, 4, '#B98A86').ellipse(9, 5, 3, 3, '#4A1420').ellipse(9, 5, 1, 1, 'k'); // tlama
  for (const [x, y] of [[6, 4], [7, 2], [9, 1], [11, 2], [12, 4], [12, 6], [10, 8], [8, 8], [6, 6]]) c.px(x, y, 'c');
  return c.outline('k');
})());
// Učitelé: větší než vesničani, hledí doleva
function teacher(cloth, shade, light, extra) {
  const c = new Cv(29, 37);
  c.rect(10, 31, 4, 4, 'B').rect(16, 31, 4, 4, 'B').poly([[8, 15], [21, 15], [23, 32], [6, 32]], cloth).poly([[16, 15], [21, 15], [23, 32], [18, 32]], shade).rect(8, 15, 13, 2, light);
  c.rect(5, 16, 3, 10, cloth).rect(21, 16, 3, 10, shade).rect(5, 26, 3, 2, 's').rect(21, 26, 3, 2, 's').rect(7, 24, 15, 1, 'Y').rect(14, 24, 2, 2, 'y');
  c.rect(10, 6, 9, 9, 's').rect(17, 6, 2, 9, 'S').rect(11, 9, 2, 1, 'k').rect(15, 9, 2, 1, 'k').rect(12, 13, 4, 1, 'S');
  extra(c);
  return c.outline('k');
}
add(ENEMY + 'Archmage.png', teacher('#4A2F7A', '#331F57', '#D9B84A', c => {
  c.poly([[8, 7], [15, 0], [21, 7]], '#4A2F7A').rect(7, 6, 15, 1, 'Y').rect(10, 12, 7, 8, 'W').rect(11, 20, 5, 2, 'W').rect(11, 9, 2, 1, '#8FC0FF').rect(15, 9, 2, 1, '#8FC0FF');
  c.rect(2, 5, 2, 29, 'h').ellipse(2, 4, 2, 3, '#6FA8F0').px(2, 3, 'c');
}));
add(ENEMY + 'Commander.png', teacher('#6B7480', '#4A525C', '#A7B0BA', c => {
  c.rect(12, 17, 5, 14, '#7E1F2A').rect(13, 19, 3, 3, 'Y').ellipse(6, 17, 3, 3, '#A7B0BA').ellipse(22, 17, 3, 3, '#7C8590').rect(9, 4, 11, 4, '#7C8590').rect(9, 4, 11, 1, '#A7B0BA').rect(18, 8, 2, 6, '#7C8590').rect(13, 0, 4, 4, '#7E1F2A');
  c.rect(10, 12, 7, 2, 'g').rect(2, 7, 2, 19, 'W').rect(0, 25, 6, 1, 'Y').rect(2, 26, 2, 4, 'b');
}));
add(ENEMY + 'Huntmaster.png', teacher('#3F4F2C', '#2C391F', '#5C6B3A', c => {
  c.poly([[8, 9], [9, 3], [15, 1], [20, 4], [21, 12], [18, 6], [11, 6]], '#2C391F').rect(10, 12, 7, 3, '#5A3A22').line(9, 17, 20, 30, '#4A3A22');
  c.line(4, 8, 1, 14, 'h').line(1, 14, 1, 24, 'h').line(1, 24, 4, 30, 'h').line(4, 9, 4, 29, 'W').rect(20, 9, 1, 7, 'h').rect(22, 8, 1, 8, 'h').px(20, 8, 'c').px(22, 7, 'c');
}));
add(ENEMY + 'Guildmaster.png', teacher('#26222E', '#19161F', '#3E3749', c => {
  c.poly([[8, 12], [8, 5], [14, 2], [20, 5], [21, 13], [18, 7], [11, 7]], '#26222E').rect(10, 11, 7, 4, '#6E2430').rect(11, 9, 2, 1, 'y').rect(15, 9, 2, 1, 'y').poly([[21, 15], [27, 33], [20, 32]], '#19161F');
  c.line(4, 28, 1, 34, 'W').line(5, 28, 2, 34, 'w').line(24, 28, 27, 34, 'W').rect(16, 18, 2, 1, 'Y');
}));
add(ENEMY + 'HuntingDog.png', (() => {
  const c = new Cv(27, 18);
  c.rect(6, 6, 15, 6, '#4A3A2C').rect(6, 6, 15, 1, '#6B563F').ellipse(4, 6, 3, 3, '#4A3A2C').rect(0, 6, 3, 2, '#3A2C20').px(0, 6, 'k').px(4, 5, 'r').poly([[5, 3], [7, 0], [8, 4]], '#3A2C20');
  c.rect(7, 12, 2, 5, '#3A2C20').rect(10, 12, 2, 4, '#4A3A2C').rect(17, 12, 2, 5, '#3A2C20').rect(20, 11, 2, 5, '#4A3A2C').line(21, 6, 26, 2, '#4A3A2C').rect(7, 5, 2, 6, '#7E1F2A').px(7, 8, 'y');
  return c.outline('k');
})());
add(ENEMY + 'CommanderShield.png', (() => { const c = new Cv(13, 19); c.poly([[1, 1], [11, 1], [11, 12], [6, 17], [1, 12]], '#7C8590').rect(2, 2, 3, 10, '#A7B0BA').rect(5, 2, 2, 13, '#7E1F2A').rect(2, 7, 9, 2, '#7E1F2A').ellipse(6, 8, 1, 1, 'y'); return c.outline('k'); })());
add(ENEMY + 'Crystal.png', (() => { const c = new Cv(15, 23); c.poly([[7, 1], [11, 8], [10, 19], [4, 19], [3, 8]], '#6FA8F0').poly([[7, 1], [7, 19], [4, 19], [3, 8]], '#B8D8FF').line(7, 2, 7, 18, '#EAF4FF').rect(2, 19, 11, 3, '#4A4752').rect(2, 19, 11, 1, '#7C7884'); return c.outline('k'); })());
add(ENEMY + 'Crystal_Broken.png', (() => { const c = new Cv(15, 23); c.poly([[4, 19], [4, 15], [6, 17], [8, 13], [10, 19]], '#4E74A8').rect(2, 19, 11, 3, '#4A4752').rect(2, 19, 11, 1, '#7C7884').px(1, 18, '#6FA8F0').px(13, 18, '#6FA8F0'); return c.outline('k'); })());
add(ENEMY + 'ThrowingKnife.png', (() => { const c = new Cv(13, 5); c.rect(4, 2, 8, 1, 'W').rect(5, 1, 5, 1, 'w').rect(1, 1, 3, 3, 'b').rect(4, 0, 1, 5, 'Y'); return c.outline('k'); })());
add(MVP + 'Smoke.png', (() => { const c = new Cv(48, 48); for (const [x, y, r, k] of [[24, 24, 17, '#4A4652'], [12, 18, 10, '#5A5563'], [35, 17, 11, '#524D5A'], [16, 34, 11, '#524D5A'], [33, 34, 11, '#5A5563'], [24, 12, 9, '#625D6B'], [22, 26, 9, '#6B6675']]) c.ellipse(x, y, r, r, k); return c; })());
// ---------- The Bone Throne (předběžné) ----------
add(ENEMY + 'DarkLord.png', (() => { // kostěná koruna, dlouhý plášť, hůl s lebkou
  const c = new Cv(37, 47);
  c.poly([[10, 17], [27, 17], [33, 44], [26, 41], [21, 45], [16, 41], [11, 45], [5, 43]], '#241433').poly([[21, 17], [27, 17], [33, 44], [26, 41]], '#170C22');
  c.poly([[16, 18], [21, 18], [22, 40], [15, 40]], '#4B1E5E').rect(18, 18, 1, 22, '#6E2F88');
  c.ellipse(9, 20, 4, 4, '#3A2452').ellipse(28, 20, 4, 4, '#2B1A3F').rect(6, 18, 6, 1, '#D9D2BC').rect(25, 18, 6, 1, '#D9D2BC').px(6, 16, '#D9D2BC').px(9, 15, '#D9D2BC').px(28, 15, '#D9D2BC').px(31, 16, '#D9D2BC');
  c.rect(13, 7, 11, 9, '#D9D2BC').rect(14, 16, 9, 2, '#B8AF95').rect(22, 7, 2, 9, '#B8AF95').rect(14, 10, 3, 3, 'k').rect(19, 10, 3, 3, 'k').px(15, 11, '#7CFF8A').px(20, 11, '#7CFF8A').rect(17, 14, 2, 1, 'k');
  for (let x = 15; x < 22; x += 2) c.px(x, 16, 'k');
  c.rect(12, 5, 13, 2, '#C9BFA0').poly([[12, 5], [12, 0], [14, 4]], '#C9BFA0').poly([[17, 5], [18, 0], [20, 5]], '#C9BFA0').poly([[23, 4], [24, 0], [24, 5]], '#C9BFA0').px(18, 5, '#7CFF8A');
  c.rect(6, 23, 3, 7, '#3A2452').rect(5, 30, 4, 2, '#D9D2BC').rect(28, 23, 3, 7, '#2B1A3F').rect(28, 30, 4, 2, '#D9D2BC');
  c.rect(3, 8, 2, 37, '#5A4A3A').ellipse(3, 5, 3, 3, '#D9D2BC').px(2, 5, '#7CFF8A').px(4, 5, '#7CFF8A');
  return c.outline('k');
})());
add(ENEMY + 'SkullBolt.png', (() => { const c = new Cv(13, 9); c.ellipse(8, 4, 3, 3, '#D9D2BC').px(9, 3, 'k').px(9, 5, 'k').rect(1, 3, 4, 1, '#7CFF8A').rect(0, 5, 5, 1, '#4FBF63').rect(3, 4, 2, 1, '#B6FFBE'); return c.outline('k'); })());
add(DNG + 'Throne.png', (() => {
  const c = new Cv(37, 41);
  c.rect(9, 6, 19, 30, '#B8AF95').rect(12, 9, 13, 20, '#3A1530').rect(12, 9, 13, 2, '#260C20').rect(9, 6, 2, 30, '#D9D2BC').rect(26, 6, 2, 30, '#8F866E');
  c.rect(5, 24, 6, 12, '#D9D2BC').rect(26, 24, 6, 12, '#8F866E').rect(9, 29, 19, 4, '#5A2348').rect(7, 36, 23, 4, '#8F866E').rect(7, 36, 23, 1, '#D9D2BC');
  for (const x of [9, 14, 18, 22, 27]) c.poly([[x - 1, 7], [x, 0], [x + 1, 7]], '#D9D2BC');
  for (const [x, y] of [[7, 26], [29, 26], [18, 10]]) c.ellipse(x, y, 2, 2, '#EFE9D6').px(x - 1, y, 'k').px(x + 1, y, 'k');
  return c.outline('k');
})());
add(DNG + 'Chasm.png', (() => { const c = new Cv(15, 15); c.rect(0, 0, 15, 15, '#050308').px(4, 6, '#0E0A16').px(10, 11, '#0E0A16'); return c; })());
add(DNG + 'ChasmEdge.png', (() => { const c = new Cv(15, 15); c.rect(0, 0, 15, 15, '#050308').rect(0, 0, 15, 4, '#3B3348').rect(0, 4, 15, 3, '#241E2E').rect(0, 7, 15, 2, '#130F1A'); for (const x of [2, 6, 11]) c.rect(x, 1, 1, 7, '#130F1A'); return c; })());
add(DNG + 'CrackedCell.png', (() => { const c = new Cv(15, 15); c.line(1, 2, 6, 6, '#0A0710').line(6, 6, 4, 13, '#0A0710').line(6, 6, 13, 4, '#0A0710').line(9, 5, 12, 12, '#0A0710').line(5, 10, 9, 14, '#0A0710').px(7, 7, '#0A0710').px(2, 3, '#C24A3A').px(8, 6, '#C24A3A').px(5, 11, '#C24A3A'); return c; })());
add(DNG + 'BoneSpikes.png', (() => { const c = new Cv(21, 21); for (const [x, h] of [[3, 9], [7, 15], [11, 19], [15, 14], [18, 8]]) c.poly([[x - 2, 20], [x, 20 - h], [x + 2, 20]], '#D9D2BC').line(x + 1, 19, x, 21 - h, '#8F866E'); return c.outline('k'); })());
add(DNG + 'RisenRock.png', (() => { const c = new Cv(17, 23); c.poly([[1, 21], [2, 8], [6, 2], [12, 3], [15, 10], [15, 21]], '#5B5468').poly([[10, 3], [12, 3], [15, 10], [15, 21], [10, 21]], '#3F394B').line(3, 8, 7, 3, '#8A8299').line(5, 12, 9, 17, '#2B2634').rect(1, 21, 15, 1, '#2B2634'); return c.outline('k'); })());
const THRONE_TONE = [[0, 0, 0, 0], [20, 38, 30, 34], [26, 52, 42, 46], [36, 78, 66, 68], [41, 90, 77, 78], [70, 128, 114, 110], [255, 236, 226, 214]];
add(DNG + 'ThroneTiles.png', themedTiles(THRONE_TONE));
add(DNG + 'ThronePillar.png', (() => {
  const c = new Cv(60, 60);
  for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) {
    const b = stoneBlock(k, r);
    for (let y = 0; y < 15; y++) for (let x = 0; x < 15; x++) {
      const v = b.get(x, y); if (v[3] !== 255 || v[0] + v[1] + v[2] === 0) continue;
      const g = (v[0] + v[1] + v[2]) / 3; b.d.set([Math.min(255, Math.round(g * 1.18 + 18)), Math.min(255, Math.round(g * 1.1 + 14)), Math.round(g * 0.92 + 6), 255], (y * 15 + x) * 4);
    }
    c.blit(b, k * 15, r * 15);
  }
  return c;
})());
add(DNG + 'ThroneDecor.png', (() => {
  const c = new Cv(60, 15);
  for (const [x, y] of [[4, 10], [9, 8], [11, 12]]) c.ellipse(x, y, 2, 2, '#C9BFA0').px(x - 1, y, 'k').px(x + 1, y, 'k'); // lebky
  c.line(17, 11, 26, 5, '#B8AF95').line(18, 5, 25, 12, '#B8AF95').px(16, 11, '#D9D2BC').px(27, 5, '#D9D2BC'); // kosti
  c.ring(37, 7, 6, 6, 1, '#4FBF63').ring(37, 7, 4, 4, 1, '#2F7A3E').line(37, 2, 37, 12, '#2F7A3E').line(32, 7, 42, 7, '#2F7A3E'); // znak nekromanta
  c.line(47, 3, 51, 7, '#1C151A').line(51, 7, 49, 13, '#1C151A').line(51, 7, 56, 9, '#1C151A');
  return c;
})());
// ---------- Příběh: deník a komiks 160x90 (předběžné) ----------
const STORY = 'Assets/Textury/Story/';
add(DNG + 'Diary.png', (() => { const c = new Cv(13, 13); c.rect(2, 2, 9, 9, '#7A3B22').rect(2, 2, 2, 9, '#54240F').rect(5, 4, 5, 1, '#D9B84A').rect(5, 6, 4, 1, '#D9B84A').rect(3, 11, 8, 1, '#E8DDB0').px(10, 6, '#D9B84A'); return c.outline('k'); })());
/** Plátno komiksu: poloprůhledné barvy se na rozdíl od spritů míchají s tím, co je pod nimi (záře). */
class Scene extends Cv {
  px(x, y, c, a) {
    x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= this.w || y >= this.h) return this;
    const v = rgba(c, a), k = v[3] / 255, i = (y * this.w + x) * 4;
    for (let j = 0; j < 3; j++) this.d[i + j] = Math.round(this.d[i + j] * (1 - k) + v[j] * k);
    this.d[i + 3] = 255; return this;
  }
}
const comic = (sky, draw) => { const c = new Scene(160, 90); c.rect(0, 0, 160, 90, sky); draw(c); return c; };
/** Obrázek vložený k-krát zvětšený, šedý = nemrtvý nebo ve tmě. */
const big = (c, o, x, y, k, dim) => { for (let j = 0; j < o.h; j++) for (let i = 0; i < o.w; i++) { const v = o.get(i, j); if (v[3] > 0) for (let b = 0; b < k; b++) for (let a = 0; a < k; a++) { const px = x + i * k + a, py = y + j * k + b; if (px >= 0 && py >= 0 && px < c.w && py < c.h) c.d.set([v[0] * (dim || 1), v[1] * (dim || 1), v[2] * (dim || 1), 255], (py * c.w + px) * 4); } } };
const heroArt = { Thief: 'Assets/Textury/zlodej/SR.png', Knight: 'Assets/Textury/rytir/KR.png', Mage: 'Assets/Textury/mag/R.png', Archer: 'Assets/Textury/lukostrelec/R.png' };
const heroCache = {};
/** Zloděj je uložený zvětšený (370x), proto se zmenší zpátky na 10 px šířky. */
const heroPic = n => heroCache[n] || (heroCache[n] = (() => {
  const o = out[heroArt[n]] || readPng(path.join(ROOT, heroArt[n])), k = Math.max(1, Math.round(o.w / 10)); if (k === 1) return o;
  const c = new Cv(Math.floor(o.w / k), Math.floor(o.h / k)); for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) c.d.set(o.get(Math.floor((x + 0.5) * k), Math.floor((y + 0.5) * k)), (y * c.w + x) * 4); return c;
})());
const brickWall = (c, y0, y1, a, b) => { c.rect(0, y0, 160, y1 - y0, a); for (let y = y0, r = 0; y < y1; y += 7, r++) { c.rect(0, y, 160, 1, b); for (let x = (r % 2) * 9; x < 160; x += 18) c.rect(x, y, 1, 7, b); } };
const mapPic = (c, x, y) => { c.rect(x, y, 13, 9, '#E8DDB0').rect(x, y, 13, 1, '#C9B27A').line(x + 2, y + 6, x + 6, y + 3, '#A03A20').line(x + 6, y + 3, x + 9, y + 5, '#A03A20').px(x + 10, y + 5, '#A03A20').px(x + 11, y + 6, '#A03A20').px(x + 11, y + 4, '#A03A20'); };
for (const [n, t, wall, dark, glow] of [['Thief', 'Guildmaster', '#2A211C', '#1C1512', '#C2742A'], ['Knight', 'Commander', '#3A3E46', '#2A2D33', '#B8925A'], ['Mage', 'Archmage', '#2C2244', '#1E1730', '#6FA8F0'], ['Archer', 'Huntmaster', '#26321E', '#1A2314', '#D9B84A']])
  add(STORY + 'Teacher_' + n + '.png', comic(wall, c => {
    brickWall(c, 0, 66, wall, dark); c.rect(0, 66, 160, 24, dark).rect(0, 66, 160, 1, 'k');
    c.ellipse(80, 26, 13, 15, glow, 70).ellipse(80, 26, 8, 10, glow, 120).rect(78, 26, 4, 8, '#E8DDB0').poly([[78, 26], [80, 18], [83, 26]], '#FFD27A');
    big(c, out[ENEMY + t + '.png'], 14, 8, 2); const h = heroPic(n), k = 2; big(c, h, 122 - Math.round(h.w * k / 2), 82 - h.h * k, k); mapPic(c, 74, 48); c.rect(70, 52, 5, 3, 's');
  }));
add(STORY + 'House.png', comic('#1B2440', c => {
  setSeed(9); for (let i = 0; i < 40; i++) c.px(Math.floor(rnd() * 160), Math.floor(rnd() * 45), '#8A94B8'); c.ellipse(134, 16, 8, 8, '#E8E2C8').ellipse(131, 14, 7, 7, '#1B2440');
  c.poly([[0, 62], [40, 54], [110, 58], [160, 52], [160, 90], [0, 90]], '#16201A');
  c.poly([[40, 34], [66, 12], [100, 34]], '#3A2418').line(40, 34, 66, 12, '#5A3A22').rect(46, 34, 48, 36, '#4A3A2C').rect(46, 34, 48, 2, '#2B2018'); for (let x = 52; x < 94; x += 7) c.rect(x, 36, 1, 34, '#3A2D22');
  c.rect(64, 48, 13, 22, 'k').rect(64, 48, 13, 1, '#6B4A2B').line(75, 49, 80, 68, '#6B4A2B', 2).rect(51, 42, 8, 8, '#0E0B0A').line(51, 42, 58, 49, '#6B4A2B').rect(83, 42, 7, 8, '#0E0B0A').poly([[70, 18], [78, 25], [72, 27]], '#120D0A');
  big(c, out[VIL + 'VillageWell.png'] || well('#8A8A8A', '#5A5A5A', '#24466A'), 112, 50, 1); c.poly([[70, 70], [78, 70], [96, 90], [50, 90]], '#2A3226');
}));
add(STORY + 'Ring.png', comic('#0B090D', c => {
  for (let i = 0; i < 6; i++) { const y = 26 + i * 11, w = 60 + i * 20; c.rect(80 - w / 2, y, w, 11, ['#4A4450', '#3E3944', '#322E38', '#27232C', '#1C1921', '#131016'][5 - i]).rect(80 - w / 2, y, w, 2, ['#6E6678', '#5C5566', '#4A4452', '#3A3541', '#2B2731', '#1E1B23'][5 - i]); }
  c.ellipse(80, 72, 24, 12, '#D9B84A', 40).ellipse(80, 72, 15, 8, '#D9B84A', 80).ring(80, 71, 8, 5, 2, '#D9B84A').ring(80, 70, 8, 5, 1, '#FFF0B0').px(74, 68, 'W').rect(78, 64, 4, 3, '#6FA8F0').px(79, 64, 'W');
}));
for (const who of Object.keys(heroArt)) add(STORY + 'Dark_' + who + '.png', comic('#08060A', c => {
  c.poly([[50, 0], [110, 0], [150, 90], [10, 90]], '#15111A').poly([[62, 0], [98, 0], [124, 90], [36, 90]], '#1E1826');
  for (const [x, y, r, col] of [[24, 30, 2, '#FF3A2A'], [140, 42, 2, '#FF3A2A'], [18, 62, 1, '#FFD24A'], [148, 20, 1, '#FFD24A'], [66, 14, 1, '#7CFF8A'], [92, 22, 1, '#7CFF8A']]) c.ellipse(x, y, r, r, col).ellipse(x + 6 + r, y, r, r, col);
  c.ellipse(80, 66, 26, 20, '#C2742A', 45).ellipse(80, 66, 15, 13, '#E8A24A', 60); big(c, heroPic(who), 72, 48, 2, 0.35);
}));
add(STORY + 'End_Fall.png', comic('#1A1016', c => {
  brickWall(c, 0, 60, '#2C2026', '#1E151A'); c.rect(0, 60, 160, 30, '#3A2F34'); big(c, out[DNG + 'Throne.png'], 104, -2, 2); big(c, out[ENEMY + 'DarkLord.png'].copy(), 34, 12, 1, 0.8);
  c.ellipse(52, 40, 30, 26, '#7CFF8A', 45).line(52, 0, 46, 60, '#B6FFBE').line(46, 24, 26, 44, '#7CFF8A').line(48, 30, 78, 52, '#7CFF8A').line(20, 90, 40, 62, 'k').line(40, 62, 62, 90, 'k').line(62, 62, 96, 88, 'k');
  for (const [x, y] of [[14, 20], [84, 14], [96, 44], [20, 70], [78, 74]]) c.poly([[x, y], [x + 5, y - 3], [x + 8, y + 3], [x + 3, y + 6]], '#6E6066');
}));
add(STORY + 'End_Rest.png', comic('#121018', c => {
  brickWall(c, 0, 48, '#1E1A26', '#15121B'); c.rect(0, 48, 160, 42, '#262130'); c.poly([[70, 0], [92, 0], [128, 90], [34, 90]], '#FFF0C0', 26);
  for (const [x, y, k] of [[8, 58, 1], [46, 66, 2], [98, 56, 1], [122, 72, 1], [76, 54, 1]]) big(c, out[ENEMY + 'Bones.png'], x, y, k, 0.85); mapPic(c, 88, 76); c.rect(30, 40, 2, 30, '#8A5A2B').rect(26, 46, 10, 2, '#8A5A2B');
}));
for (const who of Object.keys(heroArt)) add(STORY + 'End_Morning_' + who + '.png', comic('#F0B070', c => {
  c.rect(0, 0, 160, 22, '#7FA0C8').rect(0, 22, 160, 14, '#C8A8A0').rect(0, 36, 160, 14, '#F0B070').ellipse(80, 50, 20, 20, '#FFE9A8').ellipse(80, 50, 30, 28, '#FFE9A8', 60).poly([[0, 56], [50, 50], [120, 54], [160, 48], [160, 90], [0, 90]], '#4A6A34');
  c.rect(0, 0, 30, 90, '#120D0A').rect(130, 0, 30, 90, '#120D0A').rect(0, 0, 160, 9, '#120D0A').rect(30, 9, 3, 81, '#3A2418').rect(127, 9, 3, 81, '#3A2418').poly([[34, 90], [60, 72], [100, 72], [126, 90]], '#2B2430').rect(60, 72, 40, 2, '#5C5566'); big(c, heroPic(who), 72, 42, 2, 0.45);
}));
add(STORY + 'End_Village.png', comic('#8FB8D8', c => {
  c.poly([[0, 52], [60, 44], [160, 50], [160, 90], [0, 90]], '#5C8A2E').poly([[4, 30], [26, 12], [50, 30]], '#7A3B22').rect(9, 30, 36, 26, '#C9B27A').rect(22, 40, 9, 16, '#54240F').poly([[112, 28], [134, 8], [158, 28]], '#4A4F66').rect(117, 28, 36, 28, '#B8AF95').rect(130, 40, 9, 16, '#3A2418');
  ['Tracker', 'Fence', 'OldKnight', 'Bowman', 'Mage', 'Guard', 'Disenchanter'].forEach((n, i) => { const o = out[VIL + n + '.png']; if (o) big(c, o, 2 + i * 21 + (i > 3 ? 6 : 0), 44 + (i % 2) * 5, 1); }); const pr = out[VIL + 'Priest.png']; big(c, pr, 70, 40, 2); c.rect(98, 62, 9, 24, '#E8DDB0'); for (let y = 64; y < 85; y += 3) c.rect(99, y, 7, 1, '#6B4A2B');
}));
add(STORY + 'End_Well.png', comic('#2E3A5C', c => {
  c.rect(0, 40, 160, 50, '#2A3A26').ellipse(80, 66, 46, 22, '#5A5E66').ellipse(80, 60, 46, 20, '#8A8F98').ellipse(80, 60, 36, 14, '#0C0F18').ellipse(80, 63, 26, 8, '#1C2E4A').rect(56, 62, 14, 1, '#4A6A9A').rect(84, 66, 12, 1, '#4A6A9A');
  mapPic(c, 74, 34); c.line(70, 26, 72, 32, '#8A94B8').line(90, 24, 88, 31, '#8A94B8').line(80, 22, 80, 29, '#8A94B8'); setSeed(4); for (let i = 0; i < 30; i++) c.px(Math.floor(rnd() * 160), Math.floor(rnd() * 34), '#B8C2E0');
}));
add(ENEMY + 'WormTrail.png', (() => { const c = new Cv(19, 11); c.ellipse(9, 6, 8, 3, 'A').ellipse(8, 5, 6, 2, 'a').px(4, 4, 't').px(10, 3, 't').px(13, 6, 't').line(3, 7, 14, 7, 'V').px(7, 5, 'V'); return c.outline('V'); })());
add(ENEMY + 'ImpMark.png', (() => { const c = new Cv(17, 17); c.ring(8, 8, 7, 7, 1, '#FF7A2E').line(8, 2, 4, 13, '#FFC05A').line(4, 13, 14, 6, '#FFC05A').line(14, 6, 2, 6, '#FFC05A').line(2, 6, 12, 13, '#FFC05A').line(12, 13, 8, 2, '#FFC05A'); return c; })());
add(MVP + 'Zone.png', (() => { const c = new Cv(64, 64); c.ellipse(31.5, 31.5, 31, 31, '#FFFFFF'); return c; })());
add(DNG + 'TorchOut.png', (() => { const c = new Cv(9, 20); c.rect(4, 8, 1, 9, 'U').rect(2, 17, 5, 1, 'u').rect(1, 18, 7, 1, 'U').rect(2, 6, 5, 2, 'u').rect(3, 5, 3, 1, 'V'); return c.outline('k'); })());
add(DNG + 'TorchLit.png', (() => { const c = new Cv(9, 20); c.rect(4, 8, 1, 9, 'U').rect(2, 17, 5, 1, 'u').rect(1, 18, 7, 1, 'U').rect(2, 6, 5, 2, 'u'); c.rect(2, 3, 5, 3, 'o').rect(3, 1, 3, 4, '#FF9A3C').rect(4, 0, 1, 4, 'y').px(4, 4, 'c'); return c.outline('k'); })());
add(UI + 'Status_Curse.png', (() => { const c = new Cv(9, 9); c.rect(2, 0, 5, 5, '#C08BFF').rect(3, 5, 3, 2, '#C08BFF').px(3, 2, 'k').px(5, 2, 'k').px(4, 4, 'k').line(0, 8, 8, 8, '#7C4FC0').px(4, 7, '#7C4FC0'); return c; })());
add(ITEMS + 'ShadowBlade.png', item(1, [
  '........w......', '.......wU......', '......wUU......', '......UUK......', '.....wUUK......', '.....UUK.......', '.....UK........', '.....UK........', '....PPPPP......', '......K........', '......K........', '......p........',
]));
add(ITEMS + 'ShadowBow.png', bow('U', 'K', 'p'));
add(ITEMS + 'ShadowStaff.png', staff('U', 'P', 'p'));
add(ITEMS + 'CultHood.png', item(5, ['......mmm......', '.....mmmmm.....', '....mmMMMmm....', '....mm...mm....', '....m.....m....']));
add(ITEMS + 'CultMail.png', item(3, ['....mm...mm....', '...mmUmmmUmm...', '...mUUwYwUUm...', '....mUUYUUm....', '....mUwUwUm....', '....mUUwUUm....', '....mUwUwUm....', '....YYYYYYY....']));
add(ITEMS + 'CultGreaves.png', item(4, ['....YYYYYYY....', '....mUUwUUm....', '....mUU.UUm....', '....wUw.wUw....', '....mUY.YUm....', '....mUU.UUm....', '....wUw.wUw....', '....UUU.UUU....']));
add(ITEMS + 'DarkVial.png', item(2, ['......BBB......', '......uUu......', '......uUu......', '.....uPPPu.....', '....uPPpPPu....', '....uPpPPPu....', '....uPPPPPu....', '.....uuuuu.....']));
add(ITEMS + 'BlackBread.png', item(5, ['.....ttttt.....', '....tTtTtTt....', '...tTTtTtTTt...', '...TTTTTTTTT...', '....VVVVVVV....']));
add(ITEMS + 'Lantern.png', item(1, ['......uuu......', '.....u...u.....', '......uuu......', '.....uUUUu.....', '....uyyyyyu....', '....uyccoyu....', '....uyccoyu....', '....uyoooyu....', '.....uUUUu.....', '....uuuuuuu....']));
// Podlaha kaple: Tobiasovy dlaždice ve studeném fialovém tónu. Tmu dělá světlo ve hře, tak nesmí být černá sama o sobě.
const CHAPEL_TONE = [[0, 0, 0, 0], [20, 40, 34, 48], [26, 54, 46, 64], [36, 80, 69, 94], [41, 92, 80, 107], [70, 128, 114, 146], [255, 232, 224, 242]];
add(DNG + 'ChapelTiles.png', themedTiles(CHAPEL_TONE));
add(DNG + 'ChapelPillar.png', (() => {
  const c = new Cv(60, 60);
  for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) {
    const b = stoneBlock(k, r);
    for (let y = 0; y < 15; y++) for (let x = 0; x < 15; x++) {
      const v = b.get(x, y); if (v[3] !== 255 || v[0] + v[1] + v[2] === 0) continue;
      const g = (v[0] + v[1] + v[2]) / 3; b.d.set([Math.round(g * 0.95 + 8), Math.round(g * 0.82 + 4), Math.min(255, Math.round(g * 1.12 + 14)), 255], (y * 15 + x) * 4);
    }
    c.blit(b, k * 15, r * 15);
  }
  return c;
})());
add(DNG + 'ChapelDecor.png', (() => {
  const c = new Cv(60, 15);
  for (const [x, h] of [[3, 4], [6, 6], [10, 3], [12, 5]]) c.rect(x, 13 - h, 1, h, 'c').px(x, 12 - h, 'y').px(x, 13, 'C'); // svíčky
  c.ellipse(22, 8, 5, 3, '#3B3343').ellipse(21, 8, 3, 2, '#2A2430').px(26, 4, '#3B3343').px(18, 12, '#3B3343'); // popel
  c.ring(37, 7, 6, 6, 1, '#8E3BC0').line(37, 1, 33, 12, '#6C2A94').line(33, 12, 43, 5, '#6C2A94').line(43, 5, 31, 5, '#6C2A94').line(31, 5, 41, 12, '#6C2A94').line(41, 12, 37, 1, '#6C2A94'); // kruh kultu
  c.line(47, 2, 50, 6, '#241D2E').line(50, 6, 49, 9, '#241D2E').line(49, 9, 54, 13, '#241D2E').line(50, 6, 55, 5, '#241D2E');
  return c;
})());
// Ozdoby na podlahu (průhledné pozadí): kořeny, tráva ve spárách, náhrobní deska, prasklina.
add(DNG + 'CryptDecor.png', (() => {
  const c = new Cv(60, 15), root = '#5B4A34', rootLight = '#6F5B40';
  c.line(0, 11, 5, 8, root).line(5, 8, 10, 9, rootLight).line(10, 9, 14, 5, root).line(6, 8, 8, 3, root).line(3, 9, 4, 13, rootLight).px(8, 2, 'e').px(9, 3, 'e').px(4, 14, 'E').px(13, 5, 'E');
  for (const [x, y] of [[18, 4], [19, 5], [21, 10], [22, 9], [25, 6], [26, 7], [27, 12], [20, 12]]) c.px(x, y, 'e').px(x, y + 1, 'E');
  c.rect(33, 1, 9, 13, '#8D9688').rect(33, 1, 9, 1, '#B7C0B1').rect(33, 13, 9, 1, '#4B524A').rect(41, 1, 1, 13, '#5E665B').rect(37, 3, 1, 5, '#5E665B').rect(35, 5, 5, 1, '#5E665B').rect(35, 10, 5, 1, '#6F776B').px(34, 12, 'e').px(35, 13, 'e');
  c.line(47, 2, 50, 6, '#3A413A').line(50, 6, 49, 9, '#3A413A').line(49, 9, 54, 13, '#3A413A').line(50, 6, 55, 5, '#3A413A');
  return c;
})());

// ---------- Výstup ----------
const materials = [
  ['RatFur', '#90715C', 'rag'], ['BatWing', '#8A638A', 'rag'], ['SnakeFang', '#EBDCB2', 'fang'],
  ['DogHide', '#AD693B', 'rag'], ['SpiderSilk', '#D6D9E5', 'rag'], ['ToadBile', '#95BE50', 'drop'],
  ['GuardBone', '#DCCBA2', 'fang'], ['BoneArrowhead', '#9DB2BC', 'stone'], ['SlimeGel', '#67B67A', 'drop'],
  ['GhostAsh', '#9AAFC6', 'stone'], ['GraveIron', '#736E83', 'stone'], ['MimicTooth', '#F6DB8F', 'fang'],
  ['ShadowCloth', '#705A91', 'rag'], ['WaxSeal', '#C45666', 'drop'], ['Brimstone', '#EBA44B', 'stone'],
  ['StoneCore', '#91ADCA', 'stone'], ['WormChitin', '#B77590', 'fang'],
];
for (const [name, color, shape] of materials) {
  const c = new Cv(15, 15);
  if (shape === 'rag') c.poly([[2, 5], [6, 2], [12, 3], [10, 7], [12, 11], [7, 10], [4, 12]], color).line(4, 5, 9, 4, '#D3B597');
  else if (shape === 'fang') c.poly([[3, 3], [11, 3], [10, 6], [7, 9], [4, 12], [5, 7]], color).line(4, 4, 8, 4, '#FFFFFF');
  else if (shape === 'drop') c.poly([[7, 2], [10, 6], [12, 9], [10, 12], [4, 12], [2, 9], [4, 6]], color).px(5, 8, '#EEEECC');
  else c.poly([[2, 7], [6, 3], [11, 4], [13, 9], [10, 12], [4, 11]], color).line(4, 7, 7, 4, '#C7AD9E');
  add(ITEMS + name + '.png', c.outline('k'));
}
add(ITEMS + 'WorkshopBomb.png', (() => {
  const c = new Cv(15, 15);
  c.ellipse(6.5, 8, 4.5, 4.5, '#434557').ellipse(5, 7, 1.5, 1.5, '#83859F');
  c.line(8, 4, 10, 2, '#BF9761').px(11, 2, '#F1B348').px(12, 1, '#FFD988');
  return c.outline('k');
})());
add(DNG + 'TrapBell.png', (() => {
  const c = new Cv(15, 15);
  c.line(0, 9, 14, 9, '#97764D').poly([[5, 6], [6, 3], [9, 3], [10, 6], [11, 8], [4, 8]], '#D8AB53')
    .px(7, 9, '#FFD586').px(7, 10, '#B27A39').line(7, 3, 7, 1, '#967048');
  return c.outline('k');
})());
add(DNG + 'RockfallPlate.png', (() => {
  const c = new Cv(15, 15);
  c.poly([[2, 4], [12, 4], [13, 11], [1, 11]], '#837F84').line(3, 10, 6, 6, '#514954')
    .line(6, 6, 9, 9, '#514954').line(9, 9, 11, 6, '#514954').px(3, 4, '#AD9E92');
  return c.outline('k');
})());
add(DNG + 'ChestKey.png', (() => {
  const c = new Cv(13, 15);
  c.ring(4, 5, 3, 3, 1.5, '#EBC367').line(6, 7, 10, 11, '#D39F47', 2)
    .px(10, 9, '#F1CF78').px(12, 10, '#D39F47');
  return c.outline('k');
})());
add(ENEMY + 'Pickpocket.png', (() => {
  const c = new Cv(19, 26);
  c.poly([[4, 8], [5, 3], [8, 1], [13, 3], [15, 8], [13, 11], [5, 11]], '#68445A')
    .rect(5, 7, 7, 4, '#322838').px(8, 8, '#DBCFA7').px(10, 8, '#DBCFA7');
  c.poly([[6, 11], [13, 11], [15, 19], [6, 20], [3, 18]], '#454254')
    .rect(6, 16, 8, 2, '#735141').px(7, 16, '#C99852').rect(6, 20, 2, 4, '#382E3C').rect(11, 20, 2, 4, '#382E3C');
  c.poly([[13, 14], [16, 13], [18, 18], [17, 22], [13, 22], [12, 18]], '#987149').line(13, 16, 16, 15, '#D2AD74');
  return c.outline('k');
})());

function main() {
  let prev = []; try { prev = JSON.parse(fs.readFileSync(MANIFEST, 'utf8')); } catch (e) { /* první běh */ }
  const written = [], skipped = [];
  for (const [rel, cv] of Object.entries(out)) {
    const full = path.join(ROOT, rel);
    if (fs.existsSync(full) && !prev.includes(rel)) { skipped.push(rel); continue; }
    fs.mkdirSync(path.dirname(full), { recursive: true });
    fs.writeFileSync(full, cv.png()); written.push(rel);
  }
  fs.writeFileSync(MANIFEST, JSON.stringify(written.sort(), null, 2) + '\n');
  // kontaktní listy x6 po skupinách
  const groups = { enemies: ENEMY, items_ui: [ITEMS, UI], dungeon_village: [DNG, VIL], player_fx: [MVP, KNIGHT, 'Assets/Textury/mag/', 'Assets/Textury/lukostrelec/'] };
  fs.mkdirSync(path.join(__dirname, 'preview'), { recursive: true });
  for (const [name, prefixes] of Object.entries(groups)) {
    const list = Object.entries(out).filter(([rel]) => [].concat(prefixes).some(p => rel.startsWith(p)) && (rel.includes('Background') ? false : true));
    const scale = 6, pad = 4; let x = pad, y = pad, rowH = 0; const maxW = 1400; const placed = [];
    for (const [, cv] of list) { const w = cv.w * scale, h = cv.h * scale; if (x + w + pad > maxW) { x = pad; y += rowH + pad; rowH = 0; } placed.push([cv, x, y]); x += w + pad; rowH = Math.max(rowH, h); }
    const sheet = new Cv(maxW, y + rowH + pad); sheet.rect(0, 0, sheet.w, sheet.h, '#3A3A3A');
    for (const [cv, px, py] of placed) for (let yy = 0; yy < cv.h; yy++) for (let xx = 0; xx < cv.w; xx++) { const v = cv.get(xx, yy); if (v[3] > 0) for (let sy = 0; sy < scale; sy++) for (let sx = 0; sx < scale; sx++) sheet.d.set([v[0], v[1], v[2], 255], ((py + yy * scale + sy) * sheet.w + px + xx * scale + sx) * 4); }
    fs.writeFileSync(path.join(__dirname, 'preview', name + '.png'), sheet.png());
  }
  console.log('zapsáno ' + written.length + ', přeskočeno (existující, nepřepsáno) ' + skipped.length);
  if (skipped.length) console.log(skipped.join('\n'));
}
if (require.main === module) main();
module.exports = { out, Cv, readPng };
