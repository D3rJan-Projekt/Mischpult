// Mischpult – Stream-Deck-Plugin (made by D3r_Jan)
// Laeuft in der Stream-Deck-Software (Node.js 20) und spricht mit dem Mischpult ueber 127.0.0.1.
// Port und Zugangscode schreibt das Mischpult nach %LOCALAPPDATA%\Mischpult\streamdeck.json,
// sobald unter OPTIONEN → Fenster & Verbindungen „Stream Deck“ eingeschaltet ist.
'use strict';
const http = require('http');
const crypto = require('crypto');
const fs = require('fs');
const os = require('os');
const path = require('path');

const PRE = 'com.d3rjan.mischpult.';
const { K, GL } = require('./keys.js');
const args = {};
for (let i = 2; i < process.argv.length - 1; i++) if (process.argv[i].startsWith('-')) args[process.argv[i].slice(1)] = process.argv[i + 1];

// ================================================================ WebSocket zur Stream-Deck-Software (ohne Zusatzpakete)
function connectWs(port, onOpen, onMessage, onClose) {
  const key = crypto.randomBytes(16).toString('base64');
  const req = http.request({ host: '127.0.0.1', port: +port, path: '/', headers: { Connection: 'Upgrade', Upgrade: 'websocket', 'Sec-WebSocket-Key': key, 'Sec-WebSocket-Version': '13' } });
  let sock = null, buf = Buffer.alloc(0), frag = [];
  function frame(op, data) {
    const pl = Buffer.isBuffer(data) ? data : Buffer.from(data, 'utf8');
    const mask = crypto.randomBytes(4);
    let head;
    if (pl.length < 126) head = Buffer.from([0x80 | op, 0x80 | pl.length]);
    else if (pl.length < 65536) { head = Buffer.alloc(4); head[0] = 0x80 | op; head[1] = 0x80 | 126; head.writeUInt16BE(pl.length, 2); }
    else { head = Buffer.alloc(10); head[0] = 0x80 | op; head[1] = 0x80 | 127; head.writeUInt32BE(0, 2); head.writeUInt32BE(pl.length, 6); }
    const out = Buffer.alloc(pl.length);
    for (let i = 0; i < pl.length; i++) out[i] = pl[i] ^ mask[i & 3];
    return Buffer.concat([head, mask, out]);
  }
  const api = {
    send(obj) { if (sock && !sock.destroyed) sock.write(frame(1, JSON.stringify(obj))); },
  };
  function parse() {
    for (;;) {
      if (buf.length < 2) return;
      const fin = (buf[0] & 0x80) !== 0, op = buf[0] & 0x0f, masked = (buf[1] & 0x80) !== 0;
      let len = buf[1] & 0x7f, off = 2;
      if (len === 126) { if (buf.length < 4) return; len = buf.readUInt16BE(2); off = 4; }
      else if (len === 127) { if (buf.length < 10) return; len = buf.readUInt32BE(2) * 4294967296 + buf.readUInt32BE(6); off = 10; }
      const mOff = off; if (masked) off += 4;
      if (buf.length < off + len) return;
      let data = buf.slice(off, off + len);
      if (masked) { const m = buf.slice(mOff, mOff + 4); data = Buffer.from(data.map((b, i) => b ^ m[i & 3])); }
      buf = buf.slice(off + len);
      if (op === 8) { try { sock.end(frame(8, Buffer.alloc(0))); } catch (e) {} continue; }
      if (op === 9) { try { sock.write(frame(10, data)); } catch (e) {} continue; }
      if (op === 10) continue;
      if (op === 1 || op === 2 || op === 0) {
        frag.push(data);
        if (fin) { const msg = Buffer.concat(frag).toString('utf8'); frag = []; try { onMessage(JSON.parse(msg)); } catch (e) { log('Nachricht: ' + e.message); } }
      }
    }
  }
  req.on('upgrade', (res, s, head) => {
    sock = s; sock.setNoDelay(true);
    if (head && head.length) buf = Buffer.concat([buf, head]);
    sock.on('data', d => { buf = Buffer.concat([buf, d]); parse(); });
    sock.on('close', onClose); sock.on('error', () => {});
    onOpen(api); parse();
  });
  req.on('error', e => { log('WebSocket: ' + e.message); onClose(); });
  req.end();
  return api;
}
function log(t) { try { process.stderr.write('[Mischpult] ' + t + '\n'); } catch (e) {} }

