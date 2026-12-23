// Zvuky hry ze skriptu (předběžné, 22 050 Hz mono): node tools/audio/sfx.js
// Vlastní zvuk: přepiš WAV stejného jména, .meta a odkazy zůstanou. Skript už pak nespouštěj, soubory by přepsal.
const fs = require('fs'), path = require('path');
const DIR = path.resolve(__dirname, '..', '..', 'Assets', 'Zvuky'), RATE = 22050;

let seed = 7;
const noise = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 2147483648 - 1; };
const wave = {
  sine: p => Math.sin(p * 2 * Math.PI),
  square: p => (p % 1 < 0.5 ? 1 : -1),
  thin: p => (p % 1 < 0.2 ? 1 : -1),
  tri: p => 4 * Math.abs((p % 1) - 0.5) - 1,
};

/** Tón od frekvence f0 do f1. at = začátek (s), len = délka, vol = hlasitost, attack = náběh (s). */
function tone(buf, { at = 0, len, f0, f1 = f0, type = 'square', vol = 0.4, attack = 0.004, curve = 2, vibrato = 0 }) {
  let phase = 0; const n = Math.floor(len * RATE), start = Math.floor(at * RATE);
  for (let i = 0; i < n && start + i < buf.length; i++) {
    const t = i / n, sec = i / RATE;
    phase += (f0 * Math.pow(f1 / f0, t) * (1 + vibrato * Math.sin(sec * 38))) / RATE;
    buf[start + i] += wave[type](phase) * vol * Math.min(1, sec / attack) * Math.pow(1 - t, curve);
  }
}

/** Šum přes dolní propust, která se posouvá od lp0 do lp1 (Hz). */
function hiss(buf, { at = 0, len, lp0, lp1 = lp0, vol = 0.5, attack = 0.002, curve = 2, hold = 1 }) {
  let y = 0, x = 0; const n = Math.floor(len * RATE), start = Math.floor(at * RATE);
  for (let i = 0; i < n && start + i < buf.length; i++) {
    const t = i / n; if (i % hold === 0) x = noise();
    y += (x - y) * Math.min(1, (2 * Math.PI * lp0 * Math.pow(lp1 / lp0, t)) / RATE);
    buf[start + i] += y * vol * Math.min(1, i / RATE / attack) * Math.pow(1 - t, curve);
  }
}

const notes = (buf, list, step, opt) => list.forEach((f, i) => tone(buf, { at: i * step, f0: f, ...opt }));

