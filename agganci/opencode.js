// Messo qui da Zanmato. Dà a ogni modello solo le funzioni accese nella scheda Harness.
// Le scelte sono in funzioni.json, qui accanto. Per togliere tutto basta cancellare questa cartella.
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';

const FILE = fileURLToPath(new URL('./funzioni.json', import.meta.url));
const INTERNI = { ricerca: ['websearch', 'webfetch'], aiutanti: ['subagent'] };
let firma = '', scelte = {};

function leggi() {
  try {
    const i = fs.statSync(FILE), ora = i.mtimeMs + '/' + i.size;
    if (ora !== firma) { scelte = JSON.parse(fs.readFileSync(FILE, 'utf8')); firma = ora; }
  } catch (e) { if (e.code === 'ENOENT') { scelte = {}; firma = ''; } }                     // scritto a metà: restano le scelte di prima
  return scelte;
}
const chiama = (nome) => nome.replace(/[^A-Za-z0-9_-]/g, '_') + '_';                         // come OpenCode nomina gli strumenti di un server

/* Una domanda su immagini o video a un modello che vede, sempre su questo llama.cpp. */
async function chiedi(c, occhi, testo, parti, signal) {
  const r = await fetch(c.indirizzo + '/v1/chat/completions', { method: 'POST', headers: { 'content-type': 'application/json' }, signal: signal || AbortSignal.timeout(600000),
    body: JSON.stringify({ model: occhi, max_tokens: 2000, temperature: 0.2, chat_template_kwargs: { enable_thinking: false }, messages: [{ role: 'user', content: [{ type: 'text', text: testo }, ...parti] }] }) });
  const j = await r.json().catch(() => ({})), risposta = j.choices?.[0]?.message?.content?.trim();
  if (!risposta) throw new Error(j.error?.message || 'llama.cpp answered ' + r.status);
  return risposta;
}

