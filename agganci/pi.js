// Messo qui da Zanmato. Collega Pi ai modelli locali e fa rispettare i permessi scelti nella scheda Harness.
// Le scelte sono in pi.json, qui accanto. Vale solo quando Pi si apre da Zanmato.
import fs from 'node:fs';
import path from 'node:path';
import { spawn } from 'node:child_process';

const leggi = () => JSON.parse(fs.readFileSync(process.env.ZANMATO_PI, 'utf8'));
const SCRIVE = ['edit', 'write'], LEGGE = ['read', 'grep', 'find', 'ls'], COMANDI = ['bash', 'powershell'];

/* Quale permesso serve per usare uno strumento. Vince il più severo. */
function permesso(p, nome, input, cwd) {
  if (nome === 'mcp__cerca__web_search') return p.websearch;
  if (nome === 'mcp__cerca__web_fetch') return p.webfetch;
  if (COMANDI.includes(nome)) return p.shell;
  if (!SCRIVE.includes(nome) && !LEGGE.includes(nome)) return 'allow';
  const r = path.relative(cwd, path.resolve(cwd, String(input.path || '.').replace(/^@/, ''))), fuori = r === '..' || r.startsWith('..' + path.sep) || path.isAbsolute(r);
  const tutti = [SCRIVE.includes(nome) ? p.edit : 'allow', fuori ? p.external_directory : 'allow'];
  return tutti.includes('deny') ? 'deny' : tutti.includes('ask') ? 'ask' : 'allow';
}

export default function (pi) {
  const c = leggi(), sempre = new Set(JSON.parse(process.env.ZANMATO_SEMPRE || '[]'));   // un aiutante eredita i sì dati per questa sessione
  pi.registerProvider('zanmato', { name: 'Zanmato', baseUrl: c.indirizzo, apiKey: 'zanmato', api: 'openai-completions', models: c.modelli });
  for (const [nome, s] of Object.entries(c.server)) pi.registerMcpServer(nome, { ...s, exposure: 'direct', timeout: 600 });

  pi.on('tool_call', async (e, ctx) => {
    const si = permesso(leggi().permessi, e.toolName, e.input, ctx.cwd);
    if (si === 'allow' || sempre.has(e.toolName)) return;
    if (si === 'deny') return { block: true, reason: 'This is turned off in Zanmato. Do not try another way: tell the user.' };
    if (!ctx.hasUI) return { block: true, reason: 'This needs the approval of the user, who is not here. If you are a helper, say so in your answer: the main chat can do it.' };
    const cosa = e.input.command || e.input.path || e.input.url || e.input.query || JSON.stringify(e.input);
    const r = await ctx.ui.select(e.toolName + '\n\n  ' + String(cosa).slice(0, 2000), ['Yes', 'Yes, for this session', 'No']);
    if (r === 'Yes, for this session') sempre.add(e.toolName);
    if (!r || r === 'No') return { block: true, reason: 'The user said no.' };
  });
  pi.on('session_before_compact', (e) => (e.reason === 'threshold' && !leggi().riassunto ? { cancel: true } : undefined));

  /* Pi non ha aiutanti suoi: questo apre una seconda chat per un compito e ne riporta solo la risposta. */
  if (c.aiutanti && !process.env.ZANMATO_AIUTANTE) pi.registerTool({
    name: 'helper', label: 'Helper', description: 'Give a self-contained task to a helper that works in its own chat, in this folder, and returns only its final answer. Good for long searches. It does not see this conversation: write everything it needs.',
    parameters: { type: 'object', properties: { task: { type: 'string', description: 'The whole task, with file names and what to report' } }, required: ['task'] },
    async execute(id, { task }, signal, aggiorna, ctx) {
      const m = ctx.model, via = [process.argv[1], '--extension', new URL(import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1').split('/').map(decodeURIComponent).join('/'), '--model', m.provider + '/' + m.id, '--no-session', '--print', '--', task];
      return await new Promise((fatto, no) => {
        const x = spawn(process.execPath, via, { cwd: ctx.cwd, env: { ...process.env, ZANMATO_AIUTANTE: '1', ZANMATO_SEMPRE: JSON.stringify([...sempre]) }, stdio: ['ignore', 'pipe', 'pipe'], windowsHide: true });
        let t = '', e = ''; x.stdout.on('data', (d) => { t += d; }); x.stderr.on('data', (d) => { e += d; });
        const ferma = () => x.kill(); signal?.addEventListener('abort', ferma);
        x.on('error', no); x.on('close', (n) => { signal?.removeEventListener('abort', ferma); if (n && !t.trim()) no(new Error('The helper failed: ' + e.trim().slice(-600))); else fatto({ content: [{ type: 'text', text: t.trim() || 'The helper gave no answer.' }], details: {} }); });
      });
    },
  });
}
