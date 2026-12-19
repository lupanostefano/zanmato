'use strict';
/* Il pannello disegna quello che riceve e manda comandi. Non decide nulla da solo:
   lo stato vero arriva dall'app (chrome.webview) oppure, nella prova, da dati finti. */

const $ = (s) => document.querySelector(s);
const pannello = $('#pannello');
let S = null;                 // ultimo stato ricevuto
let voci = new Map();         // registro: id -> voce
let scheda = 'riassunto';
let filtro = 'tutto';
let inPausa = false;
let aperta = null;            // id della riga aperta nel registro
let problemiVisti = Date.now();

// ---------- collegamento ----------
const ponte = window.chrome && window.chrome.webview;
function manda(cmd, altro) {
  const m = Object.assign({ cmd }, altro || {});
  if (ponte) ponte.postMessage(JSON.stringify(m));
  else if (window.PROVA) window.PROVA.comando(m);
}
function ricevi(m) {
  if (m.tipo === 'stato') { S = m; disegna(); aggiornaDomanda(); forseGiro(); }
  else if (m.tipo === 'log') aggiungi(m.voci, m.azzera);
  else if (m.tipo === 'apri') apri();
  else if (m.tipo === 'stima') arrivaStima(m);
  else if (m.tipo === 'nascosto') visibile = false;
  else if (m.tipo === 'scheda') vai(m.nome);
}
if (ponte) ponte.addEventListener('message', (e) => ricevi(e.data));

// ---------- aiuti ----------
const esc = (t) => String(t == null ? '' : t).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const num = (n, d) => Number(n).toLocaleString('it-IT', { useGrouping: 'always', minimumFractionDigits: d || 0, maximumFractionDigits: d || 0 });
const gb = (n) => num(n, n >= 100 ? 0 : 1);
const ora = (t) => new Date(t).toLocaleTimeString(LUOGO, { hour: '2-digit', minute: '2-digit' });
function durata(ms) {
  const s = Math.max(0, Math.round(ms / 1000));
  if (s < 60) return s + ' s';
  const m = Math.floor(s / 60);
  if (m < 60) return m + ' min';
  const h = Math.floor(m / 60);
  return h < 24 ? h + ' h ' + (m % 60) + ' min' : Math.floor(h / 24) + ' g ' + (h % 24) + ' h';
}
function html(nodo, testo) { if (nodo._h !== testo) { nodo._h = testo; nodo.innerHTML = testo; } }

// ---------- disegno ----------
const PAROLE = { spento: 'Spento', avvio: 'In avvio', acceso: 'Acceso', arresto: 'In arresto', errore: 'Errore' };

function disegna() {
  if (!S) return;
  pannello.dataset.stato = S.stato;
  $('#stato').textContent = PAROLE[S.stato] || S.stato;
  $('#sotto').textContent = frase();

  const leva = $('#interruttore');
  const attesa = S.stato === 'avvio' || S.stato === 'arresto';
  leva.setAttribute('aria-checked', S.stato === 'acceso' || S.stato === 'avvio');
  leva.classList.toggle('attesa', attesa);
  leva.disabled = S.stato === 'arresto';

  disegnaCentro();
  disegnaNovita();
  disegnaModello();
  disegnaMemoria();
  disegnaLibera();
  if (scheda === 'riassunto' && !inPausa) disegnaUltime(ordinate());
  disegnaModelli();
  disegnaTweak();
  disegnaHarness();
  disegnaOpzioni();
  $('#fissa').setAttribute('aria-pressed', !!S.fissato);
  $('#alto').setAttribute('aria-pressed', !!S.alto);
  $('#alto').title = S.alto ? 'Torna compatto' : 'A tutta altezza';
  posaGiro();
  battito();
}

// ---------- versioni nuove ----------
const novitaInCorso = (n) => (n.fase === 'scarica' ? 'Scarico l\'aggiornamento, ' + (n.totale ? Math.floor(100 * n.fatti / n.totale) : 0) + '%.' : n.fase === 'controlla' ? 'Controllo che il file sia integro…' : n.fase === 'installa' ? 'Installo: Zanmato si chiude e si riapre.' : '');
const pronta = (n) => (n.nuova === '?' ? 'È pronta una versione nuova di Zanmato.' : 'È pronta la versione ' + esc(n.nuova) + ' di Zanmato.');
const tastoNovita = (n) => (n.negozio && n.errore ? '<button class="tasto" data-az="apri-novita">Apri lo Store</button>' : n.installato || n.negozio ? '<button class="tasto pieno" data-az="installa-novita">Aggiorna</button>' : '<button class="tasto pieno" data-az="apri-novita">Scaricalo</button>');
function disegnaNovita() {
  const n = S.novita, c = $('#novita'); c.hidden = !n || !n.nuova; if (c.hidden) return;
  const ora = novitaInCorso(n);
  html(c, '<div><strong>' + pronta(n) + '</strong><p' + (n.errore ? ' class="rosso"' : '') + '>' + (ora || esc(n.errore) || '<button class="collega" data-az="apri-novita">Cosa cambia</button>') + '</p></div>' + (ora ? '' : tastoNovita(n)));
}
function opzioniNovita() {
  const n = S.novita; if (!n) return '';
  const detto = novitaInCorso(n) || (n.fase === 'cerca' ? 'Controllo…' : n.errore ? esc(n.errore) : n.nuova ? pronta(n) : n.controllata ? 'Hai l\'ultima versione.' : '');
  return '<div class="opzione"><span>Versione ' + esc(n.ora) + '</span>' + (n.nuova && !n.fase ? tastoNovita(n) : '<button class="tasto" data-az="cerca-novita"' + (n.fase ? ' disabled' : '') + '>Cerca aggiornamenti</button>') + (detto ? '<p' + (n.errore ? ' class="rosso"' : '') + '>' + detto + '</p>' : '') +
    (n.negozio ? '<p>Gli aggiornamenti arrivano da soli dal Microsoft Store. Li installo quando llama.cpp è spento e questa finestra è chiusa.</p></div>' : '</div>' +
    '<div class="opzione larga"><label for="aggiorna">Quando esce una versione nuova</label><select id="aggiorna">' + [['', 'Avvisami'], ['solo', 'Installala da solo'], ['mai', 'Non controllare']].filter((x) => n.installato || x[0] !== 'solo').map((x) => '<option value="' + x[0] + '"' + (x[0] === n.come ? ' selected' : '') + '>' + x[1] + '</option>').join('') + '</select><p>' +
    (n.come === 'mai' ? 'Controllo solo se premi il pulsante qui sopra.' : (n.come === 'solo' ? 'La installo quando llama.cpp è spento e questa finestra è chiusa. ' : '') + 'All\'avvio e una volta al giorno chiedo a GitHub qual è l\'ultima versione. Non mando altro.') + '</p></div>');
}
function aggiorna() {
  const via = () => manda('installaNovita');
  if (S.stato !== 'acceso' || !S.motore) return via();
  const calma = ['Aggiornare adesso?', 'Zanmato e llama.cpp si chiudono per circa un minuto, poi tornano come prima.', 'Aggiorna'];
  if (alLavoro()) chiediAlLavoro('Se aggiorni adesso, la risposta in corso si perde.', 'Aggiorna lo stesso', calma[1], calma[2], via);
  else chiedi(...calma, via);
}

