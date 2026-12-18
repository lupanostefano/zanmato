'use strict';
/* Scheda Harness: i programmi che usano i modelli (OpenCode, Claude Code, Codex, Copilot CLI, Pi), cosa sa fare ogni
   modello e le scelte di ognuno. Arriva tutto pronto dall'app: qui si disegna e basta. */

const H = { aperta: null, modello: null, altre: false };

// prima di dare questi permessi, una domanda chiara
const CONFERME = {
  'permesso:shell=allow': ['Può lanciare qualsiasi comando', 'Da adesso non ti chiede più nulla prima di lanciare un comando. Se nel file ci sono eccezioni, restano valide.', 'Consenti tutto'],
  'permesso:external_directory=allow': ['Può uscire dal progetto', 'Da adesso può leggere e modificare file in tutto il PC senza chiedere.', 'Consenti'],
  'condivide=auto': ['Ogni chat finisce su internet', 'Da adesso ogni chat nuova viene pubblicata su una pagina web, con dentro anche il codice mostrato.', 'Pubblica sempre'],
};

const percheH = (k, nome) => '<button class="perche" data-spiega-h="' + esc(k) + '" aria-expanded="' + (H.aperta === k) + '" aria-label="Cosa significa: ' + esc(nome) + '">?</button>';
const spiegaH = (k, testo) => (H.aperta === k ? '<p class="spiega">' + testo + '</p>' : '');   // testo scritto dall'app, già innocuo

function voceH(v) {
  const k = ' data-h="' + esc(v.k) + '"', nome = esc(tr(v.nome));
  const fermo = v.ferma ? ' disabled' : '';
  const largo = v.tipo === 'elenco' && v.scelte.some((x) => x[1].length > 18);
  const comando = v.tipo === 'leva' ? (v.tasto ? '<button class="tasto" data-vai="' + esc(v.azione) + '">' + esc(v.tasto) + '</button>' : '<button class="leva" role="switch"' + fermo + k + ' aria-checked="' + !!v.valore + '" aria-label="' + nome + '"></button>')
    : v.tipo === 'tre' ? '<div class="tre" role="radiogroup" aria-label="' + nome + '">' + v.scelte.map((x) => '<button role="radio"' + k + ' data-v="' + esc(x[0]) + '" aria-checked="' + (x[0] === v.valore) + '">' + esc(x[1]) + '</button>').join('') + '</div>'
    : '<select' + k + ' aria-label="' + nome + '">' + v.scelte.map((x) => '<option value="' + esc(x[0]) + '"' + (x[0] === v.valore ? ' selected' : '') + '>' + esc(x[1]) + '</option>').join('') + '</select>';
  const u = nome.lastIndexOf(' ') + 1;                          // il punto interrogativo non va a capo da solo
  return '<div class="opzione' + (largo ? ' larga' : '') + '"><span>' + (v.spiega ? nome.slice(0, u) + '<span class="unito">' + nome.slice(u) + ' ' + percheH(v.k, v.nome) + '</span>' : nome) + (v.sotto ? '<small>' + esc(v.sotto) + '</small>' : '') + '</span>' + comando + spiegaH(v.k, v.spiega) + '</div>';
}

/* Il modello da mostrare: quello scelto, altrimenti quello caricato, altrimenti il primo. */
function modelloH(h) {
  const l = h.modelli || [], ora = S.modello && S.modello.id;
  return l.find((m) => m.k === H.modello) || l.find((m) => m.id === ora) || l[0];
}
function funzioniH(h) {
  const m = modelloH(h); if (!m) return '';
  return '<section class="funzioni"><div class="titolo"><h2>Cosa sa fare</h2>' + percheH('#funzioni', 'Cosa sa fare') + '</div>' +
    spiegaH('#funzioni', '<b>Ogni modello ha le sue funzioni.</b> Accendi solo quelle che servono: ognuna occupa un po’ della memoria della chat, e un modello piccolo con troppi strumenti si confonde.<br>Valgono dal messaggio successivo.') +
    '<select id="h-modello" aria-label="Modello da regolare">' + h.modelli.map((x) => '<option value="' + esc(x.k) + '"' + (x === m ? ' selected' : '') + '>' + esc(x.nome) + '</option>').join('') + '</select>' +
    m.voci.map(voceH).join('') + (h.modelli.length > 1 ? '<button class="tasto tutti" data-copia="' + esc(m.k) + '">Usa queste scelte per tutti i modelli</button>' : '') + '</section>';
}
const gruppoH = (g) => '<section>' + (g.titolo ? '<div class="titolo"><h2>' + esc(g.titolo) + '</h2>' + (g.spiega ? percheH('#' + g.titolo, g.titolo) : '') + '</div>' : '') + spiegaH('#' + g.titolo, g.spiega) + g.voci.map(voceH).join('') + '</section>';