// ================================================================ Verbindung zum Mischpult
function cfgPath() {
  if (process.env.MISCHPULT_SD_CONFIG) return process.env.MISCHPULT_SD_CONFIG;
  const base = process.env.LOCALAPPDATA || path.join(os.homedir(), '.local', 'share');
  return path.join(base, 'Mischpult', 'streamdeck.json');
}
let cfg = null, cfgTime = 0, authFailTime = -1;
function readCfg() {
  try {
    const p = cfgPath(), t = fs.statSync(p).mtimeMs;
    if (cfg && t === cfgTime) return cfg;
    const c = JSON.parse(fs.readFileSync(p, 'utf8'));
    if (c && c.port > 0 && /^\d{6}$/.test(String(c.code))) { cfg = c; cfgTime = t; return cfg; }
  } catch (e) {}
  cfg = null; return null;
}
function request(method, p) {
  return new Promise((resolve, reject) => {
    const c = readCfg();
    if (!c) return reject(new Error('nocfg'));
    if (authFailTime >= 0 && authFailTime === cfgTime) return reject(new Error('auth'));   // erst wieder, wenn das Mischpult einen neuen Code schreibt
    const r = http.request({ host: '127.0.0.1', port: c.port, path: p, method, headers: { 'X-Code': String(c.code), 'X-Client': 'streamdeck', 'Content-Length': 0 }, timeout: 3000 }, res => {
      let body = '';
      res.setEncoding('utf8');
      res.on('data', d => { body += d; });
      res.on('end', () => {
        if (res.statusCode === 401 || res.statusCode === 429) { authFailTime = cfgTime; return reject(new Error('auth')); }
        if (res.statusCode !== 200) return reject(new Error('http ' + res.statusCode));
        try { resolve(JSON.parse(body)); } catch (e) { reject(e); }
      });
    });
    r.on('timeout', () => r.destroy(new Error('timeout')));
    r.on('error', reject);
    r.end();
  });
}
function cmd(params) {
  const q = Object.keys(params).map(k => encodeURIComponent(k) + '=' + encodeURIComponent(params[k])).join('&');
  return request('POST', '/api/cmd?' + q).then(() => { lastCmd = Date.now(); nextPoll(120); }, e => { status = e.message === 'nocfg' ? 'nocfg' : e.message === 'auth' ? 'auth' : 'offline'; throw e; });
}

// ================================================================ Zustand und Tasten
let st = null, status = 'start', lastCmd = 0, timer = null, muteAllSet = null;
const ctxs = new Map();   // context -> { action, settings, controller, last }
const busy = {};          // eigene Aenderungen kurz behalten, bis das Pult nachgezogen hat

const LDB = [-90, -60, -40, -30, -20, -10, -5, 0];
function law() { return st && st.law && st.law.length === 8 ? st.law : [0, 0.07, 0.19, 0.33, 0.5, 0.68, 0.84, 1]; }
function pct(id) { return id === 'master' || String(id).startsWith('out:'); }
function posToDb(p) {
  const L = law();
  if (p <= 0.004) return -Infinity; if (p >= 1) return 0;
  for (let i = 1; i < L.length; i++) if (p <= L[i]) { const t = (p - L[i - 1]) / (L[i] - L[i - 1]); return LDB[i - 1] + t * (LDB[i] - LDB[i - 1]); }
  return 0;
}
function dbToPos(d) {
  const L = law();
  if (d >= 0) return 1; if (!(d > LDB[0])) return 0;
  for (let i = 1; i < LDB.length; i++) if (d <= LDB[i]) { const t = (d - LDB[i - 1]) / (LDB[i] - LDB[i - 1]); return L[i - 1] + t * (L[i] - L[i - 1]); }
  return 1;
}
function fmt(id, p) {
  if (pct(id)) return Math.round(p * 100) + ' %';
  const d = posToDb(p);
  return d === -Infinity ? '-∞ dB' : d > -0.05 ? '0.0 dB' : d.toFixed(1) + ' dB';
}
function row(id) { return st && st.rows ? st.rows.find(r => r.id === id) : null; }
function short(s, n) { s = String(s || ''); return s.length > n ? s.slice(0, n - 1) + '…' : s; }

