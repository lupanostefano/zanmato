// Collaudo da capo a fondo su un PC vero o su una macchina pulita di GitHub: primo avvio, modello scaricato, ON, testo, foto, video, misura, OFF.
// node prova/collaudo.mjs <cartella delle foto> [en|it]
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { apri } from './pagina.mjs';

const dove = process.argv[2] || 'foto'; fs.mkdirSync(dove, { recursive: true });
const p = await apri({ giro: true }), ok = (t) => console.log('  OK  ' + t);
const deve = (v, t) => { if (!v) throw new Error('Non va: ' + t); ok(t); };
const foto = (n) => p.foto(path.join(dove, n + '.png'));

if (process.argv[3]) deve(await p.js('document.documentElement.lang') === process.argv[3], 'lingua ' + process.argv[3]);
console.log('PC:', await p.js('JSON.stringify({schede:S.schede.map(s=>s.nome+" "+s.totale+" GB"),motore:S.motore,ram:S.ram,lingua:document.documentElement.lang})'));
deve(await p.js('S.stato') === 'spento', 'al primo avvio è spento');
// il giro guidato parte da solo, una volta. Lo percorro tutto: il testo sta nella finestra e non copre mai il pezzo acceso né l'anello
deve(await p.js('inGiro() && G.passo === 0'), 'al primo avvio parte il giro guidato');
// l'apertura: i pulsanti valgono dal primo istante; poi l'anello torna vuoto e restano titolo e testo
deve(await p.js(`!document.querySelector('#giro-si').disabled && document.activeElement === document.querySelector('#giro-si')`), 'durante l\'apertura il pulsante è già pronto');
await p.aspetta('!G.apre', 6000, 'fine dell\'apertura');
deve(await p.js(`!document.querySelector('#giro').classList.contains('si-accende') && document.querySelector('#centro').innerText.trim() === '' && ['#giro-titolo', '#giro-sotto'].every((x) => getComputedStyle(document.querySelector(x)).opacity === '1')`), 'l\'apertura finisce da sola e lascia titolo e testo');
const quante = await p.js('G.tappe.length'), visti = [];
for (let i = 0; i < quante; i++) {
  if (i) await p.js(`document.querySelector('#giro-si').click()`);
  await new Promise((r) => setTimeout(r, 900)); await foto('0-giro-' + i);
  const g = JSON.parse(await p.js(`JSON.stringify((() => { const q = (s) => document.querySelector(s).getBoundingClientRect(), luce = q('#giro-luce'), testo = q('#giro-testo'), anello = q('#impronta'), tocca = (a, b) => a.left < b.right - 1 && b.left < a.right - 1 && a.top < b.bottom - 1 && b.top < a.bottom - 1;
    return { passo: G.passo, titolo: document.querySelector('#giro-titolo').textContent, dentro: testo.top >= 0 && testo.left >= 0 && testo.right <= innerWidth && testo.bottom <= innerHeight, acceso: luce.width > 20 && luce.height > 20 && Math.abs(G.tappe[G.passo].dove().getBoundingClientRect().top - luce.top) < 10 && luce.bottom <= innerHeight + 1, copre: tocca(luce, testo) || tocca(anello, testo), fermo: [...document.querySelectorAll('#pannello > header, #testa, #pannello > main, #pannello > nav')].every((x) => x.inert), fuoco: document.querySelector('#giro').contains(document.activeElement) }; })())`));
  if (g.passo !== i || !g.dentro || !g.acceso || g.copre || !g.fermo || !g.fuoco || visti.includes(g.titolo)) throw new Error('Non va: giro guidato, passo ' + i + ' ' + JSON.stringify(g));
  visti.push(g.titolo);
}
ok('giro guidato: ' + quante + ' passi, testo dentro la finestra e mai sopra al pezzo acceso');
await p.premi('#giro-si');
await p.aspetta(`!inGiro() && scheda === 'modelli' && !document.querySelector('#pannello > main').inert && !!document.querySelector('#hf-consigli .scelto, #elenco-locale [data-az="aggiungi"]')`, 10000, 'fine del giro'); ok('l\'ultimo pulsante porta ai modelli');
await p.js('location.reload()'); await new Promise((r) => setTimeout(r, 1500)); await p.aspetta('typeof S !== "undefined" && !!S && !!S.ram', 30000, 'pagina riaperta'); await new Promise((r) => setTimeout(r, 700));
deve(await p.js('!inGiro() && S.giro === "visto"'), 'riaperta la pagina, il giro non torna');
await p.vai('opzioni'); await p.premi('[data-az="giro"]'); deve(await p.js('inGiro() && G.passo === 0'), 'da Opzioni il giro si rifà');
await p.js(`document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }))`); deve(await p.js('G.passo === 1'), 'la freccia va avanti');
await p.premi('#giro-basta'); deve(await p.js(`!inGiro() && scheda === 'opzioni' && S.stato === 'spento'`), 'Salta torna dov\'ero');
await p.vai('riassunto'); await foto('1-primo-avvio');
await p.vai('tweak');
deve(await p.js("document.querySelector('#t-esito').hidden && !!document.querySelector('#t-valori [data-az=comincia]')"), 'senza modelli Tweak invita alla scelta');
// il primo passo deve mostrare subito un modello consigliato, non una pagina vuota da capire
await p.premi('#t-valori [data-az="comincia"]');
await p.aspetta(`(() => { const c = document.querySelector('#hf-consigli .scelto'); if (!c || document.querySelector('#hf').hidden) return false; const r = c.getBoundingClientRect(); return r.height > 0 && r.top >= document.querySelector('#hf-viste').getBoundingClientRect().bottom && r.bottom <= document.querySelector('nav').getBoundingClientRect().top; })()`, 10000, 'il modello consigliato in vista'); ok('«Comincia» mostra subito il modello consigliato');

