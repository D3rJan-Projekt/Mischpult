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
    const r = http.request({ host: '127.0.0.1', port: c.port, path: p, method, headers: { 'X-Code': String(c.code), 'Content-Length': 0 }, timeout: 3000 }, res => {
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

function view(c) {   // was die Taste zeigen soll: { state, title, feedback }
  const s = c.settings || {}, a = c.action;
  if (status !== 'ok' || !st) {
    const t = status === 'nocfg' ? 'Stream Deck\nim Pult an' : status === 'auth' ? 'Code?' : 'Mischpult\naus';
    return { state: 0, title: t, feedback: { title: 'Mischpult', value: status === 'nocfg' ? 'aus' : '–', indicator: 0 } };
  }
  switch (a) {
    case 'mute': case 'solo': case 'volume': {
      const r = row(s.id);
      if (!r) return { state: 0, title: s.id ? 'fehlt' : 'Kanal\nwählen', feedback: { title: 'Kanal wählen', value: '', indicator: 0 } };
      const name = short(r.name, 10);
      if (a === 'mute') return { state: r.mute ? 1 : 0, title: name };
      if (a === 'solo') return { state: r.solo ? 1 : 0, title: name };
      const val = busy['p:' + r.id] > Date.now() ? fmt(r.id, r.pos) : r.val;
      return { state: 0, title: name + '\n' + (r.mute ? 'MUTE' : val), feedback: { title: short(r.name, 14), value: r.mute ? 'MUTE' : val, indicator: { value: Math.round(r.pos * 100), opacity: r.mute ? 0.35 : 1 } } };
    }
    case 'scene': {
      const sc = (st.scenes || []).find(x => x.id === s.scene);
      if (!sc) return { state: 0, title: s.scene ? 'fehlt' : 'Szene\nwählen' };
      return { state: st.scene === sc.id ? 1 : 0, title: short(sc.name, 10) };
    }
    case 'duck':
      if (!st.duck) return { state: 0, title: 'aus' };
      return { state: st.duck.on ? 1 : 0, title: st.duck.on ? short(st.duck.who || 'AN', 10) : 'AUS' };
    case 'rec':
      if (!st.rec) return { state: 0, title: 'aus' };
      return { state: st.rec.on ? 1 : 0, title: st.rec.on ? (st.rec.t || 'REC') : 'REC' };
    case 'mutegroup': {
      const g = (st.mg || [])[+s.mg];
      if (!g) return { state: 0, title: st.mg && st.mg.length ? 'Gruppe\nwählen' : 'keine\nGruppen' };
      return { state: g.on ? 1 : 0, title: short(g.n, 10) };
    }
    case 'muteall': {
      const ch = (st.rows || []).filter(r => r.id.startsWith('ch:'));
      return { state: ch.length && ch.every(r => r.mute) ? 1 : 0, title: '' };
    }
    case 'play': return { state: 0, title: st.np ? short(st.np.t || '', 10) : '' };
  }
  return { state: 0, title: '' };
}

let sd = null;
function render(c, ctx, force) {
  if (!sd) return;
  const v = view(c), last = c.last || (c.last = {});
  const multi = ['mute', 'solo', 'scene', 'duck', 'rec', 'mutegroup', 'muteall'].includes(c.action);
  if (multi && (force || last.state !== v.state)) { last.state = v.state; sd.send({ event: 'setState', context: ctx, payload: { state: v.state } }); }
  if (v.title !== undefined && (force || last.title !== v.title)) { last.title = v.title; sd.send({ event: 'setTitle', context: ctx, payload: { title: v.title } }); }
  if (c.controller === 'Encoder' && v.feedback) {
    const fb = JSON.stringify(v.feedback);
    if (force || last.fb !== fb) { last.fb = fb; sd.send({ event: 'setFeedback', context: ctx, payload: v.feedback }); }
  }
}
function renderAll(force) { ctxs.forEach((c, ctx) => render(c, ctx, force)); }

function poll() {
  timer = null;
  if (!ctxs.size) return;
  request('GET', '/api/state').then(s => {
    if (!s || !s.rows) { nextPoll(250); return; }   // das Pult baut den Zustand erst beim ersten Abruf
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
    st = s; status = 'ok'; renderAll(false); nextPoll();
  }, e => {
    status = e.message === 'nocfg' ? 'nocfg' : e.message === 'auth' ? 'auth' : 'offline';
    renderAll(false); nextPoll(2000);
  });
}
function nextPoll(ms) {
  if (!ctxs.size) return;
  if (timer) clearTimeout(timer);
  timer = setTimeout(poll, ms === undefined ? 400 : ms);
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
  const s = c.settings || {};
  if (status !== 'ok' || !st) { fail(ctx); poll(); return; }
  let p = null;
  switch (c.action) {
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
  }
  renderAll(false);
  if (p) p.catch(() => { fail(ctx); renderAll(false); });
}

function lists() {
  const rows = st && st.rows ? st.rows.map(r => ({ id: r.id, name: r.name, kind: r.id.startsWith('ch:') ? 'ch' : r.id.startsWith('grp:') ? 'grp' : 'out' })) : [];
  return {
    ok: status === 'ok', status, ver: st ? st.ver : null, rows,
    scenes: st && st.scenes ? st.scenes.map(x => ({ id: x.id, name: x.name })) : [],
    mg: st && st.mg ? st.mg.map((g, i) => ({ i, n: g.n })) : [],
  };
}

// ================================================================ Ereignisse der Stream-Deck-Software
function onMessage(m) {
  const ctx = m.context, a = (m.action || '').startsWith(PRE) ? m.action.slice(PRE.length) : null;
  const pl = m.payload || {};
  switch (m.event) {
    case 'willAppear':
      if (!a) return;
      ctxs.set(ctx, { action: a, settings: pl.settings || {}, controller: pl.controller || 'Keypad', last: {} });
      render(ctxs.get(ctx), ctx, true);
      if (!timer) poll();
      break;
    case 'willDisappear':
      ctxs.delete(ctx);
      break;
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