// Pegel 0..1 (wie im Pult: -60 dB .. 0 dB) mit Spitzenwert, der 1,2 s stehen bleibt
const holds = {};
function meter(pk) { if (!(pk > 0)) return 0; return Math.max(0, Math.min(1, (20 * Math.log10(pk) + 60) / 60)); }
function level(r, side) {
  const v = side === 0 ? (typeof r.pl === 'number' ? r.pl : r.pk) : side === 1 ? (typeof r.pr === 'number' ? r.pr : r.pk) : Math.max(r.pl || 0, r.pr || 0, r.pk || 0);
  const lv = Math.round(meter(r.mute ? 0 : v) * 60) / 60, now = Date.now(), k = r.id + ':' + side;
  const h = holds[k] || (holds[k] = { v: 0, t: 0, at: 0 });
  if (now - h.at > 60) {   // je Abruf nur einmal fallen lassen
    h.at = now;
    if (lv >= h.v) { h.v = lv; h.t = now; } else if (now - h.t > 1200) h.v = Math.max(lv, h.v - 0.04);
  }
  return [lv, Math.round(h.v * 60) / 60];
}
function duckInfo() {
  const d = st.duck; if (!d) return null;
  const who = String(d.who || ''), m = /\s([−-]\d+)$/.exec(who);
  const name = m ? who.slice(0, m.index) : who;
  const trig = (st.rows || []).filter(r => r.badge === 'LÖST AUS');
  return {
    on: !!d.on, active: !!(d.on && d.active), wait: who === 'WARTET',
    who: trig.length ? trig[0].name + (trig.length > 1 ? ' +' + (trig.length - 1) : '') : (name || 'AN'),
    color: trig.length ? trig[0].color : name === 'MIKRO' ? '#ff5da2' : '#2b2f36',
    db: m ? m[1].replace('-', '−') : null,
  };
}

function view(c) {   // was die Taste zeigen soll: { state, svg, dial }
  const s = c.settings || {}, a = c.action;
  if (status !== 'ok' || !st) {
    const t = status === 'nocfg' ? 'im Pult einschalten' : status === 'auth' ? 'Code passt nicht' : 'aus';
    return { state: 0, svg: K.offline(t), dial: K.dialOffline(status === 'nocfg' ? 'Stream Deck im Pult einschalten' : t) };
  }
  switch (a) {
    case 'mute': case 'solo': case 'volume': case 'meter': {
      const r = row(s.id);
      if (!r) return { state: 0, svg: K.choose(a === 'meter' ? GL.meter : a === 'volume' ? GL.vol : a === 'solo' ? GL.solo : GL.mute, s.id ? 'fehlt' : 'Kanal'), dial: K.dialOffline('Kanal wählen') };
      const val = busy['p:' + r.id] > Date.now() ? fmt(r.id, r.pos) : r.val;
      if (a === 'mute') return { state: r.mute ? 1 : 0, svg: K.mute(r, level(r, 2)) };
      if (a === 'solo') return { state: r.solo ? 1 : 0, svg: K.solo(r, level(r, 2)) };
      if (a === 'meter') return { state: 0, svg: K.meter(r, level(r, 0), level(r, 1), val) };
      return { state: 0, svg: K.volume(r, level(r, 2), val, c.controller === 'Keypad' ? (s.dir === 'down' ? 'down' : 'up') : null), dial: K.dial(r, level(r, 2), val) };
    }
    case 'scene': {
      const sc = (st.scenes || []).find(x => x.id === s.scene);
      if (!sc) return { state: 0, svg: K.choose(GL.scene, s.scene ? 'fehlt' : 'Szene') };
      return { state: st.scene === sc.id ? 1 : 0, svg: K.scene(sc.name, st.scene === sc.id) };
    }
    case 'duck': { const d = duckInfo(); return { state: d && d.on ? 1 : 0, svg: K.duck(d) }; }
    case 'rec':
      if (!st.rec) return { state: 0, svg: K.offline('Aufnahme aus') };
      return { state: st.rec.on ? 1 : 0, svg: K.rec(!!st.rec.on, st.rec.t, Math.floor(Date.now() / 600) % 2 === 0) };
    case 'mutegroup': {
      const g = (st.mg || [])[+s.mg];
      if (!g) return { state: 0, svg: K.choose(GL.mg, st.mg && st.mg.length ? 'Gruppe' : 'keine Gruppen') };
      return { state: g.on ? 1 : 0, svg: K.mutegroup(g.n, g.on) };
    }
    case 'muteall': {
      const ch = (st.rows || []).filter(r => r.id.startsWith('ch:'));
      const on = ch.length > 0 && ch.every(r => r.mute);
      return { state: on ? 1 : 0, svg: K.muteall(on) };
    }
    case 'undo': return { state: 0, svg: K.undo(st.undo) };
    case 'rule': {   // 5.1
      if (!st.rules) return { state: 0, svg: K.offline('Regeln aus') };
      const r = st.rules.find(x => x.id === s.rule);
      if (!r) return { state: 0, svg: K.choose(GL.rule || GL.scene, 'Regel') };
      return { state: r.on ? 1 : 0, svg: K.rule(r.n, !!r.on, !!r.tg, !!r.off) };
    }
    case 'duckpreset': {   // 5.3
      if (!st.dp) return { state: 0, svg: K.offline('Vorlagen aus') };
      const d = st.dp.find(x => x.k === s.dp);
      if (!d) return { state: 0, svg: K.choose(GL.duckp, s.dp ? 'fehlt' : 'Vorlage') };
      return { state: d.on ? 1 : 0, svg: K.duckp(d.n, !!d.on) };
    }
    case 'replay': {   // 5.3
      const saved = !!(st.replay && st.replay.saved && Date.now() - (c.replayAt || 0) < 4000);
      return { state: saved ? 1 : 0, svg: K.replay(st.replay, saved) };
    }
    case 'play': return { state: 0, svg: K.play(st.np) };
    case 'next': return { state: 0, svg: K.next() };
    case 'prev': return { state: 0, svg: K.prev() };
  }
  return { state: 0, svg: K.offline('') };
}