await p.vai('modelli'); await p.aspetta('!S.aggiungi.cerca', 30000, 'ricerca dei modelli'); await p.premi('#hf-apri'); await foto('2-modelli');
deve(await p.js("document.querySelector('#hf-home').hidden && !document.querySelector('#hf').hidden && !S.aggiungi.hub.giro"), 'il catalogo è separato e si apre senza mandare ricerche');
const id = await p.js('S.aggiungi.catalogo[0].id');
await p.premi(`[data-az="prendi"][data-id="${id}"]`);
await p.aspetta('S.aggiungi.scarico.fase !== ""', 10000, 'inizio dello scaricamento');
await p.premi('[data-az="ferma"]'); await p.aspetta('S.aggiungi.scarico.fase === ""', 20000, 'scaricamento fermato'); ok('lo scaricamento si ferma');
await p.js('gestisce = true'); await p.premi(`[data-az="prendi"][data-id="${id}"]`);
await p.aspetta('S.modelli.length > 0 && S.aggiungi.scarico.fase === ""', 900000, 'modello scaricato e aggiunto');
deve(await p.js('S.modelli[0].vista && S.modelli[0].avvio && S.modelli[0].contesto >= 2048'), 'il modello riprende, arriva, si controlla e si aggiunge con la vista');

await p.vai('riassunto'); await p.premi('#interruttore');
await p.aspetta('S.modello && S.modello.stato === "pronto"', 300000, 'modello pronto'); await foto('3-acceso'); ok('ON: il modello è pronto');
await p.aspetta('inGiro() && G.tappe === PRIMO', 20000, 'messaggio del primo modello'); await new Promise((r) => setTimeout(r, 700)); await foto('3-primo-modello'); await p.premi('#giro-basta');
deve(await p.js('!inGiro() && ricordato() === "fatto"'), 'il primo modello pronto propone la chat, una volta sola');
const porta = await p.js('JSON.stringify(S.porta)').then(JSON.parse), m = await p.js('S.modello.id');

