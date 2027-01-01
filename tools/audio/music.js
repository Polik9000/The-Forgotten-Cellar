// Vrstvy hudby: node tools/audio/music.js "<spojená verze>.wav" "<melodie>.wav"
// Spojená verze = nejdřív jen základ, pak základ s melodií. Základ se bere z její první půlky (samostatný soubor je na konci useknutý
// a ve smyčce by lupal). Obě vrstvy mají přesně stejnou délku, aby se ve hře nerozešly.
const fs = require('fs'), path = require('path');
const DIR = path.resolve(__dirname, '..', '..', 'Assets', 'Hudba');
function data(file) {
  const b = fs.readFileSync(file); let q = 12;
  while (b.toString('latin1', q, q + 4) !== 'data') { const l = b.readUInt32LE(q + 4); q += 8 + l + (l & 1); }
  return { head: b.subarray(0, 44), pcm: b.subarray(q + 8, q + 8 + b.readUInt32LE(q + 4)) };
}
function write(name, pcm) {
  const h = Buffer.alloc(44); h.write('RIFF', 0); h.writeUInt32LE(36 + pcm.length, 4); h.write('WAVEfmt ', 8); h.writeUInt32LE(16, 16); h.writeUInt16LE(1, 20); h.writeUInt16LE(2, 22);
  h.writeUInt32LE(44100, 24); h.writeUInt32LE(176400, 28); h.writeUInt16LE(4, 32); h.writeUInt16LE(16, 34); h.write('data', 36); h.writeUInt32LE(pcm.length, 40);
  fs.writeFileSync(path.join(DIR, name), Buffer.concat([h, pcm]));
}
const full = data(process.argv[2]).pcm, melody = data(process.argv[3]).pcm;
const bytes = Math.min(Math.floor(full.length / 8) * 4, melody.length);
write('Zaklad.wav', full.subarray(0, bytes)); write('Melodie.wav', melody.subarray(0, bytes));
console.log('vzorků ve smyčce:', bytes / 4);