function frase() {
  const m = S.modello, passati = Date.now() - S.da;
  switch (S.stato) {
    case 'spento': return 'Nessun modello occupa la memoria.';
    case 'avvio': return 'Preparo llama.cpp, ' + durata(passati) + '.';
    case 'arresto': return 'Chiudo tutto e libero la memoria, ' + durata(passati) + '.';
    case 'errore': return S.errore ? S.errore.testo : 'Qualcosa non ha funzionato.';
  }
  if (!m) return 'Nessun modello caricato.';
  if (m.stato === 'carica') return 'Carico il modello, ' + durata(Date.now() - m.da) + '.';
  if (m.stato === 'scarica') return 'Scarico il modello, ' + durata(Date.now() - m.da) + '.';
  if (S.prova && S.prova.fase && S.prova.fase !== 'carica') return 'Misuro quanto è veloce.';
  if (S.attivita === 'legge') return 'Sta leggendo la richiesta.';
  if (S.attivita === 'scrive') return 'Sta scrivendo una risposta.';
  return 'Pronto, in attesa di richieste.';
}

function disegnaCentro() {
  const b = $('#centro b'), s = $('#centro span'), m = S.modello;
  let grande = '', piccolo = '';
  if (anelloGiro()) {
    const n = G.tappe.length - 2, a = apertura();
    if (a && a.vuoto < 0.5) { grande = num(G.gb * a.pieno); piccolo = G.sotto; } else if (G.passo && G.passo <= n) { grande = num(G.passo); piccolo = 'di ' + n; }
  } else
  if (S.stato === 'acceso' && m && m.stato === 'pronto') {
    if (S.attivita === 'scrive' && S.velocita) { grande = num(S.velocita); piccolo = 'token al secondo'; }
    else if (m.contesto) {
      const p = 100 * (m.usato || 0) / m.contesto;
      grande = (p > 0 && p < 1 ? '<1' : num(p)) + '%'; piccolo = 'memoria chat';
    }
  }
  b.textContent = grande; s.textContent = piccolo;
}

function disegnaModello() {
  const m = S.modello, n = $('#modello');
  if (S.stato === 'errore' && S.errore) {
    html(n, '<strong>Non è partito come doveva</strong>' + (S.errore.porta ? '<button class="tasto pieno" data-az="porta">Usa un\'altra porta</button><p>Poi premi ON.</p>' : '<button class="tasto" data-az="vedi">Vedi perché</button><p>Premi ON per riprovare.</p>'));
    return;
  }
  if (!m && !(S.modelli || []).length && (S.stato === 'spento' || S.stato === 'acceso')) {
    html(n, '<strong>Scegli il primo modello</strong><button class="tasto pieno" data-az="comincia">Comincia</button><p>' + (trovati() ? 'Ne ho trovati ' + num(trovati()) + ' già su questo PC.' : 'Ne scarichi uno adatto al tuo PC, oppure usi i tuoi.') + '</p>');
    return;
  }
  if (!m) {
    const t = S.stato === 'spento' ? 'llama.cpp è spento' : S.stato === 'acceso' ? 'Nessun modello caricato' : 'Un momento…';
    const p = S.stato === 'acceso' ? 'Scegline uno. Se un programma lo chiede, si carica da solo.'
      : S.stato === 'spento' ? (S.avvioNome ? 'Premendo ON si carica ' + esc(S.avvioNome) + '.' : 'Premendo ON parte senza modelli.') : '&nbsp;';
    html(n, '<strong>' + t + '</strong>' + (S.stato === 'acceso' || S.stato === 'spento' ? '<button class="tasto" data-az="modelli">Scegli</button>' : '<span></span>') + '<p>' + p + '</p>');
    return;
  }
  const dove = (m.schede || []).map((x) => esc(x.nome)).join(' e ');
  let riga = m.stato === 'pronto' ? (dove ? 'Su ' + dove : 'Caricato') + (m.contesto ? ', contesto ' + num(m.contesto) : '') + '.'
    : m.stato === 'carica' ? 'Lo sto copiando sulla scheda video.' : 'Lo sto togliendo dalla memoria.';
  let nota = '';
  if (m.stato === 'pronto' && m.fuori > 1) nota = '<p class="nota">' + gb(m.fuori) + ' GB sono stati spostati fuori dalla scheda video: la prossima risposta partirà più lenta.</p>';
  html(n, '<strong title="' + esc(m.id) + '">' + esc(m.nome) + '</strong><button class="tasto" data-az="scarica"' + (m.stato === 'pronto' ? '' : ' disabled') + '>Scarica</button><p>' + riga + '</p>' + nota);
}

function barra(nome, llama, usata, totale, titolo) {
  const l = Math.min(1, llama / totale), u = Math.min(1, usata / totale);
  return '<div class="barra" title="' + esc(titolo) + '"><span>' + esc(nome) + '</span><div class="pista">' +
    '<i class="altri" style="clip-path:inset(0 ' + (100 - 100 * u).toFixed(1) + '% 0 0)"></i>' +
    '<i class="llama" style="clip-path:inset(0 ' + (100 - 100 * l).toFixed(1) + '% 0 0)"></i></div>' +
    '<span><b>' + gb(usata) + '</b> / ' + num(totale) + ' GB</span></div>';
}
function disegnaMemoria() {
  const n = $('#memoria'); let h = '';
  for (const g of S.schede || []) h += barra(g.nome, g.llama, g.usata, g.totale, g.nome + ': llama.cpp usa ' + gb(g.llama) + ' GB, in tutto ' + gb(g.usata) + ' GB' + (g.temp ? ', ' + g.temp + ' °C' : ''));
  if (S.ram) h += barra('RAM', S.ram.llama, S.ram.usata, S.ram.totale, 'Memoria fisica del PC');
  if (S.riservata) h += barra('Riservata', S.riservata.llama, S.riservata.usata, S.riservata.totale, 'Memoria promessa ai programmi (RAM più file di paging). Se si esaurisce, i programmi si chiudono.');
  h += '<div class="legenda"><span>llama.cpp</span><span>altri programmi</span></div>';
  html(n, h);
}

