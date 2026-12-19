// Guida Zanmato aperto dal pacchetto dello Store e controlla da fuori che i file arrivino davvero dove servono. Lo avvia negozio\prova.ps1
import fs from 'node:fs';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { apri } from './pagina.mjs';

const [oc, dati, modelli, programma, accendi] = process.argv.slice(2);
let no = 0; const vero = (v, t) => { console.log((v ? '  ok   ' : '  NO   ') + t); if (!v) no++; };
const p = await apri();
try {
  vero(fs.existsSync(path.join(dati, 'impostazioni.json')), 'le impostazioni si vedono anche da fuori');
  vero(await p.js('S.novita.negozio === true'), 'sa di venire dallo Store');
  vero(await p.js('S.motore.cuda && S.motore.vulkan'), 'porta con sé tutti e due i motori; qui sceglie ' + await p.js('S.motore.ora'));
  for (const v of [true, false]) { await p.js(`manda('autostart', { v: ${v} })`); await p.aspetta('S.autostart === ' + v, 10000, 'avvio con Windows'); }
  vero(true, 'apertura con Windows accesa e spenta');
  await p.js("manda('cercaNovita')"); await new Promise((r) => setTimeout(r, 1500)); await p.aspetta("S.novita.fase === ''", 130000, 'risposta dello Store');
  vero(await p.js('S.novita.controllata === true'), 'chiede allo Store le versioni nuove' + await p.js("S.novita.errore ? ': ' + S.novita.errore : ''"));

  await p.js(`manda('aggiungiModelli', { cartella: ${JSON.stringify(modelli)} })`); await p.aspetta('S.modelli.length > 0', 20000, 'modello in elenco');
  vero(fs.existsSync(path.join(dati, 'models.ini')), 'l\'elenco dei modelli si vede da fuori');
  if (accendi) for (const motore of ['', 'vulkan', 'cuda']) {      // con un modello vero: ogni motore parte e risponde
    if (motore) { await p.js(`manda('motore', { v: '${motore}' })`); await p.aspetta(`S.motore.ora === '${motore}'`, 10000, 'cambio del motore'); }
    await p.js("manda('accendi', { id: S.modelli[0].id })"); await p.aspetta("S.stato === 'acceso' && S.modello?.stato === 'pronto'", 120000, 'modello pronto');
    const r = await fetch('http://127.0.0.1:' + await p.js('S.porta') + '/v1/chat/completions', { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ model: await p.js('S.modello.id'), max_tokens: 60, messages: [{ role: 'user', content: 'Count to thirty.' }] }) }).then((x) => x.json());
    vero(r.usage?.completion_tokens > 5, (motore ? 'motore ' + motore : 'appena installato, senza scegliere niente') + ': risponde, ' + Math.round(r.timings?.predicted_per_second) + ' token al secondo, su ' + await p.js("S.modello.schede.map((x) => x.nome).join(' e ')"));
    await p.js("manda('spegni')"); await p.aspetta("S.stato === 'spento'", 30000, 'spegnimento');
  }
  await p.js(`manda('harness', { k: 'tutto', v: true })`);
  const voce = `(() => { for (const m of S.harness?.modelli || []) for (const v of m.voci || []) if (v.k.startsWith('browser:')) return v; return null; })()`;
  await p.aspetta(voce + ' !== null', 15000, 'modello collegato a OpenCode');
  const conf = fs.readdirSync(oc).filter((f) => /^opencode\.jsonc?$/.test(f)).map((f) => fs.readFileSync(path.join(oc, f), 'utf8')).join('');
  vero(conf.includes('127.0.0.1:' + await p.js('S.porta')), 'OpenCode: la configurazione arriva nella cartella vera');

  await p.js(`(() => { const v = ${voce}; manda('harness', { k: v.k, v: true }); })()`);
  const esito = await p.aspetta(`[...voci.values()].map((v) => v.testo).find((t) => /^(Il browser per i modelli|Non sono riuscito a scaricare il comp|Il componente del browser non)/.test(t)) || ''`, 240000, 'componente del browser');
  vero(/pronto/.test(esito), 'componente del browser scaricato');
  vero(fs.existsSync(path.join(oc, 'plugins', 'zanmato', 'index.js')), 'OpenCode: l\'aggancio arriva nella cartella vera');
  const c = JSON.parse(fs.readFileSync(path.join(oc, 'plugins', 'zanmato', 'funzioni.json'), 'utf8')).server.browser.mio.command; console.log('       ' + c.join(' '));
  vero(!c.some((x) => x.toLowerCase().startsWith(programma.toLowerCase())), 'il comando del browser non dipende dalla cartella del programma, che cambia a ogni versione');
  vero(c.slice(0, 2).every((f) => fs.existsSync(f)), 'i suoi file si vedono da fuori');

  // come lo avvierebbe OpenCode, che sta fuori dal pacchetto
  const q = spawn(c[0], [...c.slice(1), '--headless'], { stdio: ['pipe', 'pipe', 'inherit'] }); let b = '', n = 0; const attese = new Map();
  q.on('error', (e) => { for (const f of attese.values()) f({ error: e.message }); });
  q.stdout.on('data', (d) => { b += d; let i; while ((i = b.indexOf('\n')) >= 0) { const r = b.slice(0, i).trim(); b = b.slice(i + 1); if (r) { const m = JSON.parse(r); attese.get(m.id)?.(m); } } });
  const chiama = (method, params) => Promise.race([new Promise((r) => { const id = ++n; attese.set(id, r); q.stdin.write(JSON.stringify({ jsonrpc: '2.0', id, method, params }) + '\n'); }), new Promise((r) => setTimeout(r, 60000, { error: 'tempo scaduto' }).unref())]);
  await chiama('initialize', { protocolVersion: '2025-03-26', capabilities: {}, clientInfo: { name: 'prova', version: '1' } }); q.stdin.write('{"jsonrpc":"2.0","method":"notifications/initialized"}\n');
  await chiama('tools/call', { name: 'browser_navigate', arguments: { url: 'http://127.0.0.1:' + await p.js('S.porta') + '/' } });
  const foto = JSON.stringify(await chiama('tools/call', { name: 'browser_tabs', arguments: { action: 'list' } }));
  vero(!/"error"/.test(foto) && /127\.0\.0\.1|chrome-error/.test(foto), 'il browser si apre e va alla pagina'); if (no) console.log('       ' + foto.slice(0, 400));
  await chiama('tools/call', { name: 'browser_close', arguments: {} }); q.kill();
} finally { p.chiudi(); }
console.log(no ? no + ' prove non passate.' : 'Tutto bene.'); process.exit(no ? 1 : 0);
