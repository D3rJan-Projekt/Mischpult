// Mischpult – Stream-Deck-Plugin: Tasten als SVG zeichnen (live, mit Kanalfarbe, Pegel und Zustand)
// Nur einfache SVG-Formen (Rechtecke, Pfade, Verlaeufe, Text) – die zeigt die Stream-Deck-Software zuverlaessig an.
'use strict';

const FONT = 'Segoe UI, Arial, Helvetica, sans-serif';
const C = {
  bg0: '#2a2e35', bg1: '#121418', text: '#f2f4f7', dim: '#9aa3af', faint: '#5d6570',
  red0: '#f05454', red1: '#9b1c1c', amb0: '#ffc83d', amb1: '#d38700', grn0: '#36c978', grn1: '#145c35',
  org0: '#ff9a55', org1: '#c9531a', well: '#07080a',
};

function esc(s) { return String(s == null ? '' : s).replace(/[&<>"]/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[ch])); }
// Text passend machen: erst kleiner, dann kuerzen
function fit(t, size, maxW, min) {
  t = String(t || ''); min = min || Math.round(size * 0.7);
  const cw = ch => /[A-ZÄÖÜ0-9%]/.test(ch) ? 0.7 : /[a-zäöüß]/.test(ch) ? 0.56 : ch === ' ' ? 0.3 : 0.62;
  const w = (s, n) => { let x = 0; for (const ch of s) x += cw(ch); return x * n; };
  while (size > min && w(t, size) > maxW) size--;
  while (t.length > 1 && w(t, size) > maxW) t = t.slice(0, -2) + '…';
  return { t, size };
}
function text(x, y, t, size, fill, opt) {
  opt = opt || {};
  const f = opt.maxW ? fit(t, size, opt.maxW, opt.min) : { t: String(t), size };
  return '<text x="' + x + '" y="' + y + '" font-family="' + FONT + '" font-size="' + f.size + '" font-weight="' + (opt.weight || 'bold') + '" fill="' + fill + '" text-anchor="' + (opt.anchor || 'middle') + '"' + (opt.opacity ? ' opacity="' + opt.opacity + '"' : '') + '>' + esc(f.t) + '</text>';
}
// helle Farbe -> dunkle Schrift
function ink(hex) {
  const m = /^#?([0-9a-f]{6})$/i.exec(hex || ''); if (!m) return C.text;
  const n = parseInt(m[1], 16), r = n >> 16, g = (n >> 8) & 255, b = n & 255;
  return (0.299 * r + 0.587 * g + 0.114 * b) > 150 ? '#111318' : '#ffffff';
}
function grad(id, a, b) { return '<linearGradient id="' + id + '" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="' + a + '"/><stop offset="1" stop-color="' + b + '"/></linearGradient>'; }
function svg(w, h, defs, body) {
  return '<svg xmlns="http://www.w3.org/2000/svg" width="' + w + '" height="' + h + '" viewBox="0 0 ' + w + ' ' + h + '"><defs>' + defs + '</defs>' + body + '</svg>';
}
function base(bg, extra) {   // Tastenflaeche 144 x 144
  const b = bg || [C.bg0, C.bg1];
  return { defs: grad('bg', b[0], b[1]) + grad('mt', '#ff4d4d', '#2ecc71') + (extra || ''), body: '<rect x="0" y="0" width="144" height="144" fill="url(#bg)"/>' };
}
function plate(name, color, y) {   // Namensschild in der Kanalfarbe
  y = y || 9;
  return '<rect x="9" y="' + y + '" width="126" height="31" rx="7" fill="' + (color || '#5d6570') + '"/>' +
    '<rect x="9" y="' + (y + 22) + '" width="126" height="9" rx="4" fill="#000" opacity="0.12"/>' +
    text(72, y + 22, name, 19, ink(color), { maxW: 116, min: 12 });
}
function label(t, y, fill) { return text(72, y, t, 14, fill || C.dim, { maxW: 128, min: 10 }); }

// ---- Symbole (im 48er-Raster, mit transform platziert)
const G = {
  speaker: c => '<path d="M5 18h9l12-10v32L14 30H5z" fill="' + c + '"/>',
  waves: (c, n) => '<path d="M31 17c2.6 2 4 4.4 4 7s-1.4 5-4 7" fill="none" stroke="' + c + '" stroke-width="3.4" stroke-linecap="round"/>' +
    ((n || 2) > 1 ? '<path d="M36.5 11c4.4 3.6 6.6 8 6.6 13s-2.2 9.4-6.6 13" fill="none" stroke="' + c + '" stroke-width="3.4" stroke-linecap="round"/>' : ''),
  cross: c => '<path d="M31 18l12 12M43 18L31 30" stroke="' + c + '" stroke-width="4" stroke-linecap="round"/>',
  play: c => '<path d="M10 7l30 17-30 17z" fill="' + c + '"/>',
  playpause: (c, playing) => playing
    ? '<rect x="11" y="8" width="9" height="32" rx="2" fill="' + c + '"/><rect x="28" y="8" width="9" height="32" rx="2" fill="' + c + '"/>'
    : '<path d="M12 7l28 17-28 17z" fill="' + c + '"/>',
  next: c => '<path d="M6 8l26 16L6 40z" fill="' + c + '"/><rect x="34" y="8" width="7" height="32" rx="2" fill="' + c + '"/>',
  prev: c => '<path d="M42 8L16 24l26 16z" fill="' + c + '"/><rect x="7" y="8" width="7" height="32" rx="2" fill="' + c + '"/>',
  rec: c => '<circle cx="24" cy="24" r="15" fill="' + c + '"/>',
  scene: c => '<rect x="5" y="20" width="30" height="20" rx="4" fill="' + c + '" opacity="0.45"/><rect x="10" y="14" width="30" height="20" rx="4" fill="' + c + '" opacity="0.7"/><rect x="15" y="8" width="30" height="20" rx="4" fill="' + c + '"/>',
  grid: c => '<rect x="6" y="6" width="16" height="16" rx="3" fill="' + c + '"/><rect x="26" y="6" width="16" height="16" rx="3" fill="' + c + '"/><rect x="6" y="26" width="16" height="16" rx="3" fill="' + c + '"/><rect x="26" y="26" width="16" height="16" rx="3" fill="' + c + '"/>',
  duck: c => '<path d="M3 20c4-6 7-6 10 0s6 6 10 0 7-6 10 0 6 6 12 0" fill="none" stroke="' + c + '" stroke-width="3.6" stroke-linecap="round"/><path d="M16 29h16l-8 11z" fill="' + c + '"/>',
  fader: c => '<rect x="10" y="4" width="3" height="40" rx="1.5" fill="' + c + '"/><rect x="22.5" y="4" width="3" height="40" rx="1.5" fill="' + c + '"/><rect x="35" y="4" width="3" height="40" rx="1.5" fill="' + c + '"/><rect x="5" y="26" width="13" height="8" rx="2" fill="' + c + '"/><rect x="17.5" y="12" width="13" height="8" rx="2" fill="' + c + '"/><rect x="30" y="30" width="13" height="8" rx="2" fill="' + c + '"/>',
  rule: c => '<rect x="6" y="6" width="36" height="14" rx="4" fill="' + c + '" opacity="0.55"/><path d="M24 22v8" stroke="' + c + '" stroke-width="4" stroke-linecap="round"/><path d="M17 28l7 8 7-8z" fill="' + c + '"/><rect x="6" y="36" width="36" height="8" rx="3" fill="' + c + '"/>',
  undo: c => '<path d="M15 17h15a11 11 0 0 1 0 22H17" fill="none" stroke="' + c + '" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/><path d="M18 6L5 17l13 11z" fill="' + c + '" stroke="' + c + '" stroke-width="2" stroke-linejoin="round"/>',
  meter: c => '<rect x="8" y="22" width="8" height="22" rx="1.5" fill="' + c + '"/><rect x="20" y="10" width="8" height="34" rx="1.5" fill="' + c + '"/><rect x="32" y="16" width="8" height="28" rx="1.5" fill="' + c + '"/>',
  // 5.3: Replay – Pfeil im Kreis zurueck, darin ein Punkt
  replay: c => '<path d="M38.5 30A16 16 0 1 1 36 12.5" fill="none" stroke="' + c + '" stroke-width="5" stroke-linecap="round"/><path d="M43 4v13H30z" fill="' + c + '"/><circle cx="24" cy="25" r="6" fill="' + c + '"/>',
};
function icon(g, x, y, s) { return '<g transform="translate(' + x + ',' + y + ') scale(' + (s || 1) + ')">' + g + '</g>'; }

// waagerechter Pegel (0..1) mit Spitzenwert
function hmeter(x, y, w, h, lv, hold, dim) {
  const f = Math.max(0, Math.min(1, lv || 0)), p = Math.max(0, Math.min(1, hold || 0));
  let s = '<rect x="' + x + '" y="' + y + '" width="' + w + '" height="' + h + '" rx="' + (h / 2) + '" fill="' + C.well + '"/>';
  if (f > 0.005) s += '<rect x="' + x + '" y="' + y + '" width="' + (w * f).toFixed(1) + '" height="' + h + '" rx="' + (h / 2) + '" fill="url(#mh)"' + (dim ? ' opacity="0.35"' : '') + '/>';
  if (p > 0.02) s += '<rect x="' + (x + w * p - 2).toFixed(1) + '" y="' + y + '" width="3" height="' + h + '" fill="#ffffff"' + (dim ? ' opacity="0.35"' : '') + '/>';
  return s;
}
const MH = '<linearGradient id="mh" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#2ecc71"/><stop offset="0.66" stop-color="#2ecc71"/><stop offset="0.84" stop-color="#f1c40f"/><stop offset="1" stop-color="#ff4d4d"/></linearGradient>';
const MV = '<linearGradient id="mv" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#2ecc71"/><stop offset="0.66" stop-color="#2ecc71"/><stop offset="0.84" stop-color="#f1c40f"/><stop offset="1" stop-color="#ff4d4d"/></linearGradient>';
// senkrechter Pegel mit Segmenten
function vmeter(x, y, w, h, lv, hold, dim) {
  const f = Math.max(0, Math.min(1, lv || 0)), p = Math.max(0, Math.min(1, hold || 0));
  let s = '<rect x="' + x + '" y="' + y + '" width="' + w + '" height="' + h + '" rx="3" fill="' + C.well + '"/>';
  if (f > 0.005) { const fh = h * f; s += '<rect x="' + x + '" y="' + (y + h - fh).toFixed(1) + '" width="' + w + '" height="' + fh.toFixed(1) + '" rx="3" fill="url(#mv)"' + (dim ? ' opacity="0.35"' : '') + '/>'; }
  for (let yy = y + 4; yy < y + h; yy += 5) s += '<rect x="' + x + '" y="' + yy + '" width="' + w + '" height="1.4" fill="' + C.well + '"/>';
  if (p > 0.02) s += '<rect x="' + x + '" y="' + (y + h - h * p - 1.5).toFixed(1) + '" width="' + w + '" height="3" fill="#ffffff"' + (dim ? ' opacity="0.35"' : '') + '/>';
  return s;
}
// waagerechter Fader (Stellung 0..1)
function hfader(x, y, w, pos, color, dim) {
  const p = Math.max(0, Math.min(1, pos || 0)), cx = x + w * p;
  return '<rect x="' + x + '" y="' + (y - 3) + '" width="' + w + '" height="6" rx="3" fill="' + C.well + '"/>' +
    '<rect x="' + x + '" y="' + (y - 3) + '" width="' + (w * p).toFixed(1) + '" height="6" rx="3" fill="' + color + '"' + (dim ? ' opacity="0.4"' : '') + '/>' +
    '<rect x="' + (cx - 7).toFixed(1) + '" y="' + (y - 10) + '" width="14" height="20" rx="3" fill="#e9ecef"/><rect x="' + (cx - 1).toFixed(1) + '" y="' + (y - 8) + '" width="2" height="16" fill="' + color + '"/>';
}

// ================================================================ Tasten
const K = {};
K.offline = (msg) => { const b = base(); return svg(144, 144, b.defs, b.body + icon(G.fader(C.faint), 48, 30, 1) + text(72, 102, 'Mischpult', 18, C.dim) + label(msg || 'aus', 124, C.faint)); };
K.choose = (g, what) => { const b = base(); return svg(144, 144, b.defs, b.body + icon(g(C.faint), 48, 26, 1) + text(72, 102, what, 17, C.dim, { maxW: 128 }) + label('wählen', 124, C.faint)); };

K.mute = (r, lv) => {
  const muted = !!r.mute, grp = !muted && !!r.mgm;
  const b = base(muted ? [C.red0, C.red1] : grp ? [C.org0, C.org1] : null, MH);
  return svg(144, 144, b.defs, b.body + plate(r.name, r.color) +
    icon(G.speaker(C.text) + (muted || grp ? G.cross(C.text) : G.waves(C.text, 2)), 46, 48, 1.1) +
    (muted ? label('STUMM', 130, '#ffe1e1') : grp ? label('GRUPPE STUMM', 130, '#fff1e6') : hmeter(16, 118, 112, 12, lv[0], lv[1])));
};
K.solo = (r, lv) => {
  const on = !!r.solo, b = base(on ? [C.amb0, C.amb1] : null, MH);
  return svg(144, 144, b.defs, b.body + plate(r.name, r.color) + text(72, 102, 'S', 54, on ? '#1b1300' : C.text) +
    (on ? label('SOLO', 130, '#3a2600') : hmeter(16, 118, 112, 12, lv[0], lv[1], r.mute)));
};
K.volume = (r, lv, val, dir) => {
  const b = base(null, MH), muted = !!r.mute;
  const m = /^(-?[\d.,∞]+)\s*(dB|%)$/.exec(String(val || '').replace('-∞', '−∞')) || /^(.+?)\s*(dB|%)$/.exec(String(val || ''));
  const num = m ? m[1].replace('-', '−') : String(val || ''), unit = m ? m[2] : '';
  let body = plate(r.name, r.color);
  if (dir) body += '<path d="' + (dir === 'down' ? 'M114 52h18l-9 11z' : 'M114 63h18l-9-11z') + '" fill="' + C.dim + '"/>';
  body += muted ? text(72, 82, 'MUTE', 32, '#ff6b6b') : text(unit ? 106 : 72, 82, num, 32, C.text, { anchor: unit ? 'end' : 'middle', maxW: unit ? 92 : 124, min: 18 }) + (unit ? text(110, 82, unit, 15, C.dim, { anchor: 'start' }) : '');
  body += hfader(18, 100, 108, r.pos, r.color, muted) + hmeter(16, 120, 112, 9, lv[0], lv[1], muted);
  return svg(144, 144, b.defs, b.body + body);
};
K.meter = (r, lvL, lvR, val) => {
  const b = base(null, MV), muted = !!r.mute;
  let body = plate(r.name, r.color);
  body += vmeter(36, 48, 30, 70, lvL[0], lvL[1], muted) + vmeter(72, 48, 30, 70, lvR[0], lvR[1], muted);
  [[0, '0'], [0.5, '−30'], [1, '−60']].forEach(t => { body += text(110, 48 + 70 * t[0] + 4, t[1], 10, C.faint, { anchor: 'start', weight: 'normal' }); });
  body += muted ? text(72, 136, 'MUTE', 16, '#ff6b6b') : text(72, 136, val || '', 15, C.dim, { maxW: 128 });
  return svg(144, 144, b.defs, b.body + body);
};
// DUCKING: aus / bereit / wirkt (mit Ausloeser in seiner Farbe und wie viel leiser)
K.duck = (d) => {
  if (!d || !d.on) {
    const b = base();
    return svg(144, 144, b.defs, b.body + label('DUCKING', 28, C.dim) + icon(G.duck(C.faint), 48, 44, 1) + text(72, 124, 'AUS', 20, C.faint));
  }
  if (!d.active) {
    const b = base(d.wait ? ['#5a4512', '#2a2008'] : ['#1f6b41', '#0e2f1d']);
    return svg(144, 144, b.defs, b.body + label('DUCKING', 28, '#c9f2da') + icon(G.duck(C.text), 48, 44, 1) + text(72, 124, d.wait ? 'WARTET' : 'BEREIT', 20, d.wait ? '#ffd36a' : '#bff3d3'));
  }
  const b = base([C.amb0, C.amb1]);
  const who = d.who || 'AN', col = d.color || '#2b2f36';
  let body = label('DUCKING', 26, '#3a2600');
  body += '<rect x="10" y="38" width="124" height="40" rx="8" fill="' + col + '"/>' + text(72, 66, who, 24, ink(col), { maxW: 114, min: 13 });
  body += text(72, 96, 'LÖST AUS', 13, '#3a2600');
  body += d.db ? '<path d="M24 112h16l-8 11z" fill="#2a1a00"/>' + text(80, 128, d.db + ' dB', 26, '#1b1100') : '';
  return svg(144, 144, b.defs, b.body + body);
};
K.scene = (name, on) => {
  const b = base(on ? [C.org0, C.org1] : null);
  return svg(144, 144, b.defs, b.body + label('SZENE', 26, on ? '#ffe6d6' : C.dim) + icon(G.scene(on ? '#ffffff' : C.text), 48, 36, 1) + text(72, 120, name, 21, C.text, { maxW: 128, min: 12 }));
};
K.rec = (on, t, blink) => {
  const b = base(on ? [C.red0, C.red1] : null);
  if (!on) return svg(144, 144, b.defs, b.body + icon(G.rec('#e5484d'), 48, 30, 1) + text(72, 118, 'REC', 24, C.text));
  return svg(144, 144, b.defs, b.body + label('AUFNAHME', 26, '#ffe1e1') + icon(G.rec(blink ? '#ffffff' : '#ffb3b3'), 54, 36, 0.75) + text(72, 120, t || 'REC', 30, '#ffffff', { maxW: 128 }));
};
K.mutegroup = (name, on) => {
  const b = base(on ? [C.red0, C.red1] : null);
  return svg(144, 144, b.defs, b.body + label('MUTE-GRUPPE', 26, on ? '#ffe1e1' : C.dim) + icon(G.grid(C.text), 51, 38, 0.86) + text(72, 120, name, 21, C.text, { maxW: 128, min: 12 }));
};
K.muteall = (on) => {
  const b = base(on ? [C.red0, C.red1] : null);
  return svg(144, 144, b.defs, b.body + icon(G.speaker(C.text) + G.cross(C.text), 46, 22, 1.1) + text(72, 102, 'ALLE', 22, C.text) + text(72, 126, on ? 'STUMM' : 'STUMM', 18, on ? '#ffe1e1' : C.dim));
};
// 5.0: Rueckgaengig – zeigt, was die Taste zuruecknimmt
function wrap2(t, max) {
  const w = String(t || '').split(' '); let a = '', i = 0;
  while (i < w.length && (a + ' ' + w[i]).trim().length <= max) { a = (a + ' ' + w[i]).trim(); i++; }
  if (!a) { a = w[0] || ''; i = 1; }
  return [a, w.slice(i).join(' ')];
}
K.undo = (u) => {
  const b = base();
  if (!u) return K.offline('Verlauf aus');
  let body = icon(G.undo(u.n > 0 ? C.text : C.faint), 46, 8, 1.08) + label('RÜCKGÄNGIG', 78, u.n > 0 ? '#ffb347' : C.faint);
  if (u.n > 0 && u.t) {
    const m = /^([A-ZÄÖÜ0-9][A-ZÄÖÜ0-9 ._-]*?) (MUTE|SOLO|EQ|COMP|AUTO|Balance|−|-|[0-9])(.*)$/.exec(u.t);   // „MUSIK −18,0 → −6,0 dB“: Name oben, Aenderung unten
    const l = m ? [m[1], m[2] + m[3]] : wrap2(u.t, 17); body += text(72, 101, l[0], 15, C.text, { maxW: 132, min: 10 }) + (l[1] ? text(72, 122, l[1], 14, C.dim, { maxW: 132, min: 10, weight: 'normal' }) : ''); }
  else body += text(72, 108, 'nichts mehr', 15, C.faint);
  return svg(144, 144, b.defs, b.body + body);
};
// 5.1: Regel per Taste – Name, und bei „nochmal drücken = wie vorher“ ob sie gerade an ist
K.rule = (name, on, tg, off) => {
  const b = base(on ? [C.grn0, C.grn1] : null);
  return svg(144, 144, b.defs, b.body + label(off ? 'REGEL AUS' : tg ? (on ? 'REGEL AN' : 'REGEL') : 'REGEL', 26, on ? '#e6ffef' : C.dim) + icon(G.rule(off ? C.faint : C.text), 48, 36, 1) + text(72, 120, name || '?', 20, off ? C.faint : C.text, { maxW: 128, min: 11 }));
};
// 5.3: Ducking-Vorlage – Name; gruen, wenn sie gerade eingestellt ist
K.duckp = (name, on) => {
  const b = base(on ? [C.grn0, C.grn1] : null);
  return svg(144, 144, b.defs, b.body + label(on ? 'DUCKING ✓' : 'DUCKING', 26, on ? '#e6ffef' : C.dim) + icon(G.duck(on ? '#ffffff' : C.text), 48, 36, 1) + text(72, 120, name || '?', 19, C.text, { maxW: 128, min: 11 }));
};
// 5.3: Replay – die letzten Sekunden als Clip speichern (kurz gruen nach dem Speichern)
K.replay = (r, saved) => {
  if (!r || !r.on) { const b = base(); return svg(144, 144, b.defs, b.body + label('REPLAY', 26, C.dim) + icon(G.replay(C.faint), 48, 38, 1) + text(72, 122, 'aus', 18, C.faint)); }
  const b = base(saved ? [C.grn0, C.grn1] : null);
  return svg(144, 144, b.defs, b.body + label(saved ? 'GESPEICHERT' : 'REPLAY', 26, saved ? '#e6ffef' : C.dim) + icon(G.replay(saved ? '#ffffff' : '#ff8a5c'), 48, 36, 1) +
    text(72, 120, 'letzte ' + (r.s || 30) + ' s', 19, C.text, { maxW: 128, min: 11 }));
};
K.play = (np) => {
  const b = base(), playing = !!(np && np.p);
  const t = np ? (np.t || np.a || '') : '';
  return svg(144, 144, b.defs, b.body + icon(G.playpause(C.text, playing), 48, t ? 26 : 40, 1) + (t ? text(72, 104, t, 15, C.text, { maxW: 130, min: 11 }) + text(72, 124, np.a || '', 13, C.dim, { maxW: 130, min: 10, weight: 'normal' }) : ''));
};
K.next = () => { const b = base(); return svg(144, 144, b.defs, b.body + icon(G.next(C.text), 48, 48, 1)); };
K.prev = () => { const b = base(); return svg(144, 144, b.defs, b.body + icon(G.prev(C.text), 48, 48, 1)); };

// ---- Kanal-Ordner (Druck auf die Pegel-Taste)
K.fBack = (r, lvL, lvR) => {
  const b = base(['#33383f', '#16181c'], MV);
  let body = plate(r.name, r.color);
  body += vmeter(30, 46, 24, 54, lvL[0], lvL[1], r.mute) + vmeter(60, 46, 24, 54, lvR[0], lvR[1], r.mute);
  body += '<path d="M104 61l-14 12 14 12z" fill="' + C.text + '"/><rect x="104" y="69" width="18" height="8" rx="3" fill="' + C.text + '"/>';
  body += '<rect x="10" y="108" width="124" height="28" rx="7" fill="#000" opacity="0.35"/>' + text(72, 128, 'ZURÜCK', 18, C.text);
  return svg(144, 144, b.defs, b.body + body);
};
K.fStep = (r, up, val) => {
  const b = base(null, MH);
  let body = plate(r.name, r.color);
  body += '<circle cx="72" cy="78" r="27" fill="' + (up ? '#2a6b46' : '#5a2a2a') + '"/>';
  body += '<rect x="56" y="75" width="32" height="7" rx="3" fill="' + C.text + '"/>' + (up ? '<rect x="68.5" y="62" width="7" height="32" rx="3" fill="' + C.text + '"/>' : '');
  body += text(72, 131, val || (up ? 'LAUTER' : 'LEISER'), 17, r.mute ? '#ff8a8a' : C.text, { maxW: 128 });
  return svg(144, 144, b.defs, b.body + body);
};
K.fToggle = (r, name, on, col) => {
  const b = base(on ? col : null);
  return svg(144, 144, b.defs, b.body + plate(r.name, r.color) + text(72, 92, name, name.length > 3 ? 30 : 40, on ? '#111318' : C.text, { maxW: 124, min: 16 }) + text(72, 128, on ? 'AN' : 'AUS', 16, on ? '#111318' : C.faint));
};
K.fZero = (r, what) => {
  const b = base();
  return svg(144, 144, b.defs, b.body + plate(r.name, r.color) + text(72, 92, what, 30, C.text) + text(72, 128, 'SETZEN', 14, C.dim));
};
K.blank = () => { const b = base(['#191b1f', '#0e0f11']); return svg(144, 144, b.defs, b.body); };
K.hint = (t1, t2) => { const b = base(['#5a4512', '#2a2008']); return svg(144, 144, b.defs, b.body + text(72, 60, t1, 15, '#ffe3a3', { maxW: 128 }) + text(72, 84, t2, 15, '#ffe3a3', { maxW: 128 })); };

// Drehregler-Anzeige (Stream Deck +), 200 x 100
K.dial = (r, lv, val) => {
  const muted = !!r.mute;
  let s = '<rect x="0" y="0" width="200" height="100" fill="#121418"/>';
  s += '<rect x="10" y="12" width="10" height="22" rx="3" fill="' + (r.color || '#5d6570') + '"/>';
  s += text(28, 30, r.name, 20, C.text, { anchor: 'start', maxW: 98, min: 12 });
  s += text(190, 30, muted ? 'MUTE' : val, 18, muted ? '#ff6b6b' : '#ffb347', { anchor: 'end', maxW: 80, min: 12 });
  s += hfader(14, 56, 172, r.pos, r.color || '#ffb347', muted);
  s += hmeter(12, 78, 176, 10, lv[0], lv[1], muted);
  return svg(200, 100, MH, s);
};
K.dialOffline = (msg) => svg(200, 100, '', '<rect x="0" y="0" width="200" height="100" fill="#121418"/>' + text(100, 44, 'Mischpult', 20, C.dim) + text(100, 72, msg || 'aus', 15, C.faint, { maxW: 180 }));

// ---- Symbole fuer die Aktionsliste (weiss, 48er-Raster)
K.listIcon = (name) => {
  const w = '#ffffff';
  const g = { mute: G.speaker(w) + G.cross(w), vol: G.speaker(w) + G.waves(w, 2), solo: '', scene: G.scene(w), duck: G.duck(w), rec: G.rec(w), play: G.playpause(w, false), next: G.next(w), prev: G.prev(w),
    mg: G.grid(w), muteall: G.speaker(w) + G.cross(w), fader: G.fader(w), meter: G.meter(w), undo: G.undo(w), rule: G.rule(w), duckp: G.duck(w), replay: G.replay(w) }[name] || '';
  const body = name === 'solo' ? '<text x="24" y="38" font-family="' + FONT + '" font-size="38" font-weight="bold" fill="#fff" text-anchor="middle">S</text>' : g;
  return '<svg xmlns="http://www.w3.org/2000/svg" width="48" height="48" viewBox="0 0 48 48">' + body + '</svg>';
};

// zusammengesetzte Symbole fuer „bitte waehlen“-Tasten
const GL = {
  mute: c => G.speaker(c) + G.cross(c), vol: c => G.speaker(c) + G.waves(c, 2), meter: G.meter, scene: G.scene, mg: G.grid, rule: G.rule, duckp: G.duck,
  solo: c => '<text x="24" y="38" font-family="' + FONT + '" font-size="38" font-weight="bold" fill="' + c + '" text-anchor="middle">S</text>',
};

module.exports = { K, GL, svg, esc };