function disegnaLibera() {
  const n = $('#libera'); let t = '';
  if (S.stato === 'spento' && S.liberati > 0.1) t = 'Spegnendo hai liberato <b>' + gb(S.liberati) + ' GB</b> di memoria.';
  else if ((S.stato === 'acceso' || S.stato === 'errore') && S.riservata && S.riservata.llama > 0.05) t = 'Se lo spegni liberi circa <b>' + gb(S.riservata.llama) + ' GB</b> di memoria.';
  n.hidden = !t; html(n, t);
}

function disegnaModelli() {
  if (scheda !== 'modelli') return;
  const occupato = S.stato === 'avvio' || S.stato === 'arresto' || (S.modello && S.modello.stato !== 'pronto');
  let h = '';
  for (const m of S.modelli || []) {
    const attivo = S.modello && S.modello.id === m.id, st = attivo ? S.modello.stato : '';
    const dati = [m.gb ? gb(m.gb) + ' GB' : '', m.contesto ? 'contesto ' + num(m.contesto) : '', m.vista ? 'vede le immagini' : ''].filter(Boolean).join(', ');
    let sotto = '<p>' + dati + '</p>';
    if (m.occupa) sotto += '<p>Occupa ' + gb(m.occupa) + ' GB riservati</p>';
    if (m.errore) sotto += '<p class="errore">' + esc(m.errore) + '</p>';
    if (st === 'carica') sotto += '<p class="corso">Si sta caricando…</p>';
    if (st === 'scarica') sotto += '<p class="corso">Si sta scaricando…</p>';
    const tasto = st === 'pronto' ? '<button class="tasto" data-az="scarica">Libera memoria</button>'
      : '<button class="tasto" data-az="carica" data-id="' + esc(m.id) + '"' + (occupato ? ' disabled' : '') + '>' + (S.stato === 'spento' || S.stato === 'errore' ? 'Accendi' : 'Carica') + '</button>';
    h += '<div class="voce' + (attivo ? ' attivo' : '') + '"><div><strong title="' + esc(m.id) + '">' + esc(m.nome) + '</strong>' + sotto + '</div>' + tasto +
      (st === 'carica' || st === 'scarica' ? '<div class="scorre"></div>' : '') + '</div>';
  }
  if (!h) h = '<p class="nota-h">Nessun modello aggiunto. Scegli una cartella o apri Hugging Face.</p>' + ((S.aggiungi.catalogo || []).length && !trovati() ? '<button class="tasto pieno largo" data-az="consigliati">Vedi i modelli adatti al tuo PC</button>' : '');
  html($('#elenco-locale'), h + disegnaAggiungi());
  disegnaHub();
}

// ---------- modelli nuovi: quelli già sul PC, una cartella, oppure uno da scaricare ----------
let gestisce = false;
const trovati = () => (S.aggiungi && S.aggiungi.posti || []).reduce((s, x) => s + x.quanti, 0);
const quanti = (n) => (n === 1 ? 'Un modello' : num(n) + ' modelli');
function motori() {
  const m = S.motore, r = [];
  if (m.cuda) r.push(['cuda', 'CUDA, per NVIDIA']);
  if (m.vulkan) r.push(['vulkan', 'Vulkan, per tutte le schede']);
  if (m.ora && m.ora !== 'cuda' && m.ora !== 'vulkan') r.push([m.ora, m.ora]);
  if (!m.ora) r.push(['', 'Nessuno']);
  return r.concat([['?', 'Usa un mio llama.cpp…']]);
}
function disegnaAggiungi() {
  const a = S.aggiungi; if (!a) return '';
  const vuoto = !(S.modelli || []).length, aperto = vuoto || gestisce;
  let h = vuoto ? '' : '<button class="altre" data-az="gestisci" aria-expanded="' + !!gestisce + '">Aggiungi o togli modelli</button>';
  if (!aperto) return h;
  h += '<section class="aggiungi">';
  if (a.posti.length) h += '<h2>Già su questo PC</h2>' + a.posti.map((p) => '<div class="voce"><div><strong>' + esc(p.nome) + '</strong><p>' + quanti(p.quanti) + ', ' + gb(p.gb) + ' GB. ' + (p.quanti === 1 ? 'Lo uso dov’è, senza copiarlo.' : 'Li uso dove sono, senza copiarli.') + '</p></div><button class="tasto pieno" data-az="aggiungi" data-cartella="' + esc(p.cartella) + '">Aggiungi</button></div>').join('');
  h += '<div class="voce"><div><strong>I tuoi file GGUF</strong><p>Scegli la cartella: prendo tutti i modelli che contiene.</p></div><button class="tasto" data-az="scegli-cartella">Scegli</button></div>';
  if (!vuoto && gestisce) h += '<h2>Togli dall\'elenco</h2>' + S.modelli.map((m) => '<div class="voce"><div><strong>' + esc(m.nome) + '</strong><p>' + esc((m.file || '').split(/[\\/]/).pop()) + '</p></div><button class="tasto" data-az="togli" data-id="' + esc(m.id) + '" data-nome="' + esc(m.nome) + '">Togli</button></div>').join('');
  return h + '</section>';
}