let sd = null;
const MULTI = ['mute', 'solo', 'scene', 'duck', 'rec', 'mutegroup', 'muteall', 'rule', 'duckpreset', 'replay'];
const LIVE = ['mute', 'solo', 'volume', 'meter'];   // zeigen den Pegel -> oefter abfragen
function dataUrl(svgText) { return 'data:image/svg+xml;base64,' + Buffer.from(svgText, 'utf8').toString('base64'); }
function render(c, ctx, force) {
  if (!sd || (!force && c.hint > Date.now())) return;   // Hinweis kurz stehen lassen
  const v = folder && folder.map.has(ctx) ? folderView(folder.map.get(ctx)) : view(c), last = c.last || (c.last = {});
  if (MULTI.includes(c.action) && (force || last.state !== v.state)) { last.state = v.state; sd.send({ event: 'setState', context: ctx, payload: { state: v.state } }); }
  if (force) sd.send({ event: 'setTitle', context: ctx, payload: { title: '' } });   // die Schrift steckt im Bild
  if (c.controller === 'Encoder') {
    if (v.dial && (force || last.dial !== v.dial)) { last.dial = v.dial; sd.send({ event: 'setFeedback', context: ctx, payload: { canvas: dataUrl(v.dial) } }); }
  } else if (v.svg && (force || last.svg !== v.svg)) {
    last.svg = v.svg; sd.send({ event: 'setImage', context: ctx, payload: { image: dataUrl(v.svg) } });
  }
}
function renderAll(force) { ctxs.forEach((c, ctx) => render(c, ctx, force)); }