/* Gli altri harness si aprono da qui: così usano i modelli locali, e aperti nel modo solito restano come sono. */
function apriH(h) {
  if (!h.ponte || !h.collegato || h.illeggibile) return '';
  return '<section class="apri-h"><p>' + (h.provato ? 'Provato con questa versione: funziona.' : 'Aprilo da qui per usare i modelli locali. Zanmato deve restare acceso.') + '</p>' +
    '<button class="tasto pieno" data-azh="apri">Apri in una cartella</button><button class="tasto" data-azh="prova"' + (h.inProva ? ' disabled' : '') + '>' + (h.inProva ? 'Provo…' : 'Prova') + '</button><button class="tasto" data-azh="comando">Copia il comando</button></section>';
}

function disegnaHarness() {
  const h = S.harness;
  $('nav [data-scheda="harness"]').hidden = !h;
  if (scheda !== 'harness') return;
  if (!h) return vai('riassunto');

  let t = (h.programmi || []).length > 1 ? '<select id="h-programma" aria-label="Programma">' + h.programmi.map((x) => '<option translate="no" value="' + esc(x[0]) + '"' + (x[0] === h.k ? ' selected' : '') + '>' + esc(x[1]) + '</option>').join('') + '</select>' : '';
  t += '<div class="testata"><strong>' + esc(h.nome) + (h.versione ? ' ' + esc(h.versione) : '') + '</strong>' + (h.ponte && !h.collegato ? '' : '<button class="tasto" data-azh="file">Mostra il file</button>') + '<p>Trovato su questo PC. ' +
    (h.illeggibile || h.ponte && !h.collegato ? '' : h.ponte ? 'Quello che spegni vale subito, quello che accendi dalla prossima apertura.' : h.subito ? 'Quello che tocchi vale subito.' : 'Quello che tocchi vale dal prossimo avvio.') + '</p></div>';
  if (h.illeggibile) t += '<p class="nota-h rosso">' + esc(h.illeggibile) + '</p>';
  else {
    t += apriH(h);
    const c = h.controlli, rimedi = c.filter((x) => x.tasto).length;
    if (c.length) {
      t += '<section class="controlli"><div class="titolo"><h2>Da sistemare</h2>' + (rimedi > 1 ? '<button class="tasto pieno" data-azh="tutto">Sistema tutto</button>' : '') + '</div>' +
        c.map((x) => '<div class="controllo"><p>' + esc(x.testo) + '</p>' + (x.tasto ? '<button class="tasto' + (rimedi === 1 ? ' pieno' : '') + '" data-rimedio="' + esc(x.k) + '">' + esc(x.tasto) + '</button>' : '') + '</div>').join('') + '</section>';
    } else if (!h.ponte) t += '<p class="nota-h">Tutto a posto: ' + esc(h.nome) + ' vede ' + (h.visti === 1 ? 'un modello' : num(h.visti) + ' modelli') + ' di questo llama.cpp, con il contesto giusto.</p>';
    t += funzioniH(h) || (h.subito ? '' : '<p class="nota-h">Per dare funzioni diverse a ogni modello serve OpenCode 2.</p>');
    t += h.gruppi.filter((g) => !g.extra).map(gruppoH).join('');
    if (h.gruppi.length) t += '<button class="altre" data-altre aria-expanded="' + H.altre + '">Altre impostazioni</button>';
    if (H.altre && h.gruppi.length) t += h.gruppi.filter((g) => g.extra).map(gruppoH).join('');
    if (!h.ponte) t += '<p class="nota-h">Sono le impostazioni generali. Un progetto con un suo file opencode.json può averne di diverse.</p>';
    else t += '<p class="nota-h">Vale per il programma da terminale aperto da Zanmato. Le app e le estensioni di VS Code, e il programma aperto nel modo solito, restano come sono.</p>' + (h.collegato ? '<button class="tasto tutti" data-azh="scollega">Scollega</button>' : '');
  }

  const corpo = $('#h-corpo'), f = document.activeElement, chi = f && corpo.contains(f) ? [f.dataset.h, f.dataset.v, f.dataset.spiegaH] : null;
  if (f && f.tagName === 'SELECT' && corpo.contains(f)) return;   // ha la tendina aperta: ridisegnarla la chiuderebbe
  if (corpo._h !== t) {
    html(corpo, t);
    if (chi) for (const x of corpo.querySelectorAll('button, select')) if (x.dataset.h === chi[0] && x.dataset.v === chi[1] && x.dataset.spiegaH === chi[2]) { x.focus({ preventScroll: true }); break; }
  }
  html($('#h-piede'), (h.guasto ? '<p class="rosso">' + esc(h.guasto) + '</p>' : h.annulla ? '<p>Fatto: ' + esc(h.annulla) + '.</p>' : '') + (h.annulla ? '<button class="tasto" data-azh="annulla">Torna indietro</button>' : ''));
  $('#h-piede').hidden = !h.guasto && !h.annulla;
}