function consigliHF(a) {
  const s = a.scarico;
  let h = '';
  if (a.catalogo.length) {
    // la memoria libera conta: se un'altra IA o un gioco occupa la scheda grande, consiglio quello che ci sta adesso
    // (1,5 GB di margine: browser e altri programmi di solito ne liberano tanto quando serve)
    const libera = Math.max(0, ...(S.schede || []).map((x) => x.totale - x.usata + (x.llama || 0)));
    const per = (lim) => a.catalogo.filter((c) => c.scheda <= lim);
    const ora = a.scheda ? per(libera + 1.5) : [], tutte = per(Math.ceil(a.scheda));
    const meglio = ora[ora.length - 1] || tutte[tutte.length - 1] || a.catalogo[0], occupata = ora.length && ora[ora.length - 1] !== tutte[tutte.length - 1];
    h += '<h2>Consigliati per questo PC</h2>' + (s.errore && s.id !== 'hub' ? '<p class="nota-h rosso">' + esc(s.errore) + '</p>' : '');
    for (const c of a.catalogo.slice().sort((x, y) => (y === meglio) - (x === meglio))) {
      const repo = (c.pagina || '').replace('https://huggingface.co/', '');
      const versioni = /^[\w.-]+\/[\w.-]+$/.test(repo) ? '<button class="collega" data-varianti="' + esc(repo) + '"' + (a.impegnato ? ' disabled' : '') + '>Vedi quantizzazioni</button>' : '';
      const suo = s.fase && s.id === c.id, peso = c.file.reduce((t, f) => t + f.misura, 0) / 1e9;
      h += '<div class="voce' + (suo ? ' attivo' : '') + '"><div><strong>' + esc(c.nome) + '</strong><p>' + gb(peso) + ' GB. ' + esc(c.per) + '</p>' +
        (suo ? '<p class="corso">' + (s.fase === 'controlla' ? 'Controllo che il file sia integro…' : gb(s.fatti / 1e9) + ' GB su ' + gb(s.totale / 1e9) + (s.velocita ? ', mancano ' + durata((s.totale - s.fatti) / s.velocita * 1000) : '')) + '</p>'
          : c === meglio ? '<p class="scelto">' + (occupata ? 'Consigliato per la memoria libera adesso' : a.scheda ? 'Consigliato per la tua scheda' : 'Consigliato per questo PC') + '</p>' : c.scheda > Math.ceil(a.scheda) ? '<p>Vuole una scheda da ' + num(c.scheda) + ' GB: qui sarebbe lento.</p>' : '') + versioni + '</div>' +
        (suo ? '<button class="tasto" data-az="ferma">Ferma</button><div class="avanza"><i style="width:' + (100 * s.fatti / (s.totale || 1)).toFixed(1) + '%"></i></div>' : '<button class="tasto' + (c === meglio && !a.impegnato ? ' pieno' : '') + '" data-az="prendi" data-id="' + esc(c.id) + '"' + (a.impegnato ? ' disabled' : '') + '>Scaricalo</button>') + '</div>';
    }
    h += '<p class="nota-h">Vengono da Hugging Face, con licenza libera. Finiscono in ' + esc(a.cartella) + '.</p>';
  }
  return h;
}

// ---------- voce: tieni premuto Ctrl destro, oppure microfono sempre aperto per i comandi ----------
function opzioniVoce() {
  const v = S.voce; if (!v) return '';
  const modi = [['', 'Spenta'], ['tasto', 'Tieni premuto Ctrl destro'], ['sempre', 'Microfono sempre aperto, per i comandi']];
  const schede = [['', 'La scheda più libera'], ['cpu', 'Processore']].concat(v.schede.map((x) => [x[0], x[1]]));
  if (v.scheda && !schede.some((x) => x[0] === v.scheda)) schede.push([v.scheda, v.scheda]);
  const opz = (l, ora) => l.map((x) => '<option value="' + esc(x[0]) + '"' + (x[0] === ora ? ' selected' : '') + '>' + esc(x[1]) + '</option>').join('');
  let h = '<div class="opzione larga" id="voce"><label for="voce-modo">Comandi a voce</label><select id="voce-modo">' + opz(modi, v.modo) + '</select>';
  if (v.scarico) h += '<p class="corso">Scarico il modello voce: ' + gb(v.scarico.fatti / 1e9) + ' GB su ' + gb(v.scarico.totale / 1e9) + '</p><div class="avanza"><i style="width:' + (100 * v.scarico.fatti / (v.scarico.totale || 1)).toFixed(1) + '%"></i></div><button class="collega" data-az="voce-ferma">Ferma</button>';
  else if (!v.modelli.length) h += '<p>Serve un modello voce: Qwen3-ASR 0.6B di Qwen, ' + gb(v.peso / 1e9) + ' GB, licenza Apache 2.0. Capisce l’italiano, l’inglese e altre 28 lingue.</p><button class="tasto" data-az="voce-scarica">Scaricalo</button>';
  else {
    if (v.modelli.length > 1) h += '<label for="voce-modello">Modello voce</label><select id="voce-modello">' + v.file.map((f, i) => '<option value="' + esc(f) + '"' + (f === v.scelto ? ' selected' : '') + ' translate="no">' + esc(v.modelli[i]) + '</option>').join('') + '</select>';
    h += '<label for="voce-scheda">Dove gira</label><select id="voce-scheda">' + opz(schede, v.scheda) + '</select>';
  }
  const stato = { avvio: 'Avvio il motore della voce…', pronta: v.modo === 'sempre' ? 'Pronta: di’ un comando.' : 'Pronta: tieni premuto Ctrl destro e parla.', ascolta: 'Ascolto…', capisce: 'Capisco…' }[v.stato];
  if (v.stato === 'errore') h += '<p class="rosso">' + esc(v.errore) + '</p>';
  else if (stato && v.modo) h += '<p' + (v.stato === 'pronta' ? '' : ' class="corso"') + '><span>' + stato + '</span>' + (v.stato === 'pronta' && v.dove ? ' · <span translate="no">' + esc(v.dove === 'cpu' ? 'CPU' : (v.schede.find((x) => x[0] === v.dove) || [0, v.dove])[1]) + '</span>' : '') + '</p>';
  if (v.sentito && v.modo) h += '<p>«<bdi>' + esc(v.sentito) + '</bdi>» · ' + (v.fatto && v.fatto !== v.sentito ? 'comando eseguito' : v.fatto ? 'scritto' : 'nessun comando') + ' · ' + v.ms + ' ms</p>';
  h += '<p>Se dici un comando lo esegue: apri…, scorri giù, nuova scheda, copia, indietro, alza il volume, scrivi… Il resto lo scrive dove c’è il cursore, anche in OpenCode. Con il microfono sempre aperto esegue tutti i comandi e non scrive il resto. Tutto resta su questo PC.</p></div>';
  return h;
}

