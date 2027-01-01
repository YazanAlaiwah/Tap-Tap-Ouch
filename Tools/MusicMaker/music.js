// Makes the music of the game: 16 bars that repeat without a gap. Everything is calculated here, nothing is sampled.
// Run from the project folder:  node Tools/MusicMaker/music.js Assets/TapTapOuch/Sounds/Music.wav
// It is in G major, because the sounds of the blue dots climb up a G major scale.
const fs = require('fs');

const RATE = 44100, BPM = 122, BARS = 16;
const EIGHTH = 60 / BPM / 2, SWING = 0.13;
const LENGTH = Math.round(BARS * 8 * EIGHTH * RATE);
const mix = new Float32Array(LENGTH);

let seed = 7;
const noise = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 2147483648 - 1; };

// Every second eighth comes a little late. That is what makes it bounce.
const at = (bar, eighth) => (bar * 8 + eighth + (Math.floor(eighth) % 2 ? SWING : 0)) * EIGHTH;

const NAMES = { C: 0, 'C#': 1, D: 2, 'D#': 3, E: 4, F: 5, 'F#': 6, G: 7, 'G#': 8, A: 9, 'A#': 10, B: 11 };
const hz = note => 440 * 2 ** ((NAMES[note.slice(0, -1)] + 12 * (+note.slice(-1) + 1) - 69) / 12);

// Sounds that ring past the end go on at the beginning, so the loop has no seam.
function play(start, seconds, volume, sound) {
  const from = Math.round(start * RATE), count = Math.round(seconds * RATE);
  for (let i = 0; i < count; i++) {
    const t = i / RATE, end = Math.min(1, (seconds - t) / 0.01);
    mix[(from + i) % LENGTH] += volume * end * sound(t, i);
  }
}

const sine = x => Math.sin(2 * Math.PI * x);

function marimba(start, note, volume) {
  const f = hz(note);
  play(start, 0.7, volume, t => Math.min(1, t / 0.002) * (sine(f * t) * Math.exp(-t * 7) + 0.35 * sine(3.93 * f * t) * Math.exp(-t * 26) + 0.12 * sine(9.2 * f * t) * Math.exp(-t * 60)));
}

function bass(start, note, volume, length = 0.3) {
  const f = hz(note);
  play(start, length + 0.08, volume, t => {
    const wave = sine(f * t) + 0.45 * sine(2 * f * t) + 0.22 * sine(3 * f * t) + 0.1 * sine(4 * f * t);
    return Math.min(1, t / 0.006) * Math.exp(-t * 5) * Math.tanh(1.3 * wave) * (t < length ? 1 : Math.exp(-(t - length) * 60));
  });
}

// A plucked string: a short noise that runs round in a loop as long as one wave, and gets softer every time.
function pluck(start, note, volume) {
  const size = Math.round(RATE / hz(note)), string = Float32Array.from({ length: size }, noise);
  for (let i = 1; i < size; i++) string[i] = 0.45 * string[i] + 0.55 * string[i - 1];
  let place = 0;
  play(start, 0.38, volume, t => {
    const value = string[place], next = (place + 1) % size;
    string[place] = 0.9935 * 0.5 * (value + string[next]);
    place = next;
    return value * Math.exp(-t * 6);
  });
}

function whistle(start, note, volume, length) {
  const f = hz(note);
  let phase = 0;
  play(start, length, volume, t => {
    // It slides up into the note and then trembles a little.
    phase += f * (1 - 0.07 * Math.exp(-t * 30) + 0.008 * sine(5.6 * t) * Math.min(1, t * 5)) / RATE;
    return Math.min(1, t / 0.03) * Math.min(1, (length - t) / 0.05) * (sine(phase) + 0.08 * sine(2 * phase));
  });
}

const kick = (start, volume) => {
  let phase = 0;
  play(start, 0.24, volume, t => { phase += (46 + 95 * Math.exp(-t * 38)) / RATE; return sine(phase) * Math.exp(-t * 15); });
};

const clap = (start, volume) => {
  let low = 0, high = 0;
  play(start, 0.2, volume, t => {
    const n = noise();
    low += 0.32 * (n - low);
    high += 0.09 * (low - high);
    const bursts = t < 0.03 ? Math.exp(-(t % 0.011) * 210) : Math.exp(-(t - 0.03) * 32);
    return 1.7 * (low - high) * bursts;
  });
};

const shaker = (start, volume) => {
  let low = 0;
  play(start, 0.07, volume, t => { const n = noise(); low += 0.6 * (n - low); return (n - low) * Math.min(1, t / 0.004) * Math.exp(-t * 55); });
};

