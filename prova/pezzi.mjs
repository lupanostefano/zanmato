// La pagina vera dentro Chrome, con stati costruiti apposta: quelli rari, che col programma acceso non capitano a comando.
// Uso: node prova/pezzi.mjs [cartella-foto]
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { fileURLToPath, pathToFileURL } from 'node:url';

const qui = path.dirname(fileURLToPath(import.meta.url)), foto = process.argv[2] || '';
const chrome = [process.env.CHROME, 'C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find((f) => f && fs.existsSync(f));
if (!chrome) throw new Error('Serve Chrome o Edge.');
const casa = fs.mkdtempSync(path.join(os.tmpdir(), 'zanmato-pezzi-'));
const proc = spawn(chrome, ['--headless=new', '--remote-debugging-port=0', '--user-data-dir=' + casa, '--no-first-run', '--allow-file-access-from-files', 'about:blank'], { stdio: 'ignore' });
const pausa = (ms) => new Promise((r) => setTimeout(r, ms));
let porta = ''; for (let i = 0; i < 150 && !porta; i++) { try { porta = fs.readFileSync(path.join(casa, 'DevToolsActivePort'), 'utf8').split('\n')[0]; } catch { await pausa(100); } }
const p = (await (await fetch('http://127.0.0.1:' + porta + '/json/list')).json()).find((x) => x.type === 'page');
const ws = new WebSocket(p.webSocketDebuggerUrl); await new Promise((r) => (ws.onopen = r));
let n = 0, rossi = 0; const attese = new Map(), errori = [];
ws.onmessage = (e) => { const m = JSON.parse(e.data); if (m.id) attese.get(m.id)?.(m); else if (m.method === 'Runtime.exceptionThrown') errori.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text); };
const c = (method, params = {}) => new Promise((r) => { const id = ++n; attese.set(id, r); ws.send(JSON.stringify({ id, method, params })); });
const js = async (e) => { const r = await c('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true }); if (r.result.exceptionDetails) throw new Error(e + ': ' + (r.result.exceptionDetails.exception?.description || '')); return r.result.result.value; };
const vero = (si, cosa) => { if (!si) rossi++; console.log((si ? '  ok   ' : '  NO   ') + cosa); };
const scatta = async (nome) => { if (foto) fs.writeFileSync(path.join(foto, nome + '.png'), Buffer.from((await c('Page.captureScreenshot')).result.data, 'base64')); };

const VALORI = { c: 8192, kv: 'f16', strati: -1, anticipo: null, blocco: 512 };
const base = (altro) => Object.assign({ tipo: 'stato', stato: 'spento', da: Date.now(), porta: 8080, errore: null, attivita: 'ferma', velocita: 0, modello: null, schede: [], ram: { usata: 8, totale: 32, llama: 0 }, riservata: { usata: 10, totale: 60, llama: 0 }, liberati: 0,
  avvioNome: '', giro: 'fatto', prova: { fase: '', id: '', da: 0, errore: '' }, modelli: [], aggiungi: { scheda: 0, posti: [], catalogo: [], scarico: { fase: '', id: '', errore: '' }, impegnato: false } }, altro);
const demo = (tweak) => ({ id: 'demo', file: 'C:\\m\\demo.gguf', nome: 'Demo', gb: 5, contesto: 8192, vista: false, avvio: true, occupa: 6, errore: '', tweak: Object.assign({ ora: VALORI, iniziali: VALORI, maxContesto: 65536, maxStrati: 33, prove: [] }, tweak) });
const acceso = (altro) => base(Object.assign({ stato: 'acceso', modello: { id: 'demo', nome: 'Demo', stato: 'pronto', da: Date.now(), contesto: 8192, usato: 0, schede: [], fuori: 0 }, modelli: [demo()] }, altro));
const apri = async (w = 400, h = 600, lingua = 'it') => {
  await c('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: false });
  await c('Page.navigate', { url: pathToFileURL(path.join(qui, '../ui/index.html')).href + '?l=' + lingua });
  for (let i = 0; i < 100 && !(await js('document.readyState === "complete" && typeof ricevi === "function" && typeof apriGiro === "function"').catch(() => false)); i++) await pausa(50);
  await js('window.PROVA = { mandati: [], comando(m) { this.mandati.push(m.cmd); } }; disegnaHarness = () => {}; 0');   // Harness ha bisogno dei dati di OpenCode: qui non serve
};
const stato = (s) => js('ricevi(' + JSON.stringify(s) + ')');
const testo = (s) => js('(document.querySelector(' + JSON.stringify(s) + ')||{}).innerText || ""');
const clic = (s) => js('document.querySelector(' + JSON.stringify(s) + ').click()');

try {
  await c('Runtime.enable'); await c('Page.enable');

  console.log('Togliere un modello che sta rispondendo');
  await apri(); await stato(acceso({ attivita: 'scrive' })); await js('vai("modelli"); gestisce = true; disegnaModelli()'); await clic('[data-az="togli"]');
  vero(/risposta in corso si perde/.test(await testo('#domanda')), 'avvisa che la risposta si perde');
  await stato(acceso()); vero(/resta sul disco/.test(await testo('#domanda')), 'quando ha finito torna la domanda normale');
  await js('chiudiDomanda()'); await stato(acceso({ attivita: 'scrive', modelli: [demo(), Object.assign(demo(), { id: 'altro', nome: 'Altro' })] })); await clic('[data-az="togli"][data-id="altro"]');
  vero(!/si perde/.test(await testo('#domanda')), 'per un modello fermo non spaventa');

  console.log('Tweak');
  const prova = (v, altro) => Object.assign({ t: 1, valori: Object.assign({}, VALORI, v), scrive: 50, legge: 800, righe: 140, risposta: 300, letti: 4000, scritti: 600, posto: 'x', oscilla: 0 }, altro);
  const fissa = Object.assign({}, VALORI, { kv: null });
  await apri(); await stato(acceso({ modelli: [demo({ ora: fissa, iniziali: fissa, prove: [prova({ kv: null, c: 4096 })] })] })); let caduta = ''; try { await js('vai("tweak")'); } catch (e) { caduta = String(e); }
  vero(!caduta && /contesto 4/i.test(await testo('#t-prove')) && (await testo('#t-prova')) !== '', 'si apre anche se la memoria della chat è decisa altrove' + (caduta ? ': ' + caduta.slice(0, 160) : ''));

  const buona = prova({}, { scrive: 100, confronto: { con: 'stessi', scrive: 50, legge: 800, oscilla: 0 } });
  await apri(); await stato(acceso({ modelli: [demo({ prove: [buona] })] })); await js('vai("tweak")'); vero(/\+100%/.test(await testo('#t-salto')), 'una misura riuscita mostra il suo numero');
  await stato(acceso({ modelli: [demo({ prove: [buona] })], prova: { fase: 'misura', id: 'demo', da: Date.now(), errore: '' } }));
  await stato(acceso({ modelli: [demo({ prove: [buona] })], prova: { fase: '', id: 'demo', da: Date.now(), errore: 'La misura non è riuscita: risposta 500.' } }));
  vero((await testo('#t-salto')) === '' && /non è riuscita/.test(await testo('#t-nota')), 'una rimisura fallita lo dice e non ripete il numero vecchio');

  const ti = { nome: 'RTX 3090 Ti', totale: 24, usata: 1, llama: 0 }, liscia = { nome: 'RTX 3090', totale: 24, usata: 21, llama: 0 };
  for (const schede of [[ti, liscia], [liscia, ti]]) {
    await apri(); await stato(acceso({ schede })); await js('vai("tweak"); T.stime.set(chiaveStima(), [{ nome: "RTX 3090", gb: 10 }]); disegnaTweak()');
    vero(/RTX 3090(?! Ti)/.test(await testo('#t-stima')) && /21,0 GB/.test(await testo('#t-nota')), 'la stima va alla scheda giusta, ordine ' + schede.map((x) => x.nome).join(', '));
  }

  console.log('Giro guidato');
  await apri(); await stato(base({ giro: '' })); await js('fineApertura(); passa_a(6)'); await pausa(400);
  await clic('#giro-si'); await pausa(85); await clic('#giro-si'); await pausa(400);
  vero(await js('inGiro() && G.passo === 7') && /Scegli il primo modello/.test(await testo('#giro-si')), 'un doppio clic su Avanti non salta la scelta del modello');

  await apri(); await stato(acceso({ giro: 'visto' })); vero(/primo modello è pronto/.test(await testo('#giro')), 'il primo modello pronto si annuncia');
  await stato(base({ giro: 'fatto', modelli: [demo()] })); vero(!(await js('inGiro()')), 'se intanto si spegne, l’annuncio si chiude');
  await stato(acceso({ giro: 'fatto' })); vero(await js('inGiro()'), 'e torna quando il modello è di nuovo pronto');

  // schermi piccoli con Windows ingrandito: 1366 × 768 al 200% lascia 312 punti, 1920 × 1080 al 300% ne lascia 288
  for (const lingua of ['it', 'en']) for (const h of [600, 444, 330, 288]) {
    await apri(400, h, lingua); await stato(base({ giro: '' })); await js('fineApertura()'); await pausa(350);
    for (const passo of [0, 1, 4, 7]) {
      if (passo) { await js('passa_a(' + passo + ')'); await pausa(450); }
      const fuori = await js('[...document.querySelectorAll("#giro-testo h2, #giro-testo button:not([hidden])")].filter((e) => { const r = e.getBoundingClientRect(); return r.top < 0 || r.bottom > innerHeight || !document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2)?.closest("#giro-testo"); }).map((e) => e.id || e.innerText).join(", ")');
      if (fuori || passo === 0) vero(!fuori, lingua + ', finestra alta ' + h + ', passo ' + passo + ': titolo e pulsanti si vedono' + (fuori ? ' (fuori: ' + fuori + ')' : ''));
      if (lingua === 'it' && (passo === 0 || passo === 7)) await scatta('giro-' + h + '-' + passo);
    }
  }
  vero(errori.length === 0, 'nessun errore nella pagina' + (errori.length ? ': ' + errori[0].slice(0, 200) : ''));
} finally { await c('Browser.close').catch(() => {}); await pausa(500); if (proc.exitCode === null) proc.kill(); await pausa(300); fs.rmSync(casa, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }); }
console.log(rossi ? rossi + ' prove non passate.' : 'Tutto bene.'); process.exit(rossi ? 1 : 0);