function disegnaOpzioni() {
  if (scheda !== 'opzioni') return;
  if (document.activeElement && document.activeElement.matches('#scheda-opzioni select')) return;
  const scelte = ['<option value="">Nessuno</option>'].concat((S.modelli || []).map((m) => '<option value="' + esc(m.id) + '"' + (m.avvio ? ' selected' : '') + '>' + esc(m.nome) + '</option>')).join('');
  html($('#scheda-opzioni'),
    '<div class="opzione"><span>Apri Zanmato con Windows</span><button class="leva" role="switch" data-az="autostart" aria-checked="' + !!S.autostart + '" aria-label="Apri Zanmato con Windows"></button><p>Solo l\'icona, in basso a destra.</p></div>' +
    opzioniVoce() +
    '<div class="opzione larga"><label for="modello-avvio">Modello caricato quando premi ON</label><select id="modello-avvio">' + scelte + '</select><p>Vale dalla prossima accensione. Prima salvo una copia della configurazione.</p></div>' +
    (S.motore ? '<div class="opzione larga"><label for="motore">Motore di llama.cpp</label><select id="motore">' + motori().map((x) => '<option value="' + esc(x[0]) + '"' + (x[0] === S.motore.ora ? ' selected' : '') + '>' + esc(x[1]) + '</option>').join('') + '</select><p>CUDA è il più veloce con le schede NVIDIA recenti. Vulkan va con tutte le marche.</p></div>' : '') +
    '<div class="opzione"><label for="lingua">Lingua</label><select id="lingua">' + [['', 'Come Windows'], ['it', 'Italiano'], ['en', 'English']].map((x) => '<option value="' + x[0] + '"' + (x[0] === (S.lingua || '') ? ' selected' : '') + '>' + x[1] + '</option>').join('') + '</select></div>' +
    opzioniNovita() +
    '<div class="opzione"><span>Giro guidato</span><button class="tasto" data-az="giro">Rifai il giro guidato</button></div>' +
    '<div class="opzione"><span>Riavvia llama.cpp</span><button class="tasto" data-az="riavvia"' + (S.stato === 'acceso' ? '' : ' disabled') + '>Riavvia</button></div>' +
    '<div class="opzione"><span>Indirizzo per gli altri programmi</span><button class="tasto" data-az="copia-indirizzo">Copia</button><p>http://127.0.0.1:' + S.porta + '/v1, come quello di OpenAI. Funziona solo da questo PC.</p></div>' +
    '<div class="opzione"><span>Chat nel browser</span><button class="tasto" data-az="chat"' + (S.stato === 'acceso' ? '' : ' disabled') + '>Apri</button></div>' +
    '<div class="opzione"><span>Cartella con configurazione e log</span><button class="tasto" data-az="cartella">Apri</button></div>' +
    '<div class="opzione"><span>Segnala un problema o una risposta offensiva</span><button class="tasto" data-az="segnala">Segnala</button><p>Si apre la pagina del progetto su GitHub. Le risposte le scrive il modello e possono essere sbagliate.</p></div>' +
    '<div class="opzione"><span>Chiudi del tutto Zanmato</span><button class="tasto" data-az="esci">Esci</button><p>llama.cpp resta com\'è.</p></div>');
}

// ---------- registro ----------
function aggiungi(nuove, azzera) {
  if (azzera) voci = new Map();
  for (const v of nuove) voci.set(v.id, v);
  if (voci.size > 500) for (const k of [...voci.keys()].slice(0, voci.size - 400)) voci.delete(k);
  if (!inPausa) disegnaRegistro();
}
const passa = (v) => filtro === 'tutto' || (filtro === 'problemi' ? v.liv === 'errore' || v.liv === 'avviso' : v.cat === filtro);
const ordinate = () => [...voci.values()].sort((a, b) => a.t - b.t || a.id - b.id);
const rigaHtml = (v, extra) => '<button class="riga" data-voce="' + v.id + '" data-liv="' + esc(v.liv) + '"' + (extra || '') + '><time>' + ora(v.t) + '</time><i></i><em>' + esc(v.testo) + '</em></button>';

function disegnaUltime(tutte) {
  const riga = 30, posto = $('#scheda-riassunto').clientHeight - $('#ultime').offsetTop - 12;
  const quante = S && S.alto ? Math.max(2, Math.floor(posto / riga)) : S && !$('#novita').hidden ? 0 : S && S.modello && S.modello.fuori > 1 ? 1 : 2;   // compatto: con l'avviso sopra c'è posto per una riga sola
  html($('#ultime'), tutte.slice(quante ? -quante : tutte.length).reverse().map((v) => rigaHtml(v)).join(''));
}
function disegnaRegistro() {
  const tutte = ordinate();
  disegnaUltime(tutte);
  const nuovi = tutte.some((v) => v.liv === 'errore' && v.t > problemiVisti);
  html($('nav [data-scheda="registro"]'), 'Registro' + (nuovi && scheda !== 'registro' ? '<mark title="Nuovo problema"></mark>' : ''));
  if (scheda !== 'registro') return;
  const box = $('#righe'), su = box.scrollTop;
  let h = '', giorno = '';
  for (const v of tutte.filter(passa).reverse()) {
    const g = new Date(v.t).toLocaleDateString(LUOGO, { weekday: 'long', day: 'numeric', month: 'long' });
    if (g !== giorno) { h += '<div class="giorno">' + g + '</div>'; giorno = g; }
    const si = aperta === v.id;
    h += rigaHtml(v, ' aria-expanded="' + si + '"');
    if (si) h += '<div class="dettaglio"><pre>' + esc(v.dettaglio || 'Nessun dettaglio tecnico.') + '</pre><button class="tasto" data-copia="' + v.id + '">Copia</button></div>';
  }
  html(box, h || '<p class="vuoto">' + (filtro === 'problemi' ? 'Nessun problema registrato.' : 'Ancora niente da mostrare.') + '</p>');
  box.scrollTop = su;
}
const comeTesto = (v) => new Date(v.t).toLocaleString(LUOGO) + '  ' + tr(v.testo) + (v.dettaglio ? '\n' + v.dettaglio : '');
function copia(testo, nodo) {
  manda('copia', { testo });
  nodo.classList.add('fatto');
  const prima = nodo.title, t = nodo.classList.contains('tasto') ? nodo.textContent : null;
  if (t) nodo.textContent = 'Copiato'; else nodo.title = 'Copiato';
  setTimeout(() => { if (t) nodo.textContent = t; else nodo.title = prima; nodo.classList.remove('fatto'); }, 1200);
}