// One line for each bar: chord, notes of the chord, bass on the beats, and the melody in eighths.
const CHORDS = {
  G: { notes: ['G4', 'B4', 'D5'], bass: ['G2', 'D2'] },
  Em: { notes: ['G4', 'B4', 'E5'], bass: ['E2', 'B2'] },
  C: { notes: ['G4', 'C5', 'E5'], bass: ['C2', 'G2'] },
  D: { notes: ['F#4', 'A4', 'D5'], bass: ['D2', 'A2'] },
};
const SONG = [
  ['G',  'B4 . D5 B4 . G4 A4 .'],
  ['G',  'B4 . D5 G5 . . D5 .'],
  ['Em', 'E5 . G5 E5 . B4 D5 .'],
  ['Em', 'E5 . . . E4 . . .'],
  ['C',  'C5 . E5 C5 . G4 A4 .'],
  ['C',  'C5 . E5 G5 . . E5 .'],
  ['D',  'F#5 . D5 A4 . D5 . F#5'],
  ['D',  'A5 . . F#5 D5 C5 B4 A4'],
  ['G',  'B4 . D5 B4 . G4 A4 .'],
  ['G',  'B4 . D5 G5 . . B5 .'],
  ['Em', 'G5 . E5 G5 . E5 D5 .'],
  ['Em', 'B4 . . . B4 . . .'],
  ['C',  'E5 . E5 E5 . D5 C5 .'],
  ['D',  'D5 . D5 D5 . E5 F#5 .'],
  ['G',  'G5 . D5 B4 . D5 . B4'],
  ['D',  'A4 . . . D5 . F#5 .'],
];
// The whistle comes in for the second half: bar, eighth, note, how many eighths long.
const WHISTLE = [[8, 0, 'D6', 3], [8, 4, 'B5', 2], [9, 0, 'D6', 3], [9, 4, 'G6', 3], [10, 0, 'E6', 3], [10, 4, 'B5', 2], [11, 0, 'E6', 2], [11, 4, 'E5', 2],
  [12, 0, 'C6', 3], [12, 4, 'E6', 2], [13, 0, 'D6', 3], [13, 4, 'F#6', 2], [14, 0, 'G6', 6], [15, 4, 'A5', 1], [15, 5, 'B5', 1], [15, 6, 'C6', 1.6]];

SONG.forEach(([chord, melody], bar) => {
  const { notes, bass: [root, fifth] } = CHORDS[chord];
  // Oom-pah: the bass on the beats, the strings in between.
  bass(at(bar, 0), root, 0.36);
  bass(at(bar, 4), fifth, 0.33);
  if (bar % 2) bass(at(bar, 6), root, 0.26, 0.2);
  for (const beat of [2, 6]) notes.forEach((note, i) => pluck(at(bar, beat) + i * 0.011, note, 0.36));
  if (bar % 4 === 3) notes.forEach((note, i) => pluck(at(bar, 7) + i * 0.008, note, 0.22));
  melody.split(' ').forEach((note, i) => { if (note !== '.') marimba(at(bar, i), note, i % 2 ? 0.27 : 0.32); });
  kick(at(bar, 0), 0.52);
  kick(at(bar, 4), 0.48);
  if (bar % 4 === 2) kick(at(bar, 3), 0.3);
  clap(at(bar, 2), 0.34);
  clap(at(bar, 6), 0.34);
  for (let i = 0; i < 8; i++) shaker(at(bar, i), i % 2 ? 0.5 : 0.28);
  // A silly drum fill at the end.
  if (bar === 7 || bar === 15) [5, 6, 6.5, 7, 7.5].forEach((e, i) => clap(at(bar, e), 0.16 + 0.04 * i));
});
for (const [bar, eighth, note, length] of WHISTLE) whistle(at(bar, eighth), note, 0.09, length * EIGHTH);

let peak = 0, power = 0;
for (let i = 0; i < LENGTH; i++) { mix[i] = Math.tanh(0.9 * mix[i]); peak = Math.max(peak, Math.abs(mix[i])); }
const file = Buffer.alloc(44 + LENGTH * 2);
file.write('RIFF', 0); file.writeUInt32LE(36 + LENGTH * 2, 4); file.write('WAVEfmt ', 8); file.writeUInt32LE(16, 16); file.writeUInt16LE(1, 20); file.writeUInt16LE(1, 22);
file.writeUInt32LE(RATE, 24); file.writeUInt32LE(RATE * 2, 28); file.writeUInt16LE(2, 32); file.writeUInt16LE(16, 34); file.write('data', 36); file.writeUInt32LE(LENGTH * 2, 40);
for (let i = 0; i < LENGTH; i++) { const v = 0.89 * mix[i] / peak; power += v * v; file.writeInt16LE(Math.round(v * 32767), 44 + i * 2); }
fs.writeFileSync(process.argv[2], file);
console.log(`${(LENGTH / RATE).toFixed(2)} seconds, loudest before ${peak.toFixed(2)}, average ${(10 * Math.log10(power / LENGTH)).toFixed(1)} dB`);
