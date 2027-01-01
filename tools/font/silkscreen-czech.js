// Přidá do pixelového fontu Silkscreen písmena, která v něm chybí a čeština je potřebuje: č ď ě ň ř ť ů (malá i velká).
// Vstup:  tools/font/Silkscreen-Regular.ttf (Google Fonts, licence OFL viz OFL.txt vedle)
// Výstup: Assets/Fonts/SilkscreenCzech.ttf + Assets/Fonts/OFL.txt
// Spuštění z kořene repa: node tools/font/silkscreen-czech.js
// Font je kreslený na mřížce 125 jednotek (1 px), velká a malá písmena vypadají stejně. Háček se bere z Š (4 px široká písmena)
// a z Ž (3 px široká), kroužek na Ů je nakreslený tady: font nad Å dává taky háček, takže by se Ů a „U s háčkem“ nerozlišily.
'use strict';
const fs = require('fs'), path = require('path');
const PX = 125;
const root = path.join(__dirname, '..', '..');
const src = fs.readFileSync(path.join(__dirname, 'Silkscreen-Regular.ttf'));

// ---------- čtení ----------
const tables = {};
for (let i = 0, n = src.readUInt16BE(4); i < n; i++) {
  const o = 12 + i * 16;
  tables[src.toString('latin1', o, o + 4)] = Buffer.from(src.subarray(src.readUInt32BE(o + 8), src.readUInt32BE(o + 8) + src.readUInt32BE(o + 12)));
}
const numGlyphs = tables.maxp.readUInt16BE(4);
if (tables.head.readInt16BE(50) !== 0) throw new Error('čekám krátký formát loca');
const loca = i => tables.loca.readUInt16BE(i * 2) * 2;
const advance = g => tables.hmtx.readUInt16BE(g * 4);

function readCmap(t) {
  const map = {};
  for (let i = 0; i < t.readUInt16BE(2); i++) {
    const off = t.readUInt32BE(8 + i * 8);
    if (t.readUInt16BE(off) !== 4) continue;
    const segs = t.readUInt16BE(off + 6) / 2;
    for (let s = 0; s < segs; s++) {
      const end = t.readUInt16BE(off + 14 + s * 2), start = t.readUInt16BE(off + 16 + segs * 2 + s * 2);
      const delta = t.readInt16BE(off + 16 + segs * 4 + s * 2), pos = off + 16 + segs * 6 + s * 2, range = t.readUInt16BE(pos);
      for (let c = start; c <= end && c !== 0xffff; c++) {
        let g = range ? t.readUInt16BE(pos + range + (c - start) * 2) : (c + delta) & 0xffff;
        if (range && g) g = (g + delta) & 0xffff;
        if (g) map[c] = g;
      }
    }
  }
  return map;
}
const cmap = readCmap(tables.cmap);

/** Kontury jednoduchého glyfu jako pole bodů [x, y]. Všechny body fontu leží na křivce (samé rovné čáry). */
function contours(ch) {
  const b = tables.glyf;
  let p = loca(cmap[ch.codePointAt(0)]);
  const count = b.readInt16BE(p);
  if (count < 0) throw new Error(ch + ' je složený glyf');
  p += 10;
  const ends = [];
  for (let i = 0; i < count; i++, p += 2) ends.push(b.readUInt16BE(p));
  p += 2 + b.readUInt16BE(p);
  const n = ends[count - 1] + 1, flags = [];
  while (flags.length < n) { const f = b[p++]; flags.push(f); if (f & 8) for (let r = b[p++]; r > 0; r--) flags.push(f); }
  if (flags.some(f => !(f & 1))) throw new Error(ch + ' má oblouky');
  const axis = (short, same) => {
    const res = [];
    let v = 0;
    for (const f of flags) {
      if (f & short) { const d = b[p++]; v += f & same ? d : -d; } else if (!(f & same)) { v += b.readInt16BE(p); p += 2; }
      res.push(v);
    }
    return res;
  };
  const xs = axis(2, 16), ys = axis(4, 32);
  return ends.map((e, i) => { const res = []; for (let k = i ? ends[i - 1] + 1 : 0; k <= e; k++) res.push([xs[k], ys[k]]); return res; });
}