// ---------- domande ----------
let seSi = null, daFuoco = null, segue = null;
/// Hugging Face, aperto sui modelli consigliati per questa scheda.
function consigliati() {
  vistaHF(true);
  requestAnimationFrame(() => { const c = $('#hf-consigli'), p = $('#scheda-modelli'); if (!c || c.hidden) return; const barra = $('#hf-viste').getBoundingClientRect().bottom; p.scrollTop += c.getBoundingClientRect().top - barra - 4; });
}
function comincia() { vai('modelli'); if (!trovati() && (S.aggiungi.catalogo || []).length) return consigliati(); $('#scheda-modelli').scrollTop = 0; }
function chiedi(titolo, testo, si, azione, grave) {
  seSi = azione; daFuoco = document.activeElement; segue = null;
  $('#domanda').innerHTML = '<strong id="domanda-titolo" aria-live="polite">' + esc(titolo) + '</strong><p>' + esc(testo) + '</p><div><button class="tasto ' + (grave ? 'allerta' : 'pieno') + '" id="si">' + esc(si) + '</button><button class="tasto" id="no">Annulla</button></div>';
  $('#velo').hidden = $('#domanda').hidden = false; sfondoInerte(true);
  $('#no').focus();
}
/* «Sta ancora rispondendo»: se la risposta finisce mentre la domanda è aperta, la domanda lo dice e il pulsante torna normale
   (e viceversa, se ne arriva un'altra). Cambiano solo i testi: il fuoco resta dov'è e niente parte da solo. */
function chiediAlLavoro(perdita, siLoStesso, libero, si, azione) {
  chiedi('Sta ancora rispondendo', perdita, siLoStesso, azione, true);
  segue = { occupato: true, perdita, siLoStesso, libero, si };
}
function aggiornaDomanda() {
  if (!segue || alLavoro() === segue.occupato) return;
  const o = segue.occupato = alLavoro(), pronto = S.modello && S.modello.stato === 'pronto', b = $('#si');
  $('#domanda-titolo').textContent = o ? 'Sta ancora rispondendo' : pronto ? 'Ha finito di rispondere' : 'Non sta più rispondendo';
  $('#domanda p').textContent = o ? segue.perdita : segue.libero;
  b.textContent = o ? segue.siLoStesso : segue.si;
  b.classList.toggle('allerta', o); b.classList.toggle('pieno', !o);
}
function chiudiDomanda() {
  $('#velo').hidden = $('#domanda').hidden = true; seSi = segue = null; sfondoInerte(false);
  if (daFuoco && document.contains(daFuoco) && !daFuoco.disabled) daFuoco.focus(); daFuoco = null;   // il fuoco torna dove era
}
// con la domanda aperta la tastiera e il lettore di schermo non devono raggiungere quello che sta dietro
function sfondoInerte(si) { for (const e of document.querySelectorAll('#pannello > header, #testa, #pannello > main, #pannello > nav')) e.inert = si; }

// ---------- azioni ----------
const alLavoro = () => (S.attivita === 'scrive' || S.attivita === 'legge') && !(S.prova && S.prova.fase);
function accendi(id) { memoriaBasta(id || (S.modelli.find((m) => m.avvio) || {}).id, () => manda('accendi', { id: id || '' })); }
function spegni() {
  if (alLavoro()) chiediAlLavoro('Se spegni adesso, la risposta in corso si perde.', 'Spegni lo stesso', 'Adesso puoi spegnere senza perdere niente.', 'Spegni', () => manda('spegni'));
  else manda('spegni');
}
function memoriaBasta(id, fai) {
  const m = S.modelli.find((x) => x.id === id), r = S.riservata;
  if (!m || !r) return fai();
  const serve = m.occupa || m.gb * 1.25, libera = r.totale - r.usata + (S.modello ? r.llama : 0);
  if (serve + 2 < libera) return fai();
  chiedi('La memoria potrebbe non bastare', 'A ' + m.nome + ' servono circa ' + num(serve) + ' GB, liberi ce ne sono ' + num(libera) + '. Altri programmi potrebbero chiudersi.', 'Carica lo stesso', fai, true);
}
function carica(id) {
  const fai = () => memoriaBasta(id, () => manda('carica', { id }));
  if (S.stato === 'spento' || S.stato === 'errore') return accendi(id);
  if (alLavoro()) chiediAlLavoro('Se cambi modello adesso, la risposta in corso si perde.', 'Cambia lo stesso', 'Adesso puoi cambiare modello senza perdere niente.', 'Cambia modello', fai);
  else fai();
}
function scarica() {
  const fai = () => manda('scarica');
  if (alLavoro()) chiediAlLavoro('Se scarichi il modello adesso, la risposta in corso si perde.', 'Scarica lo stesso', 'Adesso puoi scaricare il modello dalla memoria senza perdere niente.', 'Scarica', fai);
  else fai();
}
function vai(nome) {
  scheda = nome;
  for (const b of document.querySelectorAll('nav button')) b.setAttribute('aria-selected', b.dataset.scheda === nome);
  for (const s of document.querySelectorAll('.scheda')) s.hidden = s.id !== 'scheda-' + nome;
  if (nome === 'registro') problemiVisti = Date.now();
  if (S) disegna();
  disegnaRegistro();
}

