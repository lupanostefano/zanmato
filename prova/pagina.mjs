// Guida la pagina di Zanmato come farebbe una persona. Serve WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333
import fs from 'node:fs';

export async function apri({ giro = false, porta = 9333, attesa = 60000 } = {}) {
  const fine = Date.now() + attesa; let p;
  while (!p) {
    p = await fetch(`http://127.0.0.1:${porta}/json/list`).then((r) => r.json()).then((l) => l.find((x) => x.type === 'page' && x.url.includes('index.html')), () => null);
    if (!p) { if (Date.now() > fine) throw new Error('La pagina di Zanmato non si apre'); await new Promise((r) => setTimeout(r, 500)); }
  }
  const ws = new WebSocket(p.webSocketDebuggerUrl); await new Promise((r, no) => { ws.onopen = r; ws.onerror = no; });
  let n = 0; const attese = new Map(); ws.onmessage = (e) => { const m = JSON.parse(e.data); attese.get(m.id)?.(m); };
  const chiama = (method, params = {}) => new Promise((r) => { const id = ++n; attese.set(id, r); ws.send(JSON.stringify({ id, method, params })); });
  const js = async (e) => { const r = await chiama('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true }); if (r.result.exceptionDetails) throw new Error(e + '\n' + (r.result.exceptionDetails.exception?.description || '')); return r.result.result.value; };
  const aspetta = async (e, ms, cosa) => { const fine = Date.now() + ms; for (;;) { const v = await js(e); if (v) return v; if (Date.now() > fine) throw new Error('Tempo scaduto: ' + cosa + '\n' + await js('JSON.stringify({stato:S&&S.stato,errore:S&&S.errore,modello:S&&S.modello,scarico:S&&S.aggiungi&&S.aggiungi.scarico,voci:[...voci.values()].slice(-12).map(v=>v.testo+(v.dettaglio?" | "+v.dettaglio:""))},null,1)')); await new Promise((r) => setTimeout(r, 500)); } };
  const foto = async (f) => { const q = await chiama('Page.captureScreenshot', { format: 'png' }); fs.writeFileSync(f, Buffer.from(q.result.data, 'base64')); };
  const premi = async (sel) => { await aspetta(`!!document.querySelector(${JSON.stringify(sel)})`, 10000, 'pulsante ' + sel); await js(`document.querySelector(${JSON.stringify(sel)}).click()`); await new Promise((r) => setTimeout(r, 400)); };
  await aspetta('typeof S !== "undefined" && !!S && S.stato !== ""', 30000, 'primo stato');
  await js("S.fissato || manda('fissa', { v: true })");
  // su un profilo nuovo parte il giro guidato: chi prova altro lo salta
  if (await js('ricordato() === "" && !S.modelli.length && S.stato === "spento" || inGiro()')) { await aspetta('inGiro()', 10000, 'giro guidato'); if (!giro) await premi('#giro-basta'); }
  return { js, aspetta, foto, premi, vai: (s) => premi(`nav [data-scheda="${s}"]`), chiudi: () => ws.close() };
}
