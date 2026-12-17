// I modelli scaricati con Ollama si usano senza copiarli. Prima: ollama pull <modello>, Zanmato aperto con la porta di collaudo.
import { apri } from './pagina.mjs';
const p = await apri(); await p.vai('modelli'); await p.aspetta('!S.aggiungi.cerca && S.aggiungi.posti.some((x) => x.nome === "Ollama")', 30000, 'modelli di Ollama trovati');
await p.foto((process.argv[2] || '.') + '/ollama.png');
await p.js(`document.querySelector('[data-az="aggiungi"][data-cartella="' + CSS.escape(S.aggiungi.posti.find((x) => x.nome === 'Ollama').cartella) + '"]').click()`);
await p.aspetta('S.modelli.length > 0', 60000, 'modelli aggiunti'); console.log(await p.js('JSON.stringify(S.modelli.map((m) => [m.id, m.file, m.contesto]))'));
const modelli = await p.js('S.modelli.map(({ id, file }) => ({ id, file }))');
for (const id of ['qwen3-0.6b', 'smollm2-135m']) {
  if (!modelli.some(m => m.id === id && /[\\/]\.ollama[\\/]models[\\/]blobs[\\/]sha256-[a-f0-9]{64}$/i.test(m.file))) throw new Error('File originale Ollama mancante per ' + id);
  await p.js(S_avvia(id)); await p.aspetta(`S.modello && S.modello.id === ${JSON.stringify(id)} && S.modello.stato === 'pronto'`, 240000, 'caricato ' + id);
  const r = await fetch(`http://127.0.0.1:${await p.js('S.porta')}/v1/chat/completions`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ model: id, max_tokens: 60, temperature: 0, messages: [{ role: 'user', content: 'What is the capital of France? /no_think' }] }) }).then((x) => x.json());
  const t = r.choices?.[0]?.message; console.log('  ' + id + ': ' + (t ? (t.content || t.reasoning_content).trim().replace(/\s+/g, ' ') : JSON.stringify(r))); if (!t) process.exit(1);
}
function S_avvia(id) { return `manda(S.stato === 'acceso' ? 'carica' : 'accendi', { id: ${JSON.stringify(id)} })`; }
p.chiudi(); console.log('Ollama: riuscito.');