// ================================================================ 5.0 Live-Verbindung
// Das Pult schickt jede Aenderung sofort (Server-Sent Events unter /api/live). Klappt das nicht, wird wie bisher nachgefragt.
let sse = null, sseAt = 0, sseBad = 0;
function sseStop() { if (sse) { try { sse.destroy(); } catch (e) {} sse = null; } }
function sseTry() {
  if (sse || !st || !st.live || Date.now() < sseBad || !ctxs.size) return;
  const c = readCfg(); if (!c) return;
  const req = http.get({ host: '127.0.0.1', port: c.port, path: '/api/live', headers: { 'X-Code': String(c.code), 'X-Client': 'streamdeck', 'Accept': 'text/event-stream' } }, res => {
    if (res.statusCode !== 200) { res.resume(); sse = null; sseBad = Date.now() + 15000; return; }
    let buf = '';
    res.setEncoding('utf8');
    res.on('data', d => {
      buf += d;
      let i;
      while ((i = buf.indexOf('\n\n')) >= 0) {
        const ev = buf.slice(0, i); buf = buf.slice(i + 2);
        const data = ev.split('\n').filter(l => l.startsWith('data: ')).map(l => l.slice(6)).join('\n');
        if (!data) { sseAt = Date.now(); continue; }   // Lebenszeichen
        let s; try { s = JSON.parse(data); } catch (e) { continue; }
        sseAt = Date.now();
        if (s && s.rows) applyState(s);
        if (s && !s.live) { sseStop(); nextPoll(50); }
      }
      if (buf.length > 4e6) buf = '';
    });
    const gone = () => { if (sse === req) { sse = null; sseBad = Date.now() + 3000; nextPoll(100); } };
    res.on('end', gone); res.on('error', gone); res.on('close', gone);
  });
  req.on('error', () => { if (sse === req) { sse = null; sseBad = Date.now() + 8000; } });
  sse = req; sseAt = Date.now();
}

function applyState(s) {
  const now = Date.now();
  if (st) {   // eigene Aenderungen kurz behalten
    (s.rows || []).forEach(r => {
      const o = row(r.id); if (!o) return;
      if (busy['m:' + r.id] > now) r.mute = o.mute;
      if (busy['s:' + r.id] > now) r.solo = o.solo;
      if (busy['p:' + r.id] > now) r.pos = o.pos;
    });
    if (busy.duck > now && s.duck && st.duck) s.duck.on = st.duck.on;
    if (busy.rec > now && s.rec && st.rec) s.rec.on = st.rec.on;
    if (s.mg && st.mg) s.mg.forEach((g, i) => { if (busy['g:' + i] > now && st.mg[i]) g.on = st.mg[i].on; });
  }
  st = s; status = 'ok'; renderAll(false);
}

function poll() {
  timer = null;
  if (!ctxs.size) { sseStop(); return; }
  if (sse && Date.now() - sseAt < 20000) { timer = setTimeout(poll, 1000); return; }   // live: nur aufpassen
  if (sse) { sseStop(); sseBad = Date.now() + 8000; }   // live haengt: wieder nachfragen
  request('GET', '/api/state').then(s => {
    if (!s || !s.rows) { nextPoll(250); return; }   // das Pult baut den Zustand erst beim ersten Abruf
    applyState(s); sseTry(); nextPoll();
  }, e => {
    status = e.message === 'nocfg' ? 'nocfg' : e.message === 'auth' ? 'auth' : 'offline';
    renderAll(false); nextPoll(2000);
  });
}
function nextPoll(ms) {
  if (!ctxs.size) return;
  if (timer) clearTimeout(timer);
  let live = false;
  ctxs.forEach(c => { if (LIVE.includes(c.action) || c.controller === 'Encoder') live = true; });
  if (folder) live = true;
  timer = setTimeout(poll, ms === undefined ? (live ? 120 : 400) : ms);
}

function fail(ctx) { if (sd) sd.send({ event: 'showAlert', context: ctx }); }
function ok(ctx) { if (sd) sd.send({ event: 'showOk', context: ctx }); }

function stepVolume(r, steps, size) {
  const now = Date.now();
  let p;
  if (pct(r.id)) p = Math.max(0, Math.min(1, Math.round(r.pos * 100 + steps * size) / 100));
  else {
    let d = posToDb(r.pos);
    if (d === -Infinity) { if (steps < 0) return; d = -60; } else d = Math.round((d + steps * size) * 10) / 10;
    p = d > -0.05 ? 1 : d <= -89.9 ? 0 : dbToPos(d);
  }
  r.pos = p; busy['p:' + r.id] = now + 1500;
  return cmd({ do: 'pos', id: r.id, v: p.toFixed(4) });
}
function toggleMute(r) {
  r.mute = !r.mute; busy['m:' + r.id] = Date.now() + 1500;
  return cmd({ do: 'mute', id: r.id, v: r.mute ? 1 : 0 });
}

