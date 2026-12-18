// Gira tutte le schede di Zanmato come una persona e cerca difetti visibili: errori della pagina, testi che escono dai bordi,
// frasi italiane rimaste nella versione inglese. Serve WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333.
// Uso: node prova/giro.mjs [cartella-foto]
import fs from 'node:fs';
import path from 'node:path';

const foto = process.argv[2] || '';
const p = (await (await fetch('http://127.0.0.1:9333/json/list')).json()).find((x) => x.type === 'page');
const ws = new WebSocket(p.webSocketDebuggerUrl); await new Promise((r) => (ws.onopen = r));
let n = 0; const attese = new Map(), errori = [];
ws.onmessage = (e) => {
  const m = JSON.parse(e.data);
  if (m.id) return attese.get(m.id)?.(m);
  if (m.method === 'Runtime.exceptionThrown') errori.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text);
  if (m.method === 'Log.entryAdded' && (m.params.entry.level === 'error' || m.params.entry.level === 'warning')) errori.push(m.params.entry.text + (m.params.entry.url ? ' (' + m.params.entry.url + ')' : ''));
  if (m.method === 'Runtime.consoleAPICalled' && (m.params.type === 'error' || m.params.type === 'warning')) errori.push(m.params.args.map((a) => a.value ?? a.description).join(' '));
};
const c = (method, params = {}) => new Promise((r) => { const id = ++n; attese.set(id, r); ws.send(JSON.stringify({ id, method, params })); });
const js = async (e) => { const r = await c('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true }); if (r.result.exceptionDetails) throw new Error(e + ': ' + r.result.exceptionDetails.exception?.description); return r.result.result?.value; };
const pausa = (ms) => new Promise((r) => setTimeout(r, ms));
await c('Runtime.enable'); await c('Log.enable');
await c('Page.reload', { ignoreCache: true }); await pausa(2500);
await c('Emulation.setDeviceMetricsOverride', { width: 400, height: 600, deviceScaleFactor: 1, mobile: false });

await js('inGiro() && chiudiGiro()');
const lingua = await js('S.lingua === "en" || document.documentElement.lang === "en" ? "en" : "it"');
// parole che compaiono solo nelle frasi italiane del dizionario, mai in quelle inglesi
const EN = new Function(fs.readFileSync(new URL('../ui/en.js', import.meta.url), 'utf8') + '\nreturn EN;')();
const parole = (t) => t.toLowerCase().match(/\p{L}[\p{L}’']*/gu) || [];
const inglesi = new Set(Object.values(EN).flatMap(parole));
const soloIt = new Set(Object.keys(EN).flatMap(parole).filter((w) => w.length >= 3 && !inglesi.has(w)));
const italiano = { test: (t) => parole(t).some((w) => soloIt.has(w)) };
const difetti = [];
const segna = (dove, cosa) => difetti.push(dove + ': ' + cosa);

async function controlla(dove) {
  const r = JSON.parse(await js(`JSON.stringify((() => {
    const fuori = [], testi = [];
    const vw = document.documentElement.clientWidth;
    for (const el of document.querySelectorAll('body *')) {
      const st = getComputedStyle(el); if (st.display === 'none' || st.visibility === 'hidden' || el.closest('[hidden]')) continue;
      const b = el.getBoundingClientRect(); if (!b.width || !b.height) continue;
      if (b.right > vw + 1 && !el.closest('pre, .registro, [data-scorre]')) fuori.push((el.id || el.className || el.tagName) + ' ' + Math.round(b.right) + 'px');
      if (el.scrollWidth > el.clientWidth + 1 && st.overflowX === 'visible' && el.children.length === 0 && el.clientWidth > 0) fuori.push('testo tagliato in ' + (el.id || el.className || el.tagName) + ': ' + el.textContent.trim().slice(0, 50));
      for (const t of el.childNodes) if (t.nodeType === 3 && t.textContent.trim() && !el.closest('[translate=no], pre, code, bdi, .registro')) testi.push(t.textContent.trim());
      for (const a of ['title', 'aria-label', 'placeholder']) if (el.getAttribute(a)) testi.push(el.getAttribute(a));
    }
    return { fuori: [...new Set(fuori)], testi: [...new Set(testi)] };
  })())`));
  for (const f of r.fuori) segna(dove, 'esce dal bordo: ' + f);
  if (lingua === 'en') for (const t of r.testi) if (italiano.test(t)) segna(dove, 'italiano nella versione inglese: «' + t.slice(0, 120) + '»');
  for (const e of errori.splice(0)) segna(dove, 'errore della pagina: ' + e);
  if (foto) { const q = await c('Page.captureScreenshot', { format: 'png' }); fs.writeFileSync(path.join(foto, lingua + '-' + dove.replace(/[^\w-]+/g, '_') + '.png'), Buffer.from(q.result.data, 'base64')); }
}

const schede = await js('[...document.querySelectorAll("[data-scheda]")].filter(b => !b.hidden).map(b => b.dataset.scheda)');
for (const s of schede) {
  await js(`document.querySelector('[data-scheda="${s}"]').click()`); await pausa(700);
  await controlla(s);
  // in fondo alla scheda: il resto dei contenuti
  await js(`(() => { const p = document.querySelector('#scheda-${s}') || document.scrollingElement; p.scrollTop = p.scrollHeight; for (const x of document.querySelectorAll('*')) if (x.scrollHeight > x.clientHeight + 20 && getComputedStyle(x).overflowY !== 'visible') x.scrollTop = x.scrollHeight; })()`); await pausa(300);
  await controlla(s + '-fondo');
  // apre ogni sezione chiusa (details, pulsanti con aria-expanded) e ricontrolla
  const aperte = await js(`(() => { let k = 0; for (const d of document.querySelectorAll('#scheda-${s} details:not([open])')) { d.open = true; k++; } for (const b of document.querySelectorAll('#scheda-${s} [aria-expanded="false"]')) { b.click(); k++; } return k; })()`);
  if (aperte) { await pausa(500); await controlla(s + '-aperta'); }
}
await js(`document.querySelector('[data-scheda="riassunto"]').click()`);
// il giro guidato, passo per passo, e il messaggio del primo modello
for (const quale of ['TAPPE', 'PRIMO']) {
  await js('apriGiro(' + quale + ')');
  for (let i = 0, n = await js('G.tappe.length'); i < n; i++) { if (i) await js('avantiGiro()'); await pausa(900); await controlla('guida-' + quale.toLowerCase() + '-' + i); }
  await js('chiudiGiro()');
}
ws.close();
console.log(lingua + ': ' + schede.length + ' schede, ' + difetti.length + ' difetti');
for (const d of [...new Set(difetti)]) console.log('  ' + d);
process.exit(difetti.length ? 1 : 0);