// ---------- nové glyfy ----------
const above = cs => cs.filter(c => Math.min(...c.map(q => q[1])) >= 5 * PX); // jen znaménko nad písmenem (velká písmena mají 5 px)
const shift = (cs, dx) => cs.map(c => c.map(([x, y]) => [x + dx * PX, y]));
/** Čtverečky zapsané textem; řádek 0 je nahoře, y = výška spodní hrany posledního řádku v px. */
function pixels(rows, x0, y0) {
  const res = [];
  rows.forEach((row, r) => [...row].forEach((c, i) => {
    if (c !== '#') return;
    const x = (x0 + i) * PX, y = (y0 + rows.length - 1 - r) * PX;
    res.push([[x, y], [x, y + PX], [x + PX, y + PX], [x + PX, y]]);
  }));
  return res;
}
const wide = above(contours('Š')), narrow = above(contours('Ž'));
const ring = pixels(['.##.', '#..#', '.##.'], 1, 6);
const added = [
  ['Čč', 'C', wide], ['Ďď', 'D', wide], ['Řř', 'R', wide],
  ['Ěě', 'E', narrow], ['Ťť', 'T', narrow], ['Ňň', 'N', shift(narrow, 1)],
  ['Ůů', 'U', ring],
];

function simpleGlyph(cs) {
  const pts = cs.flat(), xs = pts.map(q => q[0]), ys = pts.map(q => q[1]);
  const b = Buffer.alloc(10 + cs.length * 2 + 2 + pts.length * 5);
  let p = 0;
  for (const v of [cs.length, Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)]) p = b.writeInt16BE(v, p);
  let end = -1;
  for (const c of cs) p = b.writeUInt16BE(end += c.length, p);
  p = b.writeUInt16BE(0, p); // bez hintovacích instrukcí
  for (let i = 0; i < pts.length; i++) p = b.writeUInt8(1, p); // bod na křivce, souřadnice 16 bitů
  for (const list of [xs, ys]) { let last = 0; for (const v of list) { p = b.writeInt16BE(v - last, p); last = v; } }
  return b;
}

// ---------- zápis tabulek ----------
const pad = (b, n) => (b.length % n ? Buffer.concat([b, Buffer.alloc(n - (b.length % n))]) : b);
const glyphs = added.map(([, base, mark]) => pad(simpleGlyph([...contours(base), ...mark]), 4));
let offset = loca(numGlyphs);
const newLoca = [Buffer.from(tables.loca)];
for (const g of glyphs) { offset += g.length; const e = Buffer.alloc(2); e.writeUInt16BE(offset / 2); newLoca.push(e); }
if (offset / 2 > 0xffff) throw new Error('glyf je moc velký na krátký formát loca');
tables.glyf = Buffer.concat([tables.glyf.subarray(0, loca(numGlyphs)), ...glyphs]);
tables.loca = Buffer.concat(newLoca);
tables.hmtx = Buffer.concat([tables.hmtx, ...added.map(([, base]) => { const e = Buffer.alloc(4); e.writeUInt16BE(advance(cmap[base.charCodeAt(0)]), 0); e.writeInt16BE(PX, 2); return e; })]);
const total = numGlyphs + added.length;
tables.maxp.writeUInt16BE(total, 4);
tables.maxp.writeUInt16BE(Math.max(tables.maxp.readUInt16BE(6), ...added.map(([, base, mark]) => [...contours(base), ...mark].flat().length)), 6);
tables.maxp.writeUInt16BE(Math.max(tables.maxp.readUInt16BE(8), ...added.map(([, base, mark]) => contours(base).length + mark.length)), 8);
tables.hhea.writeUInt16BE(total, 34);
tables.post = Buffer.from(tables.post.subarray(0, 32));
tables.post.writeUInt32BE(0x00030000, 0); // bez jmen glyfů
added.forEach(([chars], i) => { for (const c of chars) cmap[c.codePointAt(0)] = numGlyphs + i; });