function press(c, ctx) {
  if (folder && folder.map.has(ctx)) { folderPress(folder.map.get(ctx), ctx); return; }
  const s = c.settings || {};
  if (status !== 'ok' || !st) { fail(ctx); poll(); return; }
  let p = null;
  switch (c.action) {
    case 'meter': {   // 5.0: Druck oeffnet den Kanal-Ordner (oder schaltet stumm, je nach Einstellung)
      const r = row(s.id); if (!r) return fail(ctx);
      if (s.press !== 'mute' && openFolder(c, ctx, r)) return;
      p = toggleMute(r); break;
    }
    case 'mute': { const r = row(s.id); if (!r) return fail(ctx); p = toggleMute(r); break; }
    case 'solo': { const r = row(s.id); if (!r || !r.id.startsWith('ch:')) return fail(ctx); r.solo = !r.solo; busy['s:' + r.id] = Date.now() + 1500; p = cmd({ do: 'solo', id: r.id, v: r.solo ? 1 : 0 }); break; }
    case 'volume': {
      const r = row(s.id); if (!r) return fail(ctx);
      const size = +s.step || (pct(r.id) ? 5 : 2);
      p = stepVolume(r, s.dir === 'down' ? -1 : 1, size); break;
    }
    case 'scene': { const sc = (st.scenes || []).find(x => x.id === s.scene); if (!sc) return fail(ctx); st.scene = sc.id; p = cmd({ do: 'scene', id: sc.id }).then(() => ok(ctx)); break; }
    case 'duck': if (!st.duck) return fail(ctx); st.duck.on = !st.duck.on; busy.duck = Date.now() + 1500; p = cmd({ do: 'duck', v: st.duck.on ? 1 : 0 }); break;
    case 'rec': if (!st.rec) return fail(ctx); st.rec.on = !st.rec.on; busy.rec = Date.now() + 2500; p = cmd({ do: 'rec', v: st.rec.on ? 1 : 0 }); break;
    case 'mutegroup': {
      const i = +s.mg, g = (st.mg || [])[i]; if (!g) return fail(ctx);
      g.on = !g.on; busy['g:' + i] = Date.now() + 1500; p = cmd({ do: 'mg', id: i, v: g.on ? 1 : 0 }); break;
    }
    case 'muteall': {
      const ch = (st.rows || []).filter(r => r.id.startsWith('ch:')); if (!ch.length) return fail(ctx);
      const all = ch.every(r => r.mute), jobs = [];
      if (!all) { muteAllSet = ch.filter(r => !r.mute).map(r => r.id); muteAllSet.forEach(id => { const r = row(id); r.mute = false; jobs.push(toggleMute(r)); }); }
      else { const ids = muteAllSet && muteAllSet.length ? muteAllSet : ch.map(r => r.id); ids.forEach(id => { const r = row(id); if (r && r.mute) jobs.push(toggleMute(r)); }); muteAllSet = null; }
      p = Promise.all(jobs); break;
    }
    case 'play': case 'next': case 'prev': p = cmd({ do: 'media', k: c.action }); break;
    case 'undo': if (!st.undo || !st.undo.n) return fail(ctx); p = cmd({ do: 'undo' }).then(() => nextPoll(200)); break;
    case 'rule': { const r = (st.rules || []).find(x => x.id === s.rule); if (!r || r.off) return fail(ctx); p = cmd({ do: 'rule', id: r.id }).then(() => { ok(ctx); nextPoll(200); }); break; }
    case 'duckpreset': { const d = (st.dp || []).find(x => x.k === s.dp); if (!d) return fail(ctx); p = cmd({ do: 'duckp', k: d.k }).then(() => { ok(ctx); nextPoll(200); }); break; }   // 5.3
    case 'replay': { if (!st.replay || !st.replay.on) return fail(ctx); c.replayAt = Date.now(); p = cmd({ do: 'replay' }).then(() => { ok(ctx); nextPoll(300); setTimeout(() => render(c, ctx, false), 4100); }); break; }   // 5.3
  }
  renderAll(false);
  if (p) p.catch(() => { fail(ctx); renderAll(false); });
}