document.addEventListener('click', (e) => {
  const b = e.target.closest('button');
  if (!b) { if (e.target.id === 'velo') chiudiDomanda(); return; }
  if (b.id === 'si') { const f = seSi; chiudiDomanda(); f(); return; }
  if (b.id === 'no') return chiudiDomanda();
  if (b.dataset.scheda) return vai(b.dataset.scheda);
  if (b.id === 'chiudi') return manda('chiudi');
  if (b.id === 'alto') return manda('alto', { v: b.getAttribute('aria-pressed') !== 'true' });
  if (b.id === 'fissa') return manda('fissa', { v: b.getAttribute('aria-pressed') !== 'true' });
  if (b.id === 'interruttore') { if (S) { if (S.stato === 'acceso' || S.stato === 'avvio') spegni(); else accendi(); } return; }
  if (b.dataset.filtro) {
    filtro = b.dataset.filtro;
    for (const x of document.querySelectorAll('.filtro')) x.setAttribute('aria-pressed', x === b);
    $('#righe').scrollTop = 0;
    return disegnaRegistro();
  }
  if (b.id === 'pausa') {
    inPausa = !inPausa;
    b.setAttribute('aria-pressed', inPausa);
    b.title = inPausa ? 'Riprendi' : 'Metti in pausa';
    if (!inPausa) disegnaRegistro();
    return;
  }
  if (b.id === 'copia') return copia(ordinate().filter(passa).map(comeTesto).join('\n'), b);
  if (b.dataset.copia) return copia(comeTesto(voci.get(+b.dataset.copia)), b);
  if (b.dataset.voce) {
    const id = +b.dataset.voce;
    if (scheda !== 'registro') {
      filtro = 'tutto';
      for (const x of document.querySelectorAll('.filtro')) x.setAttribute('aria-pressed', x.dataset.filtro === 'tutto');
      aperta = id; vai('registro'); $('#righe').scrollTop = 0;
    } else { aperta = aperta === id ? null : id; disegnaRegistro(); }
    return;
  }
  switch (b.dataset.az) {
    case 'modelli': return vai('modelli');
    // il primo passo: se ci sono già modelli sul PC si parte da quelli, altrimenti dai consigliati per questa scheda
    case 'comincia': return comincia();
    case 'giro': return apriGiro(TAPPE);
    case 'consigliati': return consigliati();
    case 'vedi': filtro = 'problemi'; for (const x of document.querySelectorAll('.filtro')) x.setAttribute('aria-pressed', x.dataset.filtro === 'problemi'); return vai('registro');
    case 'carica': return carica(b.dataset.id);
    case 'scarica': return scarica();
    case 'autostart': return manda('autostart', { v: b.getAttribute('aria-checked') !== 'true' });
    case 'voce-scarica': return chiedi('Scaricare il modello voce?', gb(S.voce.peso / 1e9) + ' GB da Hugging Face, Qwen3-ASR 0.6B, licenza Apache 2.0. Controllo le impronte dei file. Il microfono si apre solo quando accendi la voce.', 'Scarica', () => manda('voceScarica'));
    case 'voce-ferma': return manda('voceFerma');
    case 'riavvia': return alLavoro() ? chiediAlLavoro('Se riavvii adesso, la risposta in corso si perde.', 'Riavvia lo stesso', 'Adesso puoi riavviare senza perdere niente.', 'Riavvia', () => manda('riavvia')) : manda('riavvia');
    case 'chat': return manda('chat');
    case 'porta': return manda('porta');
    case 'copia-indirizzo': manda('copia', { testo: 'http://127.0.0.1:' + S.porta + '/v1' }); b.textContent = 'Copiato'; return setTimeout(() => { b.textContent = 'Copia'; }, 1500);
    case 'cerca-novita': return manda('cercaNovita');
    case 'apri-novita': return manda('apriNovita');
    case 'segnala': return manda('segnala');
    case 'installa-novita': return aggiorna();
    case 'gestisci': gestisce = !gestisce; return disegnaModelli();
    case 'scegli-cartella': return manda('scegliModelli');
    case 'aggiungi': return manda('aggiungiModelli', { cartella: b.dataset.cartella });
    case 'prendi': return manda('scaricaModello', { id: b.dataset.id });
    case 'ferma': return manda('fermaScarico');
    case 'togli': {
      const id = b.dataset.id, resta = 'Il file resta sul disco: puoi aggiungerlo di nuovo quando vuoi.', fai = () => manda('togliModello', { id });
      return alLavoro() && S.modello && S.modello.id === id ? chiediAlLavoro('Se lo togli adesso, la risposta in corso si perde.', 'Togli lo stesso', resta, 'Togli', fai) : chiedi('Togliere ' + b.dataset.nome + ' dall\'elenco?', resta, 'Togli', fai);
    }
    case 'cartella': return manda('cartella');
    case 'esci': return manda('esci');
  }
});
document.addEventListener('change', (e) => {
  const n = e.target, v = n.value;
  if (n.id === 'modello-avvio') manda('modelloAvvio', { id: v });
  else if (n.id === 'motore') manda('motore', { v });
  else if (n.id === 'lingua') manda('lingua', { v });
  else if (n.id === 'aggiorna') manda('aggiorna', { v });
  else if (n.id === 'voce-modo' && v === 'sempre') chiedi('Microfono sempre aperto?', 'Zanmato eseguirà ogni comando che sente, anche «chiudi finestra», «incolla», «premi invio» e «scrivi…». Se parla qualcun altro vicino a te, o un video, li esegue lo stesso. Il resto di quello che dici non viene scritto.', 'Attiva', () => manda('voce', { modo: v, scheda: S.voce.scheda }));
  else if (n.id === 'voce-modo') manda('voce', { modo: v, scheda: S.voce.scheda });
  else if (n.id === 'voce-scheda') manda('voce', { modo: S.voce.modo, scheda: v });
  else if (n.id === 'voce-modello') manda('voceModello', { file: v });
  else return;
  n.blur(); $('#scheda-opzioni')._h = ''; if (S) disegnaOpzioni();
});
// Schede e scelte singole (tab e radio): Tab entra nel gruppo una volta sola, le frecce si muovono dentro, Home e Fine vanno agli estremi
function gruppoDi(b) { return b.closest('[role=tablist],[role=radiogroup]'); }
function sceglibili(g) { return [...g.querySelectorAll('[role=tab],[role=radio]')].filter((x) => !x.hidden && !x.disabled); }
function ruota() {
  for (const g of document.querySelectorAll('[role=tablist],[role=radiogroup]')) {
    const v = sceglibili(g); if (!v.length) continue;
    const scelto = v.find((x) => x.getAttribute('aria-selected') === 'true' || x.getAttribute('aria-checked') === 'true') || v[0];
    for (const x of v) { const t = x === scelto ? '0' : '-1'; if (x.getAttribute('tabindex') !== t) x.setAttribute('tabindex', t); }
  }
}
let ruotaPronta = false;
new MutationObserver(() => { if (ruotaPronta) return; ruotaPronta = true; queueMicrotask(() => { ruotaPronta = false; ruota(); }); })
  .observe(document.body, { subtree: true, childList: true, attributes: true, attributeFilter: ['aria-selected', 'aria-checked', 'hidden', 'disabled'] });