async function chiedi(parti, max = 120) {
  const r = await fetch(`http://127.0.0.1:${porta}/v1/chat/completions`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ model: m, max_tokens: max, temperature: 0, messages: [{ role: 'user', content: parti }] }), signal: AbortSignal.timeout(600000) });
  const j = await r.json(); if (!j.choices) throw new Error(JSON.stringify(j)); return j.choices[0].message.content;
}
deve(/parigi|paris/i.test(await chiedi([{ type: 'text', text: 'What is the capital of France? One word.' }])), 'testo: risponde giusto');

const tmp = fs.mkdtempSync(path.join(dove, 'clip-'));
const ff = process.env.ZANMATO_FFMPEG;
if (ff) {
  const fai = (a) => { const r = spawnSync(ff, ['-v', 'error', '-y', ...a]); if (r.status) throw new Error(String(r.stderr)); };
  fai(['-f', 'lavfi', '-i', 'color=red:s=320x240', '-frames:v', '1', path.join(tmp, 'rosso.png')]);
  const a = (await chiedi([{ type: 'text', text: 'Which color fills this image? One word.' }, { type: 'image_url', image_url: { url: 'data:image/png;base64,' + fs.readFileSync(path.join(tmp, 'rosso.png')).toString('base64') } }])).trim();
  console.log('       «' + a + '»'); deve(/red/i.test(a), 'foto: vede il rosso');
  fai(['-f', 'lavfi', '-i', 'color=blue:s=320x240:d=3:r=10', '-c:v', 'mpeg4', path.join(tmp, 'blu.mp4')]);
  const b = (await chiedi([{ type: 'text', text: 'Which color fills this video? One word.' }, { type: 'input_video', input_video: { data: fs.readFileSync(path.join(tmp, 'blu.mp4')).toString('base64') } }])).trim();
  console.log('       «' + b + '»'); deve(/blue/i.test(b), 'video: ffmpeg lo apre e il modello vede il blu');
}

// finché Zanmato vede ancora la risposta di prima, «Misura» chiede conferma invece di partire
await p.vai('tweak'); await p.aspetta('S.attivita === "ferma"', 15000, 'fine della risposta'); await p.premi('#t-prova'); deve(await p.js("document.querySelector('#domanda').hidden"), 'Misura parte senza domande'); await p.aspetta('S.prova.fase === "" && [...voci.values()].some((v) => /: scrive /.test(v.testo))', 600000, 'misura della velocità');
console.log('       ' + await p.js('[...voci.values()].filter((v) => /: scrive /.test(v.testo)).pop().testo')); await foto('4-tweak'); ok('Tweak: misura la velocità');
await p.vai('opzioni'); await foto('5-opzioni'); await p.vai('registro'); await foto('6-registro');

await p.premi('#interruttore'); await p.aspetta('S.stato === "spento"', 60000, 'spegnimento'); ok('OFF: spento');
deve(!(await fetch(`http://127.0.0.1:${porta}/health`).then(() => true, () => false)), 'la porta è libera');
const guai = await p.js('JSON.stringify([...voci.values()].filter((v) => v.liv === "errore").map((v) => v.testo + " | " + v.dettaglio))'); deve(guai === '[]', 'nessun errore nel registro ' + (guai === '[]' ? '' : guai));
const senza = JSON.parse(await p.js('JSON.stringify([...SENZA])')).filter((t) => !/^(Zanmato|OFF|ON|RAM|Italiano|English|Monday|Tuesday|Wednesday|Thursday|Friday|Saturday|Sunday)|[\\/]|\.gguf$|llama\.cpp$|Qwen|Gemma|Smol|GeForce|RTX|Microsoft|Adapter/.test(t));
console.log('  frasi rimaste in italiano:', senza.length ? senza : 'nessuna');
p.chiudi(); console.log('Collaudo riuscito.');