// ================================================================ Kanal-Ordner (5.0)
// Druck auf eine Pegel-Taste: die Mischpult-Tasten dieser Seite werden zum Ordner fuer den Kanal –
// ZURUECK (die gedrueckte Taste), MUTE, LEISER, LAUTER, SOLO, 0 dB, EQ, COMP. Nach 30 s ohne Druck zurueck.
let folder = null, folderTimer = null, repeat = null;
const FOLDER_FN = ['mute', 'down', 'up', 'solo', 'zero', 'eq', 'comp'];
function openFolder(c, ctx, r) {
  const keys = [];
  ctxs.forEach((x, k) => { if (k !== ctx && x.device === c.device && x.controller !== 'Encoder' && x.pos) keys.push([k, x.pos]); });
  if (keys.length < 2) {   // zu wenig Mischpult-Tasten auf der Seite: kurzer Hinweis
    c.hint = Date.now() + 2200;
    sd.send({ event: 'setImage', context: ctx, payload: { image: dataUrl(K.hint('Mehr Mischpult-', 'Tasten nötig')) } });
    setTimeout(() => { const x = ctxs.get(ctx); if (x) { x.hint = 0; render(x, ctx, true); } }, 2200);
    return true;
  }
  keys.sort((a, b) => a[1].row - b[1].row || a[1].column - b[1].column);
  const fns = FOLDER_FN.filter(f => (f !== 'solo' || r.id.startsWith('ch:')) && ((f !== 'eq' && f !== 'comp') || !!r.eq));
  const map = new Map([[ctx, 'back']]);
  keys.forEach((k, i) => map.set(k[0], fns[i] || 'blank'));
  folder = { device: c.device, id: r.id, map };
  armFolder(); renderAll(true); nextPoll(60);
  return true;
}
function armFolder() { clearTimeout(folderTimer); folderTimer = setTimeout(closeFolder, 30000); }
function closeFolder() {
  if (!folder) return;
  const keys = [...folder.map.keys()];
  folder = null; clearTimeout(folderTimer); stopRepeat();
  keys.forEach(k => { const x = ctxs.get(k); if (x) render(x, k, true); });
}
function folderView(fn) {
  const r = row(folder.id);
  if (!r || status !== 'ok') return { state: 0, svg: fn === 'back' ? K.offline('Kanal fehlt') : K.blank() };
  const val = busy['p:' + r.id] > Date.now() ? fmt(r.id, r.pos) : r.val;
  switch (fn) {
    case 'back': return { state: 0, svg: K.fBack(r, level(r, 0), level(r, 1)) };
    case 'mute': return { state: r.mute ? 1 : 0, svg: K.mute(r, level(r, 2)) };
    case 'down': return { state: 0, svg: K.fStep(r, false, val) };
    case 'up': return { state: 0, svg: K.fStep(r, true, val) };
    case 'solo': return { state: r.solo ? 1 : 0, svg: K.solo(r, level(r, 2)) };
    case 'zero': return { state: 0, svg: K.fZero(r, pct(r.id) ? '50 %' : '0 dB') };
    case 'eq': return { state: 0, svg: K.fToggle(r, 'EQ', !!(r.eq && r.eq[0] && st.eqok), ['#5ff0a2', '#22a95a']) };
    case 'comp': return { state: 0, svg: K.fToggle(r, 'COMP', !!r.comp, ['#ffc977', '#f08f1c']) };
  }
  return { state: 0, svg: K.blank() };
}
function stopRepeat() { if (repeat) { clearTimeout(repeat.t1); clearInterval(repeat.t2); repeat = null; } }
function folderPress(fn, ctx) {
  armFolder();
  if (fn === 'back') { closeFolder(); return; }
  const r = row(folder.id);
  if (!r || status !== 'ok') { fail(ctx); return; }
  const step = pct(r.id) ? 5 : 2;
  let p = null;
  switch (fn) {
    case 'mute': p = toggleMute(r); break;
    case 'solo': r.solo = !r.solo; busy['s:' + r.id] = Date.now() + 1500; p = cmd({ do: 'solo', id: r.id, v: r.solo ? 1 : 0 }); break;
    case 'up': case 'down': {
      const dir = fn === 'up' ? 1 : -1;
      p = stepVolume(r, dir, step);
      stopRepeat();   // Taste halten = weiter
      repeat = { t1: setTimeout(() => { repeat.t2 = setInterval(() => { const x = row(folder ? folder.id : ''); if (!x) return stopRepeat(); armFolder(); stepVolume(x, dir, step); renderAll(false); }, 160); }, 450) };
      break;
    }
    case 'zero': {   // 0 dB (Ausgaenge: 100 % bleibt gefaehrlich – dort 50 %)
      const pos = pct(r.id) ? 0.5 : 1; r.pos = pos; busy['p:' + r.id] = Date.now() + 1500;
      p = cmd({ do: 'pos', id: r.id, v: pos.toFixed(4) }); break;
    }
    case 'eq': if (!r.eq) return fail(ctx); r.eq[0] = r.eq[0] ? 0 : 1; p = cmd({ do: 'eqon', id: r.id, v: r.eq[0] }); break;
    case 'comp': if (!r.eq) return fail(ctx); r.comp = !r.comp; p = cmd({ do: 'comp', id: r.id, v: r.comp ? 1 : 0 }); break;
    default: return;
  }
  renderAll(false);
  if (p) p.catch(() => fail(ctx));
}

