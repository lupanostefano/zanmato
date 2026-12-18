'use strict';
// L'elenco locale e il catalogo online conservano posizione e selezione separatamente.
const HF = { automatico: '', posiziona: false, aperto: '', cercato: false, pos: [0, 0], scelte: new Map(), giro: -1 };
const hf = id => document.getElementById('hf-' + id);
// Modelli che non chattano: si scaricano e si verificano, ma non si accendono né si collegano a OpenCode.
const ALTRI_HF = {
  voce: ['Voce', 'Trascrive la voce in testo. Si usa con il motore llama.cpp incluso, non in chat.'],
  embedding: ['Embedding', 'Trasforma i testi in numeri per cercare nei documenti. Non risponde in chat.'],
  reranker: ['Reranker', 'Riordina i risultati di una ricerca dal più pertinente. Non risponde in chat.']
};
const pesoHF = n => n < 1e9 ? num(Math.ceil(n / 1e6)) + ' MB' : num(n / 1e9, 2) + ' GB';
const liberaHF = () => Math.max(0, ...(S.schede || []).map(x => x.totale - x.usata)) * 1073741824;
function quantHF(nome) {
  const parti = nome.slice(0, -5).match(/(?:^|[._-])((?:UD-|QAT-)?(?:[IBTU]?Q\d[A-Z0-9_]*|BF16|F(?:16|32)|MXFP4|FP\d+)(?:_[A-Z0-9]+)*)($|[.-])/i);
  return parti ? parti[1].toUpperCase() : nome;
}
function vistaHF(online) {
  if (hf('home').hidden === online) return;
  const pagina = $('#scheda-modelli');
  HF.pos[online ? 0 : 1] = pagina.scrollTop;
  hf('home').hidden = online;
  document.getElementById('hf').hidden = !online;
  hf('apri').setAttribute('aria-pressed', online);
  hf('indietro').setAttribute('aria-pressed', !online);
  disegnaHub();
  pagina.scrollTop = HF.pos[online ? 1 : 0];
  if (online && !HF.cercato) hf('q').focus({ preventScroll: true });
}
hf('apri').onclick = () => vistaHF(true);
hf('indietro').onclick = () => vistaHF(false);
hf('form').onsubmit = e => {
  e.preventDefault();
  if (S.aggiungi.impegnato) return;
  HF.automatico = ''; HF.cercato = true; HF.aperto = ''; HF.scelte.clear();
  hf('filtri').open = false;
  $('#scheda-modelli').scrollTop = 0;
  manda('hfCerca', { q: hf('q').value, ordine: hf('ordine').value });
};
hf('consigli').onclick = e => {
  const b = e.target.closest('[data-varianti]');
  if (!b || S.aggiungi.impegnato) return;
  for (const k of ['max', 'min', 'uso', 'lingua']) hf(k).selectedIndex = 0;
  hf('q').value = b.dataset.varianti;
  hf('form').requestSubmit();
  HF.automatico = b.dataset.varianti;
};
hf('filtri').onchange = () => { HF.giro = -1; disegnaHub(); };
function apriHF(id) {
  if (S.aggiungi.impegnato) return;
  const prima = hf('lista').querySelector('[aria-expanded=true]');
  if (prima) html(prima.nextElementSibling, '');
  HF.aperto = HF.aperto === id ? '' : id;
  HF.posiziona = !!HF.aperto;
  if (HF.aperto) manda('hfCerca', { repo: id });
  else if (S.aggiungi.hub.attesa) manda('hfFerma');
  disegnaHub();
  const b = hf('lista').querySelector('[data-repo="' + id + '"]');
  if (b) { b.focus({ preventScroll: true }); b.scrollIntoView({ block: HF.aperto ? 'start' : 'nearest' }); }
}
function apertoConteggio(h, r) {
  return (h.selezione?.id === r.id && h.file.length) ? h.file.filter(x => !x.adattatore).length : r.varianti;
}
function disegnaHub() {
  const a = S.aggiungi;
  hf('viste').hidden = !a || !a.hub;
  if (!a || !a.hub) return;
  hf('apri').classList.toggle('hf-attesa', a.impegnato);
  if (document.getElementById('hf').hidden) return;
  hf('consigli').hidden = HF.cercato;
  if (!HF.cercato) html(hf('consigli'), consigliHF(a));
  const h = a.hub, uso = hf('uso').value, lingua = hf('lingua').value;
  for (const n of hf('form').elements) n.disabled = a.impegnato;
  const trovati = !HF.cercato ? [] : h.risultati.filter(r => (uso === 'tutti' || (ALTRI_HF[uso] ? r.tipo === uso : r.tipo === 'chat' && (!uso || r[uso]))) && (!lingua || r.lingue.includes(lingua)) && r.piace >= +hf('min').value);
  if (HF.automatico && HF.automatico === h.testo && !h.attesa) {
    HF.automatico = '';
    if (trovati.length === 1 && trovati[0].id === h.testo) {
      HF.aperto = h.testo; HF.posiziona = true;
      manda('hfCerca', { repo: HF.aperto });
    }
  }
  let t = '';
  if (!h.selezione && h.attesa) t = '<p>Ricerca in corso…</p><button class="collega" data-stop>Ferma</button>';
  else if (HF.cercato && !h.selezione && h.errore) t = '<p class="rosso">' + esc(h.errore) + '</p>';
  else if (!HF.cercato) t = '<strong>Catalogo online</strong><p>Scrivi un nome o premi Cerca per esplorare il catalogo.</p><p>Solo GGUF pubblici in un unico file. Inviamo la ricerca a Hugging Face.</p>';
  else if (!trovati.length) t = '<p>Nessun modello visibile. Cambia ricerca o filtri.</p>';
  if (HF.cercato && (!h.attesa || h.selezione) && (uso || lingua || +hf('min').value || hf('max').value)) t += '<button class="collega" data-reset>Azzera filtri</button>';
  if (HF.cercato && (!h.attesa || h.selezione)) t += '<button class="collega" data-consigli>Mostra consigli</button>';
  const lista = hf('lista');
  html(lista, (t ? '<div class="hf-sezione" role="status">' + t + '</div>' : '') + trovati.map((r, i) => {
    const [autore, nome] = r.id.split('/');
    return '<button class="hf-mode" data-repo="' + esc(r.id) + '" aria-controls="hf-v' + i + '" aria-expanded="false">' +
      '<strong translate="no">' + esc(nome) + '</strong><span><bdi translate="no">' + esc(autore) + (r.licenza ? ' · ' + esc(r.licenza) : '') + '</bdi>' + (ALTRI_HF[r.tipo] ? ' · ' + tr(ALTRI_HF[r.tipo][0]) : '') + '</span>' +
      '<span class="hf-quant"><small>' + num(r.piace) + ' <em>Mi piace</em></small><em>Quantizzazioni</em> · ' + apertoConteggio(h, r) + '</span></button>' +
      '<div class="hf-sezione" id="hf-v' + i + '" hidden></div>';
  }).join(''));
  for (const n of lista.querySelectorAll('[data-reset],[data-consigli]')) n.disabled = a.impegnato;
  for (const b of lista.querySelectorAll('[data-repo]')) {
    const aperto = b.dataset.repo === HF.aperto, d = b.nextElementSibling;
    b.disabled = a.impegnato;
    b.setAttribute('aria-expanded', aperto);
    d.hidden = !aperto;
    if (!aperto) continue;
    if (h.selezione?.id !== HF.aperto || h.attesa) html(d, '<p role="status">Leggo le versioni…</p>');
    else if (h.errore) html(d, '<p class="rosso" role="alert">' + esc(h.errore) + '</p><button class="collega" data-riprova>Riprova</button>');
    else if (h.file.length) {
      versioniHF(d, a);
      if (HF.posiziona) { HF.posiziona = false; b.scrollIntoView({ block: 'start' }); }
    }
  }
}
function versioniHF(d, a) {
  const h = a.hub, adattatori = h.file.filter(x => x.adattatore);
  if (!HF.scelte.has(HF.aperto)) HF.scelte.set(HF.aperto, { nome: '', occhi: '', verifica: false, collega: false });
  const s = HF.scelte.get(HF.aperto), altro = ALTRI_HF[h.selezione.tipo];
  if (altro) { s.verifica = s.collega = false; if (h.selezione.tipo === 'voce' && !s.occhi && adattatori.length) s.occhi = adattatori[0].nome; }
  const aggiorna = HF.giro !== h.giro || !d.querySelector('.hf-versioni');
  if (aggiorna) {
    HF.giro = h.giro;
    const max = hf('max').value;
    s.limite = !max ? Infinity : max === 'gpu' ? liberaHF() : parseInt(max) * 1e9;
    html(d, (altro ? '<p>' + tr(altro[1]) + ' ' + tr('Lo scarico e controllo le impronte, senza aggiungerlo all’elenco.') + '</p>' : '') + '<p>Più bit conservano in genere più dettaglio.</p>' +
      '<div class="hf-versioni" role="radiogroup" aria-label="Quantizzazioni"></div>' +
      (adattatori.length ? '<label>' + (h.selezione.tipo === 'voce' ? tr('Adattatore audio') : tr('Adattatore per le immagini')) + '<select id="hf-occhi">' + (h.selezione.tipo === 'voce' ? '' : '<option value="">' + tr('Solo testo') + '</option>') +
        adattatori.map(x => '<option translate="no" value="' + esc(x.nome) + '">' + esc(quantHF(x.nome) === x.nome || adattatori.filter(y => quantHF(y.nome) === quantHF(x.nome)).length > 1 ? x.nome : quantHF(x.nome)) + ' · ' + pesoHF(x.misura) + '</option>').join('') + '</select></label>' : '') +
      '<div class="hf-info"></div>' +
      '<div class="hf-azioni"><label class="hf-check"><input type="checkbox" id="hf-prova">Prova il modello in locale</label>' +
      '<label class="hf-check"><input type="checkbox" id="hf-collega">Aggiungi a OpenCode dopo la prova</label>' +
      '<p id="hf-no-oc">OpenCode non disponibile</p><button class="tasto pieno" data-prendi></button></div>' +
      '<div class="hf-stato" role="status"></div>');
    if (hf('occhi')) hf('occhi').value = s.occhi;
  }
  const peso = adattatori.find(x => x.nome === s.occhi)?.misura || 0;
  const file = h.file.filter(x => !x.adattatore && x.misura + peso <= s.limite);
  const v = d.querySelector('.hf-versioni');
  const nomi = file.map(x => quantHF(x.nome));
  const cartella = a.cartella.replace(/\\/g, '/').replace(/\/$/, '') + '/hf-' + h.selezione.revisione.slice(0, 16) + '/';
  const locali = new Set((S.modelli || []).map(x => (x.file || '').replace(/\\/g, '/')).filter(x => x.startsWith(cartella)).map(x => x.slice(cartella.length)));
  html(v, file.length ? file.map((x, i) => '<label class="hf-radio"><input type="radio" name="hf-file" value="' + esc(x.nome) + '"><bdi translate="no">' +
    esc(nomi.indexOf(nomi[i]) === nomi.lastIndexOf(nomi[i]) ? nomi[i] : x.nome) + '</bdi><span>' + (locali.has(x.nome) ? '<bdi>Sul PC</bdi> · ' : '') + pesoHF(x.misura) + '</span></label>').join('') :
    '<p>Nessuna versione nel limite di peso.</p><button class="collega" data-reset>Azzera filtri</button>');
  const m = file.find(x => x.nome === s.nome) || file.find(x => locali.has(x.nome)) || file.find(x => quantHF(x.nome).endsWith('Q4_K_M')) || file[0];
  d.querySelector('.hf-azioni').hidden = !m;
  if (!m) { html(d.querySelector('.hf-info'), ''); html(d.querySelector('.hf-stato'), ''); return; }
  if (!s.nome) s.nome = m.nome;
  s.visibile = m.nome;
  for (const n of v.querySelectorAll('input')) n.checked = n.value === s.visibile;
  if (aggiorna || v.dataset.selezione !== m.nome) {
    v.dataset.selezione = m.nome;
    const scelto = v.querySelector(':checked').parentElement;
    const inizio = scelto.offsetTop - v.offsetTop;
    if (aggiorna || inizio < v.scrollTop || inizio + scelto.offsetHeight > v.scrollTop + v.clientHeight)
      v.scrollTop = Math.max(0, inizio - 64);
  }
  const tot = m.misura + peso, libera = liberaHF();
  const nota = !a.scheda ? 'Memoria video non rilevata.' : tot > libera ? 'I file superano la memoria video libera. Potrebbe essere lento.' : altro ? '' : 'Il contesto richiede altra memoria.';
  html(d.querySelector('.hf-info'), '<p class="hf-file" translate="no">' + esc(s.visibile) + '</p><p class="hf-peso">' + pesoHF(tot) +
    (a.scheda ? ' · ' + pesoHF(libera) + ' <span>video liberi</span>' : '') + '</p><p' + (tot > libera ? ' class="hf-attesa"' : '') + '>' + nota + '</p>');
  const oc = S.harness && S.harness.opencode, altriH = (S.harness && S.harness.collegati) || [];
  if (!oc) s.collega = false;
  hf('no-oc').hidden = (!!oc && !altriH.length) || !!altro;
  html(hf('no-oc'), altriH.length ? 'Gli altri harness collegati lo vedono da soli.' : 'OpenCode non disponibile');
  hf('collega').parentElement.hidden = !oc || !!altro;
  hf('prova').parentElement.hidden = !!altro;
  hf('collega').checked = s.collega;
  hf('prova').checked = s.verifica || s.collega;
  const b = d.querySelector('[data-prendi]');
  html(b, locali.has(s.visibile) ? (s.collega ? 'Verifica e configura' : s.verifica ? 'Verifica e prova' : 'Verifica i file') :
    altro ? 'Scarica i file' : s.collega ? 'Scarica e configura' : s.verifica ? 'Scarica e prova' : 'Scarica dal catalogo');
  for (const n of d.querySelectorAll('input, select, [data-prendi]')) n.disabled = a.impegnato || (n === hf('prova') && s.collega);
  const e = a.esitoHub, p = a.scarico;
  let stato = '';
  if (e && s.inviato === s.visibile + '/' + s.occhi && s.giro === h.giro) {
    stato = '<p class="' + (e.fase === 'errore' ? 'rosso' : a.impegnato ? 'hf-attesa' : 'hf-peso') + '">' + esc(e.messaggio) + '</p>';
    if (e.fase === 'download' && p.id === 'hub' && p.fase) stato = '<p>' + (p.fase === 'controlla' ? 'Controllo che il file sia integro…' : pesoHF(p.fatti) + ' / ' + pesoHF(p.totale)) + '</p><div class="avanza"><i style="width:' + Math.min(100, 100 * p.fatti / (p.totale || 1)) + '%"></i></div><button class="collega" data-ferma>Ferma</button>';
    if (e.fase === 'verificato') stato += '<p><span>Chat verificata</span> · <span>' + (e.immagini ? 'Immagini verificate' : 'Immagini non verificate') + '</span> · <span>' + (e.strumenti ? 'Strumenti verificati' : 'Strumenti non verificati') + '</span></p>';
    if (e.id) stato += '<p translate="no">' + esc(e.id) + '</p><button class="collega" data-locale>Vai ai modelli sul PC</button>';
  }
  html(d.querySelector('.hf-stato'), stato);
}
hf('lista').onchange = e => {
  const n = e.target, s = HF.scelte.get(HF.aperto);
  if (n.name === 'hf-file') s.nome = n.value;
  if (n === hf('occhi')) { s.occhi = n.value; HF.giro = -1; }
  if (n === hf('prova')) s.verifica = n.checked;
  if (n === hf('collega')) s.collega = n.checked;
  disegnaHub();
};
hf('lista').onclick = e => {
  const b = e.target.closest('button');
  if (!b) return;
  if (b.hasAttribute('data-consigli')) {
    HF.cercato = false; HF.aperto = ''; hf('q').value = ''; disegnaHub(); return;
  }
  if (b.dataset.repo) return apriHF(b.dataset.repo);
  if (b.hasAttribute('data-riprova')) return manda('hfCerca', { repo: HF.aperto });
  if (b.hasAttribute('data-stop')) { HF.cercato = false; return manda('hfFerma'); }
  if (b.hasAttribute('data-ferma')) return manda('fermaScarico');
  if (b.hasAttribute('data-locale')) {
    vistaHF(false);
    const id = S.aggiungi.esitoHub?.id;
    const voce = Array.from(hf('home').querySelectorAll('strong')).find(x => x.title === id);
    if (voce) voce.closest('.voce').scrollIntoView({ block: 'center' });
    return;
  }
  if (b.hasAttribute('data-reset')) {
    for (const k of ['max', 'min', 'uso', 'lingua']) hf(k).selectedIndex = 0;
    HF.giro = -1; return disegnaHub();
  }
  if (!b.hasAttribute('data-prendi')) return;
  const h = S.aggiungi.hub, s = HF.scelte.get(HF.aperto);
  const dati = { giro: h.giro, nome: s.visibile, occhi: s.occhi, verifica: s.verifica || s.collega, collega: s.collega };
  const n = h.file.reduce((t, f) => t + ([dati.nome, dati.occhi].includes(f.nome) ? f.misura : 0), 0);
  const msg = [
    tr('Scarico i file mancanti e controllo le impronte.'),
    dati.verifica && n > liberaHF() && tr('Controlla la memoria disponibile prima di avviare il modello.'),
    dati.verifica && tr('Accendo il motore per la prova e lo lascio acceso. Nessuno strumento viene eseguito.'),
    s.collega && tr('Salvo una copia della configurazione esistente. Permessi e modello predefinito restano invariati.')
  ].filter(Boolean).join(' ');
  chiedi(pesoHF(n) + ' · ' + (h.selezione.licenza || tr('Licenza non indicata')), msg, 'Continua', () => {
    s.inviato = dati.nome + '/' + dati.occhi; s.giro = dati.giro;
    manda('hfScarica', dati);
    b.scrollIntoView({ block: 'center' });
  });
  const riepilogo = document.createElement('p');
  riepilogo.setAttribute('translate', 'no');
  riepilogo.textContent = h.selezione.id + ' · ' + dati.nome + (dati.occhi ? ' + ' + dati.occhi : '');
  $('#domanda-titolo').after(riepilogo);
  $('#domanda').scrollTop = 0;
};