const sounds = {
  Attack: [0.16, b => hiss(b, { len: 0.15, lp0: 900, lp1: 5200, vol: 0.7, attack: 0.03, curve: 1.6 })],
  PlayerHurt: [0.26, b => { tone(b, { len: 0.22, f0: 320, f1: 110, type: 'square', vol: 0.32 }); hiss(b, { len: 0.1, lp0: 2400, lp1: 500, vol: 0.5 }); }],
  EnemyHit: [0.12, b => { hiss(b, { len: 0.08, lp0: 3800, lp1: 700, vol: 0.75 }); tone(b, { len: 0.1, f0: 210, f1: 90, type: 'tri', vol: 0.6 }); }],
  EnemyDeath: [0.4, b => { tone(b, { len: 0.34, f0: 300, f1: 48, type: 'square', vol: 0.26, curve: 1.4 }); hiss(b, { len: 0.36, lp0: 2600, lp1: 250, vol: 0.5, hold: 3 }); }],
  PlayerDeath: [1.5, b => { notes(b, [392, 330, 262, 196], 0.24, { len: 0.5, type: 'tri', vol: 0.45 }); tone(b, { at: 0.96, len: 0.5, f0: 98, f1: 49, type: 'square', vol: 0.18 }); }],
  ChestOpen: [0.5, b => { tone(b, { len: 0.14, f0: 130, f1: 190, type: 'thin', vol: 0.12, vibrato: 0.2 }); notes(b, [523, 659, 784], 0.07, { at: 0, len: 0.22, type: 'tri', vol: 0.32 }); hiss(b, { len: 0.06, lp0: 900, vol: 0.6 }); }],
  Well: [0.7, b => { tone(b, { len: 0.18, f0: 900, f1: 240, type: 'sine', vol: 0.5 }); tone(b, { at: 0.16, len: 0.12, f0: 420, f1: 980, type: 'sine', vol: 0.35 }); hiss(b, { at: 0.12, len: 0.5, lp0: 1500, lp1: 400, vol: 0.4 }); }],
  BossStart: [1.3, b => { tone(b, { len: 1.2, f0: 62, f1: 46, type: 'square', vol: 0.35, attack: 0.12, curve: 1, vibrato: 0.06 }); tone(b, { len: 1.2, f0: 93, f1: 66, type: 'thin', vol: 0.18, attack: 0.12, curve: 1 }); hiss(b, { len: 1.1, lp0: 260, lp1: 900, vol: 0.9, attack: 0.3, curve: 1 }); }],
  BossDead: [1.7, b => { hiss(b, { len: 0.7, lp0: 1200, lp1: 90, vol: 0.9, curve: 1.3 }); [[262, 0.35], [330, 0.5], [392, 0.65], [523, 0.85]].forEach(([f, at]) => tone(b, { at, len: 0.8, f0: f, type: 'tri', vol: 0.32 })); }],
  LevelUp: [0.6, b => notes(b, [523, 659, 784, 1047], 0.075, { len: 0.28, type: 'square', vol: 0.16 })],
  Ability: [0.36, b => { tone(b, { len: 0.3, f0: 260, f1: 1100, type: 'tri', vol: 0.4, curve: 1.3, vibrato: 0.04 }); hiss(b, { len: 0.3, lp0: 700, lp1: 4200, vol: 0.4, attack: 0.05 }); }],
  Eat: [0.36, b => [0, 0.12, 0.24].forEach(at => hiss(b, { at, len: 0.08, lp0: 2200, lp1: 600, vol: 0.75, hold: 4 }))],
  Drink: [0.5, b => [0, 0.13, 0.26].forEach((at, i) => tone(b, { at, len: 0.12, f0: 240 + i * 60, f1: 520 + i * 90, type: 'sine', vol: 0.5 }))],
  Stairs: [0.62, b => [0, 0.15, 0.3, 0.45].forEach((at, i) => { hiss(b, { at, len: 0.1, lp0: 700 - i * 110, lp1: 160, vol: 0.9 }); tone(b, { at, len: 0.09, f0: 120 - i * 12, f1: 60, type: 'tri', vol: 0.5 }); })],
  Learn: [0.8, b => { notes(b, [440, 554, 659, 880], 0.1, { len: 0.45, type: 'sine', vol: 0.32 }); notes(b, [880, 1109, 1319, 1760], 0.1, { len: 0.3, type: 'sine', vol: 0.1 }); }],
  Break: [0.45, b => { hiss(b, { len: 0.16, lp0: 6000, lp1: 1500, vol: 0.6 }); [0.03, 0.09, 0.17, 0.26].forEach((at, i) => tone(b, { at, len: 0.12, f0: 1500 - i * 230, f1: 900 - i * 120, type: 'thin', vol: 0.12 })); }],
  Diary: [0.5, b => { hiss(b, { len: 0.14, lp0: 1800, lp1: 5200, vol: 0.4, attack: 0.05 }); hiss(b, { at: 0.17, len: 0.14, lp0: 2400, lp1: 5200, vol: 0.35, attack: 0.05 }); tone(b, { at: 0.12, len: 0.36, f0: 587, type: 'sine', vol: 0.2 }); }],
};

function wav(buf) {
  let peak = 0; for (const v of buf) peak = Math.max(peak, Math.abs(v));
  const gain = 0.8 / Math.max(peak, 1e-6), fade = Math.min(200, buf.length), out = Buffer.alloc(44 + buf.length * 2);
  out.write('RIFF', 0); out.writeUInt32LE(36 + buf.length * 2, 4); out.write('WAVEfmt ', 8); out.writeUInt32LE(16, 16); out.writeUInt16LE(1, 20); out.writeUInt16LE(1, 22);
  out.writeUInt32LE(RATE, 24); out.writeUInt32LE(RATE * 2, 28); out.writeUInt16LE(2, 32); out.writeUInt16LE(16, 34); out.write('data', 36); out.writeUInt32LE(buf.length * 2, 40);
  buf.forEach((v, i) => out.writeInt16LE(Math.round(v * gain * Math.min(1, (buf.length - i) / fade) * 32767), 44 + i * 2)); // konec bez lupnutí
  return out;
}

fs.mkdirSync(DIR, { recursive: true });
for (const [name, [len, draw]] of Object.entries(sounds)) {
  const buf = new Float64Array(Math.ceil(len * RATE)); draw(buf);
  fs.writeFileSync(path.join(DIR, name + '.wav'), wav(buf));
}
console.log('zvuků:', Object.keys(sounds).length);