function lists() {
  const rows = st && st.rows ? st.rows.map(r => ({ id: r.id, name: r.name, kind: r.id.startsWith('ch:') ? 'ch' : r.id.startsWith('grp:') ? 'grp' : 'out' })) : [];
  return {
    ok: status === 'ok', status, ver: st ? st.ver : null, rows,
    scenes: st && st.scenes ? st.scenes.map(x => ({ id: x.id, name: x.name })) : [],
    mg: st && st.mg ? st.mg.map((g, i) => ({ i, n: g.n })) : [],
    rules: st && st.rules ? st.rules.map(r => ({ id: r.id, n: r.n })) : null,
    dp: st && st.dp ? st.dp.map(d => ({ k: d.k, n: d.n })) : null,   // 5.3
    replay: !!(st && st.replay && st.replay.on),
  };
}

// ================================================================ Ereignisse der Stream-Deck-Software
function onMessage(m) {
  const ctx = m.context, a = (m.action || '').startsWith(PRE) ? m.action.slice(PRE.length) : null;
  const pl = m.payload || {};
  switch (m.event) {
    case 'willAppear':
      if (!a) return;
      ctxs.set(ctx, { action: a, settings: pl.settings || {}, controller: pl.controller || 'Keypad', last: {}, device: m.device, pos: pl.coordinates || null });
      if (folder && folder.device === m.device) closeFolder();   // Seite gewechselt
      render(ctxs.get(ctx), ctx, true);
      if (!timer) poll();
      break;
    case 'willDisappear':
      if (folder && folder.map.has(ctx)) closeFolder();
      ctxs.delete(ctx);
      break;
    case 'keyUp': stopRepeat(); break;
    case 'didReceiveSettings': {
      const c = ctxs.get(ctx); if (c) { c.settings = pl.settings || {}; render(c, ctx, true); }
      break;
    }
    case 'keyDown': { const c = ctxs.get(ctx); if (c) press(c, ctx); break; }
    case 'dialRotate': {
      const c = ctxs.get(ctx); if (!c || c.action !== 'volume') break;
      const r = row((c.settings || {}).id); if (!r || status !== 'ok') { fail(ctx); break; }
      const size = +(c.settings || {}).estep || (pct(r.id) ? 2 : 1);
      const pr = stepVolume(r, pl.ticks || 0, size); render(c, ctx, false);
      if (pr) pr.catch(() => fail(ctx));
      break;
    }
    case 'dialDown': case 'touchTap': {
      const c = ctxs.get(ctx); if (!c || c.action !== 'volume') break;
      const r = row((c.settings || {}).id); if (!r || status !== 'ok') { fail(ctx); break; }
      toggleMute(r).catch(() => fail(ctx)); render(c, ctx, false);
      break;
    }
    case 'propertyInspectorDidAppear':
    case 'sendToPlugin':
      if (m.event === 'sendToPlugin' && !(pl && pl.req === 'lists')) break;
      request('GET', '/api/state').then(s => { if (s && s.rows) { st = s; status = 'ok'; } }, e => { status = e.message === 'nocfg' ? 'nocfg' : e.message === 'auth' ? 'auth' : 'offline'; })
        .then(() => sd && sd.send({ action: m.action, context: ctx, event: 'sendToPropertyInspector', payload: lists() }));
      break;
  }
}

if (!args.port || !args.pluginUUID || !args.registerEvent) { log('Bitte aus der Stream-Deck-Software starten.'); process.exit(1); }
connectWs(args.port, api => {
  sd = api;
  sd.send({ event: args.registerEvent, uuid: args.pluginUUID });
  log('verbunden');
}, onMessage, () => process.exit(0));