/* Chi non vede le immagini le riceve descritte. Più immagini insieme si guardano insieme, così restano i legami fra l'una e l'altra. */
async function descrivi(ctx, c, occhi, foto, domanda) {
  const chiave = 'immagini/' + createHash('sha256').update([occhi, domanda, ...foto.map((f) => f.dati)].join('|')).digest('hex');
  let testo = await ctx.storage.get(chiave);
  if (!testo) {
    testo = await chiedi(c, occhi, 'Another assistant cannot see ' + (foto.length > 1 ? 'these ' + foto.length + ' images, given in order,' : 'this image') + ' and relies on your words. Describe ' + (foto.length > 1 ? 'each one, then what changes from one to the next and how they relate' : 'it precisely') +
      ': subjects, shapes, positions, actions, colors, setting. If there is text, copy it exactly. Say when something is unclear instead of guessing.' + (domanda ? '\nThe user asked: ' + domanda : ''),
      foto.map((f) => ({ type: 'image_url', image_url: { url: 'data:' + f.tipo + ';base64,' + f.dati } })));
    await ctx.storage.set(chiave, testo);
  }
  return 'you cannot see images, so ' + occhi + ' described ' + (foto.length > 1 ? 'all ' + foto.length + ' of them' : 'it') + ' for you:\n' + testo;
}
/* Un'immagine allegata, oppure quella restituita da uno strumento (un file letto, una schermata del browser). */
function immagine(p) {
  const s = p.media?.source, d = p.type === 'file' && /^data:(image\/[^;]+);base64,(.+)$/s.exec(p.uri || '');
  if (p.type === 'media' && s?.type === 'base64' && /^image\//.test(s.mediaType || '')) return { dati: s.data, tipo: s.mediaType, nome: p.filename };
  return d ? { dati: d[2], tipo: d[1], nome: (p.name || '').split(/[\\/]/).pop() } : null;
}
async function presta(ctx, c, occhi, messaggi) {
  const gira = async (lista, domanda) => {
    const qui = lista.map((p, i) => ({ i, foto: p && typeof p === 'object' ? immagine(p) : null })).filter((x) => x.foto);
    if (qui.length) {
      const t = await descrivi(ctx, c, occhi, qui.map((x) => x.foto), domanda).catch((e) => 'the description failed: ' + e.message + '. Tell the user.');
      qui.forEach((x, n) => { lista[x.i] = { type: 'text', text: '[Image' + (x.foto.nome ? ' ' + x.foto.nome : '') + ': ' + (n ? 'described above' : t) + ']' }; });
    }
    for (const p of lista) if (p && typeof p === 'object') for (const v of Object.values(p)) if (Array.isArray(v)) await gira(v, domanda); else if (v && typeof v === 'object') for (const w of Object.values(v)) if (Array.isArray(w)) await gira(w, domanda);
  };
  let domanda = '';
  for (const m of messaggi) {
    if (!Array.isArray(m.content)) continue;
    if (m.role === 'user') domanda = m.content.filter((x) => x.type === 'text').map((x) => x.text).join('\n').slice(0, 600);
    await gira(m.content, domanda);
  }
}

/* Strumento per i video: llama.cpp li legge fotogramma per fotogramma, con i secondi. Vale anche per chi non vede. */
const guarda = {};                                                                             // conversazione -> modello che guarda
const VIDEO = (ctx) => ({
  name: 'watch_video', description: 'Watch a local video file and answer a question about what happens in it, in order and with the seconds. No sound.',
  input: { type: 'object', properties: { path: { type: 'string', description: 'Path of the video file' }, question: { type: 'string', description: 'What to look for' } }, required: ['path', 'question'], additionalProperties: false },
  options: { codemode: false },
  execute: async ({ path: file, question }, x) => {
    const c = leggi(), intero = path.resolve(ctx.location.directory, file);
    await ctx.permission.assert({ sessionID: x.sessionID, agent: x.agent, source: { type: 'tool', messageID: x.messageID, id: x.id }, action: 'read', resources: [intero], save: [intero] });
    const peso = fs.statSync(intero).size;
    if (peso > 200e6) return { content: 'The video is too big (' + Math.round(peso / 1e6) + ' MB, limit 200). Ask the user for a shorter one.' };
    try { return { content: await chiedi(c, guarda[x.sessionID], 'Watch the video in order and answer. Give the seconds. Report only what is visible and say when you are not sure.\n' + question, [{ type: 'input_video', input_video: { data: fs.readFileSync(intero).toString('base64') } }], x.signal) }; }
    catch (e) { return { content: 'The video could not be watched: ' + e.message + (/load image|audio file/i.test(e.message) ? '. llama.cpp needs ffmpeg and ffprobe to read videos: they must be in its PATH.' : '') + ' Tell the user.' }; }
  },
});

export default {
  id: 'zanmato',
  async setup(ctx) {
    await ctx.mcp.transform((e) => {
      const c = leggi(), modelli = Object.values(c.modelli || {});
      for (const [k, s] of Object.entries(c.server || {})) {
        if (s.mio) { if (modelli.some((m) => m[k] === true)) e.set(s.nome, { ...s.mio, codemode: false }); }
        else if (modelli.some((m) => k in m)) e.update(s.nome, (x) => { x.codemode = false; });  // strumento già dell'utente: così si può dare o togliere per modello
      }
    });
    await ctx.tool.transform((e) => { if (Object.values(leggi().modelli || {}).some((m) => m.video)) e.add(VIDEO(ctx)); });
    await ctx.session.hook('context', async (ev) => {
      const c = leggi(), m = (c.modelli || {})[ev.model.providerID + '/' + ev.model.id] || {};
      const togli = (si) => { for (const n of Object.keys(ev.tools)) if (si(n)) delete ev.tools[n]; };
      for (const [k, s] of Object.entries(c.server || {})) {
        const p = chiama(s.nome), acceso = m[k] ?? !s.mio;
        if (!acceso) togli((n) => n.startsWith(p));
        else if (s.solo) togli((n) => n.startsWith(p) && !s.solo.includes(n.slice(p.length)));
      }
      for (const [k, nomi] of Object.entries(INTERNI)) if (m[k] === false) togli((n) => nomi.includes(n));
      if (m.video) guarda[ev.sessionID] = m.video; else togli((n) => n === 'watch_video');
      if (m.occhi) await presta(ctx, c, m.occhi, ev.messages);
    });
    let attesa; const guardia = fs.watch(fileURLToPath(new URL('.', import.meta.url)), () => { clearTimeout(attesa); attesa = setTimeout(() => { ctx.mcp.reload().catch(() => {}); ctx.tool.reload().catch(() => {}); }, 150); });
    return () => { clearTimeout(attesa); guardia.close(); };
  },
};