tables.cmap = (() => {
  const codes = Object.keys(cmap).map(Number).sort((a, b) => a - b), segs = [];
  for (const c of codes) { const s = segs[segs.length - 1]; if (s && s.end === c - 1 && cmap[c] - c === s.delta) s.end = c; else segs.push({ start: c, end: c, delta: cmap[c] - c }); }
  segs.push({ start: 0xffff, end: 0xffff, delta: 1 });
  const n = segs.length, len = 16 + n * 8, b = Buffer.alloc(12 + len), pow = Math.floor(Math.log2(n));
  b.writeUInt16BE(1, 2); b.writeUInt16BE(3, 4); b.writeUInt16BE(1, 6); b.writeUInt32BE(12, 8); // platforma Windows, Unicode BMP
  let p = 12;
  for (const v of [4, len, 0, n * 2, 2 ** pow * 2, pow, n * 2 - 2 ** pow * 2]) p = b.writeUInt16BE(v, p);
  for (const s of segs) p = b.writeUInt16BE(s.end, p);
  p = b.writeUInt16BE(0, p);
  for (const s of segs) p = b.writeUInt16BE(s.start, p);
  for (const s of segs) p = b.writeUInt16BE(s.delta & 0xffff, p);
  return b; // idRangeOffset samé nuly
})();

tables.name = (() => {
  const get = id => { const t = tables.name, base = t.readUInt16BE(4); for (let i = 0; i < t.readUInt16BE(2); i++) { const o = 6 + i * 12; if (t.readUInt16BE(o) === 3 && t.readUInt16BE(o + 6) === id) return Buffer.from(t.subarray(base + t.readUInt16BE(o + 10), base + t.readUInt16BE(o + 10) + t.readUInt16BE(o + 8))).swap16().toString('utf16le'); } return ''; };
  const rec = { 0: get(0), 1: 'Silkscreen Czech', 2: 'Regular', 3: 'Silkscreen Czech 1.0', 4: 'Silkscreen Czech', 5: 'Version 1.0', 6: 'SilkscreenCzech-Regular', 9: get(9), 13: get(13), 14: get(14) };
  const list = Object.entries(rec).filter(([, v]) => v).map(([id, v]) => [Number(id), Buffer.from(v, 'utf16le').swap16()]);
  const head = Buffer.alloc(6 + list.length * 12);
  head.writeUInt16BE(list.length, 2); head.writeUInt16BE(head.length, 4);
  let at = 0;
  list.forEach(([id, v], i) => { [3, 1, 0x409, id, v.length, at].forEach((x, k) => head.writeUInt16BE(x, 6 + i * 12 + k * 2)); at += v.length; });
  return Buffer.concat([head, ...list.map(l => l[1])]);
})();

function checksum(b) { let s = 0; const q = pad(b, 4); for (let i = 0; i < q.length; i += 4) s = (s + q.readUInt32BE(i)) >>> 0; return s; }
tables.head.writeUInt32BE(0, 8);
const tags = Object.keys(tables).filter(t => t !== 'DSIG').sort(), n = tags.length, pow = Math.floor(Math.log2(n));
const dir = Buffer.alloc(12 + n * 16);
dir.writeUInt32BE(0x00010000, 0); [n, 2 ** pow * 16, pow, n * 16 - 2 ** pow * 16].forEach((v, i) => dir.writeUInt16BE(v, 4 + i * 2));
let at = dir.length;
tags.forEach((t, i) => { const o = 12 + i * 16; dir.write(t, o, 'latin1'); dir.writeUInt32BE(checksum(tables[t]), o + 4); dir.writeUInt32BE(at, o + 8); dir.writeUInt32BE(tables[t].length, o + 12); at += pad(tables[t], 4).length; });
const font = Buffer.concat([dir, ...tags.map(t => pad(tables[t], 4))]);
font.writeUInt32BE((0xb1b0afba - checksum(font)) >>> 0, dir.readUInt32BE(12 + tags.indexOf('head') * 16 + 8) + 8);

const outDir = path.join(root, 'Assets', 'Fonts');
fs.mkdirSync(outDir, { recursive: true });
fs.writeFileSync(path.join(outDir, 'SilkscreenCzech.ttf'), font);
fs.copyFileSync(path.join(__dirname, 'OFL.txt'), path.join(outDir, 'OFL.txt'));
console.log('SilkscreenCzech.ttf: ' + font.length + ' B, přidáno ' + added.map(a => a[0]).join(' '));
