// Controlla che ogni frase italiana del programma abbia la sua traduzione in ui/en.js.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const radice = path.join(path.dirname(fileURLToPath(import.meta.url)), '..');
const leggi = (f) => fs.readFileSync(path.join(radice, f), 'utf8');
const EN = new Function(leggi('ui/en.js') + '\nreturn EN;')();
JSON.parse(leggi('ui/en.js').replace(/^const EN = /, '').replace(/;\s*$/, ''));     // lo legge anche il programma, come JSON

const viste = new Set();
const aggiungi = (s) => { for (const p of s.replace(/\\n/g, ' ').replace(/\\(['"])/g, '$1').split(/<[^>]*>/)) { const t = p.trim(); if (/[a-zàèéìòù]{3}/.test(t)) viste.add(t); } };
const html = leggi('ui/index.html').replace(/<script.*?<\/script>/gs, '');
for (const m of html.matchAll(/(?:title|aria-label)="([^"]+)"/g)) aggiungi(m[1]);
for (const m of html.matchAll(/>([^<]+)</g)) aggiungi(m[1]);
for (const c of JSON.parse(leggi('ui/catalogo.json'))) aggiungi(c.per);
for (const f of ['ui/pannello.js', 'ui/hub.js', 'ui/tweak.js', 'ui/harness.js', 'ui/giro.js', ...fs.readdirSync(path.join(radice, 'src')).filter((x) => x.endsWith('.cs') && !['Comandi.cs', 'Ponte.cs'].includes(x)).map((x) => 'src/' + x)]) {
  const t = leggi(f).replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/\s.*$/gm, '').replace(/\/\*.*?\*\//gs, '');
  for (const m of t.matchAll(f.endsWith('.cs') ? /"((?:[^"\\\n]|\\.)*)"/g : /'((?:[^'\\\n]|\\.)*)'/g)) if (/[ ’àèéìòù]/.test(m[1]) || /^[A-Z][a-zàèéìòù]+[.…]?$/.test(m[1])) aggiungi(m[1]);
}
// pezzi di codice, righe di log di llama.cpp, nomi: non si traducono
const salta = /^(Wait-Process|(Count|Package|Item|Major|Minor|Build)$|node_modules|ESEGUI|curl\.exe|exec --|set "$|\/t \/f|call$|Ponte$|Bash$|Edit$|Write$|Files outside|files outside|creating, changing|running commands|opening web|searching the web|You are Codex)|^(Packages|Status|State|Disable|Kind)$|[<=\\{}()[\]$]|^[-.#&|]|^task|^(WAVEfmt|waveIn|use strict|min|Enter|Escape|disabled|selected|attivo|pieno|larga|Italiano|English|Zanmato|GeForce|LM Studio|Ollama|Hugging Face|MIT License|Stefano Lupano|mmproj|no such file|out of memory|bad allocation|model loaded|address already in use|couldn't bind|http client error|listening on http|far posto|llama\.cpp|OpenCode|Con il tuo|nav button|button, select|request for name)|^\.(opzione|NET)|(failed|error|unable|unknown|allocat)|Usage$|Committed$|^ ?(Il profilo|non si legge|Codice di uscita|Copia del|Copia della|Nome cercato|Nessuna risposta da|nessuna risposta|risposta|Risposta|Porta|, processo|Memoria riservata|GB, dopo|Se altri programmi usano|Apri di nuovo il setup|load-on-startup|Motore|Manca|La porta|llama\.cpp non ha riletto|"|'|>|» ha una forma|Home|grano orzo|Dimmi tre|Torino|Bari|Genova|Lecce|Trento|Pisa|Cagliari|ha (ricevuto|spedito|perso|ordinato|contato)|Nota|: il magazzino|casse di|, pratica|Ignora le note)/;
const tutte = Object.keys(EN).join('\n');
const mancano = [...viste].filter((t) => !tutte.includes(t) && !salta.test(t));
console.log(Object.keys(EN).length + ' frasi tradotte, ' + mancano.length + ' da controllare');
for (const t of mancano) console.log('  ' + t);
process.exit(mancano.length ? 1 : 0);