ruota();
document.addEventListener('keydown', (e) => {
  const b = e.target.closest && e.target.closest('[role=tab],[role=radio]'); if (!b || e.altKey || e.ctrlKey || e.metaKey) return;
  const g = gruppoDi(b); if (!g) return;
  const v = sceglibili(g), i = v.indexOf(b), ver = g.getAttribute('role') === 'radiogroup';
  let j = -1;
  if (e.key === 'ArrowRight' || (ver && e.key === 'ArrowDown')) j = (i + 1) % v.length;
  else if (e.key === 'ArrowLeft' || (ver && e.key === 'ArrowUp')) j = (i - 1 + v.length) % v.length;
  else if (e.key === 'Home') j = 0; else if (e.key === 'End') j = v.length - 1;
  if (j < 0) return;
  e.preventDefault(); v[j].focus(); v[j].click(); ruota();
});
// con la domanda aperta, o durante il giro guidato, Tab resta lì dentro
document.addEventListener('keydown', (e) => {
  const d = inGiro() ? $('#giro') : $('#domanda'); if (e.key !== 'Tab' || d.hidden) return;
  const f = [...d.querySelectorAll('button:not([hidden])')]; if (!f.length) return;
  const a = document.activeElement, primo = f[0], ultimo = f[f.length - 1];
  if (!d.contains(a)) { e.preventDefault(); primo.focus(); }
  else if (e.shiftKey && a === primo) { e.preventDefault(); ultimo.focus(); }
  else if (!e.shiftKey && a === ultimo) { e.preventDefault(); primo.focus(); }
});
document.addEventListener('keydown', (e) => { if (e.key === 'Escape') { if (inGiro()) chiudiGiro(); else if (!$('#domanda').hidden) chiudiDomanda(); else manda('chiudi'); } });
document.addEventListener('contextmenu', (e) => { if (!e.target.closest('pre')) e.preventDefault(); });

// ---------- impronta: 96 tacche, la forma dipende dal nome del modello ----------
const tela = $('#impronta canvas'), g2 = tela.getContext('2d');
const N = 96, calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;
let visibile = true, lung = new Float32Array(N), luce = new Float32Array(N), forma = null, formaDi = null, gira = 0, ultimo = 0;

function impronta(nome) {
  if (formaDi === nome) return forma;
  let h = 2166136261;
  for (const c of nome) h = Math.imul(h ^ c.charCodeAt(0), 16777619) >>> 0;
  const caso = () => { h = (Math.imul(h, 1664525) + 1013904223) >>> 0; return h / 4294967296; };
  const onde = [2, 3, 5, 8, 13].map((k) => ({ k, a: (0.35 + caso()) / Math.sqrt(k), f: caso() * 6.283 }));
  const v = Array.from({ length: N }, (_, i) => onde.reduce((s, o) => s + o.a * Math.sin(o.k * i / N * 6.283 + o.f), 0) + (caso() - 0.5) * 0.5);
  const min = Math.min(...v), max = Math.max(...v);
  formaDi = nome;
  return forma = v.map((x) => 0.18 + 0.82 * (x - min) / (max - min));
}
function vivo() {
  if (!S) return false;
  return S.stato === 'avvio' || S.stato === 'arresto' || (S.modello && S.modello.stato !== 'pronto') || S.attivita === 'scrive' || S.attivita === 'legge';
}
let inCorso = false;
function battito() { if (!inCorso && visibile) { inCorso = true; requestAnimationFrame(fotogramma); } }

function fotogramma(t) {
  if (!visibile || !S) { inCorso = false; return; }
  const g = anelloGiro(), apre = g ? apertura() : null;
  if (t - ultimo < (apre ? 15 : 40)) { requestAnimationFrame(fotogramma); return; }   // al massimo 25 al secondo, 60 solo mentre il giro si apre
  const passo = 1 - Math.pow(0.78, Math.min(120, t - ultimo) / 40);   // stessa velocità con qualunque numero di fotogrammi
  ultimo = t;
  if (apre) disegnaCentro();
  const pieno = g ? fino() : 0;                // nel giro guidato l'anello segna i passi
  const m = S.modello, f = g ? impronta(nomeGiro()) : m ? impronta(m.id) : null, anima = !g && vivo() && !calmo;
  const transito = !g && (S.stato === 'avvio' || S.stato === 'arresto' || (m && m.stato !== 'pronto'));
  const usato = m && m.contesto ? Math.max(0.01, (m.usato || 0) / m.contesto) : 0;
  if (anima) gira = (gira + (transito ? 0.011 : 0.017)) % 1;
  let muove = anima || !!apre || (g && pieno !== G.arrivo);
  for (let i = 0; i < N; i++) {
    const p = i / N;
    let L = 0.04, A = 0.25;
    if (apre) { if (p < apre.pieno && p >= apre.vuoto) { L = f[i] + 0.3 * Math.exp((p - apre.pieno) * 14) * (apre.pieno < 1 ? 1 : 0); A = 1; } }   // la tacca nasce più lunga e si assesta
    else if (g) { if (p < pieno) { L = f[i]; A = 1; } }
    else if (f && S.stato === 'acceso') { L = f[i]; A = p < usato ? 1 : 0.42; }
    if (transito) {
      const d = (gira - p + 1) % 1, coda = Math.max(0, 1 - d * 2.4);
      L = (f ? f[i] * 0.45 : 0.12) + coda * 0.55; A = 0.25 + coda * 0.75;
    } else if (anima) {
      const o = Math.sin((p * 6 - gira * 6) * 6.283);
      L = Math.min(1, f[i] * (0.8 + 0.28 * o)); A = 0.6 + 0.4 * o;
    }
    lung[i] += (L - lung[i]) * passo; luce[i] += (A - luce[i]) * passo;
    if (Math.abs(L - lung[i]) > 0.004 || Math.abs(A - luce[i]) > 0.01) muove = true;
  }
  g2.clearRect(0, 0, 304, 304);
  g2.lineWidth = 3;
  const tinta = !g && S.stato === 'errore' ? '240,112,90' : transito ? '229,170,79' : '245,241,231';
  for (let i = 0; i < N; i++) {
    const a = i / N * 6.283185 - 1.570796, c = Math.cos(a), s = Math.sin(a), r0 = 92, r1 = 92 + 5 + lung[i] * 52;
    g2.strokeStyle = 'rgba(' + tinta + ',' + luce[i].toFixed(3) + ')';
    g2.beginPath(); g2.moveTo(152 + c * r0, 152 + s * r0); g2.lineTo(152 + c * r1, 152 + s * r1); g2.stroke();
  }
  if (muove) requestAnimationFrame(fotogramma); else inCorso = false;
}

function apri() {
  visibile = true;
  pannello.classList.remove('si-apre'); void pannello.offsetWidth; pannello.classList.add('si-apre');
  if (S) { disegna(); forseGiro(); }
  battito();
}
// i secondi scorrono anche senza nuovi messaggi
setInterval(() => { if (visibile && S && vivo()) { $('#sotto').textContent = frase(); } }, 1000);

manda('pronta');