/* porta in vista la spiegazione aperta, senza mai nascondere la voce a cui si riferisce */
function mostraSpiega() {
  const p = $('#h-corpo .spiega'); if (!p) return;
  const c = $('#h-corpo'), area = c.getBoundingClientRect(), sopra = p.closest('.opzione, section').getBoundingClientRect().top - area.top, sotto = p.getBoundingClientRect().bottom - area.bottom;
  if (sotto > 0) c.scrollTop += Math.min(sotto + 8, sopra);
}

function cambiaH(k, v) {
  const fai = () => manda('harness', { k, v }), voce = modelloH(S.harness) && modelloH(S.harness).voci.find((x) => x.k === k);
  const c = CONFERME[k + '=' + v];
  if (voce && voce.adattatore) return chiedi('Accendo l’adattatore per le immagini', 'Uso ' + voce.adattatore + ', che è già sul tuo disco. Carico il modello per controllare che parta: se non va, rimetto tutto com’era.', 'Accendi', () => manda('harness', { k: 'adattatore:' + modelloH(S.harness).id, v: true }));
  if (k.startsWith('browser:') && v && !S.harness.browserPronto && !voce.sotto.startsWith('Con il tuo')) return chiedi('Serve un componente', 'Per usare il browser scarico Playwright MCP di Microsoft, gratuito, circa 20 MB. Succede una volta sola.', 'Scarica e accendi', fai);
  if (c) chiedi(c[0], c[1], c[2], fai, true); else fai();
}

document.addEventListener('click', (e) => {
  const b = e.target.closest('#scheda-harness button'); if (!b) return;
  if (b.dataset.spiegaH) { H.aperta = H.aperta === b.dataset.spiegaH ? null : b.dataset.spiegaH; disegnaHarness(); return mostraSpiega(); }
  if ('altre' in b.dataset) { H.altre = !H.altre; return disegnaHarness(); }
  if (b.dataset.vai) return manda('harnessLink', { k: b.dataset.vai });
  if (b.dataset.copia) return chiedi('Stesse funzioni per tutti', 'Tutti i modelli avranno le funzioni accese e spente come qui.' + (S.harness.modelli.some((m) => m.k !== b.dataset.copia && m.voci.some((v) => v.adattatore)) ? ' L’adattatore per le immagini va acceso su ogni modello: serve una prova di caricamento.' : ''), 'Usa per tutti', () => cambiaH('copia:' + b.dataset.copia, true));
  if (b.dataset.rimedio) return cambiaH('rimedio:' + b.dataset.rimedio, true);
  if (b.dataset.azh === 'file') return manda('harnessFile');
  if (b.dataset.azh === 'apri') return manda('harnessApri');
  if (b.dataset.azh === 'prova') return chiedi('Provo davvero', 'Apro il programma senza finestra e gli faccio leggere una parola da un file di prova, con il modello iniziale. La prima volta può servire qualche minuto.', 'Prova', () => manda('harnessProva'));
  if (b.dataset.azh === 'comando') { manda('copia', { testo: '& "' + S.harness.comando + '"' }); b.textContent = 'Copiato'; return setTimeout(() => { b.textContent = 'Copia il comando'; }, 1500); }
  if (b.dataset.azh === 'scollega') return chiedi('Scollego il programma', 'Tolgo i file scritti da Zanmato per questo programma. Le scelte restano, se lo ricolleghi.', 'Scollega', () => cambiaH('scollega', true));
  if (b.dataset.azh) return cambiaH(b.dataset.azh, true);
  if (b.dataset.v) { if (b.getAttribute('aria-checked') !== 'true') cambiaH(b.dataset.h, b.dataset.v); return; }
  if (b.dataset.h) cambiaH(b.dataset.h, b.getAttribute('aria-checked') !== 'true');
});
document.addEventListener('change', (e) => {
  if (!e.target.matches('#scheda-harness select')) return;
  const n = e.target, v = n.value;
  if (n.id === 'h-programma') { H.modello = H.aperta = null; n.blur(); return manda('harnessQuale', { k: v }); }
  if (n.id === 'h-modello') { H.modello = v; n.blur(); return disegnaHarness(); }
  n.blur(); cambiaH(n.dataset.h, v);
  $('#h-corpo')._h = ''; disegnaHarness();                       // finché l'app non conferma si vede il valore vero
});
