'use strict';
/* Scheda Tweak: muovi un valore, vedi subito se ci sta nella scheda video, poi misuri la velocità vera.
   Ci sono solo i valori che cambiano davvero velocità e memoria. */

const T = { id: null, v: null, struttura: '', faseVista: '', inizio: 0, errore: '', stime: new Map(), chiesta: null, attesa: null };
const KV = { f16: 'Piena', q8_0: 'Media', q4_0: 'Compatta' };
const PASSI = [4096, 8192, 16384, 32768, 49152, 65536, 98304, 131072, 163840, 204800, 262144, 327680, 393216, 524288, 786432, 1048576];
const NOMI = { c: 'Contesto', kv: 'Memoria della chat', strati: 'Strati sulla scheda', anticipo: 'Token anticipati', blocco: 'Blocco di lettura' };

const SPIEGA = {
  c: (t) => '<b>Quanto testo tiene a mente:</b> domanda, file e risposta insieme. Più è alto, più memoria video occupa.<br><b>Cosa cambia:</b> da solo non rende il modello più veloce. Abbassarlo aiuta quando la scheda è quasi piena, perché il modello ci sta tutto. Se è troppo basso, i lavori lunghi si interrompono.<br>Questo modello arriva a ' + num(t.maxContesto) + '.',
  kv: () => '<b>Come conserva il testo già letto.</b> Piena occupa quasi il doppio di Media e più del triplo di Compatta.<br><b>Cosa cambia:</b> Piena di solito è un po\' più veloce e fedele. Media e Compatta liberano memoria video, utile per un contesto più grande. Compatta può perdere qualche dettaglio nei testi lunghi.',
  strati: (t) => '<b>Il modello è fatto a strati</b> (questo ne ha ' + (t.maxStrati - 1) + ', più quello finale). Quelli sulla scheda video sono molto veloci, gli altri li calcola il processore.<br><b>Cosa cambia:</b> è il valore che pesa di più. Se ci sta, lascialo su ' + (t.iniziali.strati < 0 ? 'Auto' : 'Tutti') + '. Anche pochi strati fuori possono rallentarlo molto: abbassalo solo per fare posto ad altri programmi.',
  anticipo: () => '<b>Una parte piccola del modello indovina i prossimi pezzi di parola</b> e quella grande li controlla tutti insieme.<br><b>Cosa cambia:</b> se indovina spesso, scrive più in fretta. Se sbaglia, butta via lavoro. Aiuta molto di più con il codice che con i testi. Il numero migliore è diverso per ogni modello: prova da 2 a 6. La qualità delle risposte non cambia. Spenti libera un po\' di memoria.',
  blocco: () => '<b>Quanti token legge in un colpo solo.</b><br><b>Cosa cambia:</b> più è alto, prima legge file e testi lunghi, ma usa un po\' più di memoria video. La velocità di scrittura resta uguale.',
  scrive: () => '<b>Token scritti al secondo:</b> i pezzi di parola che escono mentre risponde. Non si imposta, si misura: è la media fra una richiesta di codice e una di testo. Con conversazioni molto lunghe scende.',
  legge: () => '<b>Token letti al secondo:</b> quanto in fretta legge la domanda prima di rispondere. Conta quando gli dai file o testi lunghi.',
};

const modelloT = () => (S && S.modelli || []).find((m) => m.id === T.id);
const visibili = (t) => Object.keys(NOMI).filter((k) => t.ora[k] != null);
const uguali = (a, b) => Object.keys(NOMI).every((k) => a[k] == null || b[k] == null || String(a[k]) === String(b[k]));
const NORMALE = 5;                                             // sotto il 5% è solo oscillazione: lo stesso modello, ricaricato, cambia fino al 3-4%
const velo = (n) => num(n, n < 10 ? 1 : 0);                    // una velocità: sotto 10 anche il decimale conta
// due misure si mettono accanto solo se fatte allo stesso modo: stessa lunghezza, stesso motore, stessa scheda. Quelle vecchie non lo dicono: restano fuori
const pari = (a, b) => !!a.posto && a.righe > 0 && ['posto', 'righe', 'risposta', 'letti', 'scritti'].every((k) => a[k] === b[k]);
const misuraDi = (t, v) => t.prove.find((p) => !p.errore && uguali(v, p.valori));

function scala(k, t) {
  if (k === 'c') return [...new Set([...PASSI.filter((x) => x <= t.maxContesto), t.maxContesto, t.ora.c, t.iniziali.c])].sort((a, b) => a - b);
  if (k === 'strati') return [...Array(t.maxStrati).keys(), t.iniziali.strati < 0 ? -1 : t.maxStrati];
  if (k === 'anticipo') return [0, 1, 2, 3, 4, 5, 6, 7, 8];
  return [256, 512, 1024, 2048];
}
function posto(k, t, v) {
  const s = scala(k, t); let i = s.indexOf(v);
  if (i < 0) { i = 0; s.forEach((x, n) => { if (Math.abs(x - v) < Math.abs(s[i] - v)) i = n; }); }
  return i;
}
function dillo(k, t, v) {
  if (k === 'kv') return KV[v] || v;
  if (k === 'strati') return v < 0 ? 'Auto' : v >= t.maxStrati ? 'Tutti' : String(v);
  if (k === 'anticipo' && v === 0) return 'Spenti';
  return num(v);
}
/* quello che si digita: numeri con o senza punti, oppure le parole mostrate nella casella */
function capisci(k, t, testo) {
  let p = testo.trim().toLowerCase();
  if (INGLESE) p = { all: 'tutti', off: 'spenti' }[p] || p.replace(/,/g, '').replace('.', ',');   // in inglese la virgola separa le migliaia
  if (k === 'strati' && p === 'tutti') return t.maxStrati;
  if (k === 'strati' && p === 'auto') return t.iniziali.strati < 0 ? -1 : t.maxStrati;
  if (k === 'anticipo' && p === 'spenti') return 0;
  let n = parseFloat(p.replace(/[.\s]/g, '').replace(',', '.'));
  if (!isFinite(n)) return null;
  if (k === 'c') { if (/k$/.test(p)) n *= 1024; n = Math.min(t.maxContesto, Math.max(1024, n)); return n === t.maxContesto ? n : Math.floor(n / 256) * 256; }
  const [min, max] = { strati: [0, t.maxStrati], anticipo: [0, 16], blocco: [64, 2048] }[k];
  return Math.round(Math.min(max, Math.max(min, n)));
}
function racconta(t, v) {
  const d = visibili(t).filter((k) => v[k] != null && String(v[k]) !== String(t.iniziali[k])).map((k) => ({
    c: () => 'contesto ' + num(v.c), kv: () => 'memoria ' + dillo('kv', t, v.kv).toLowerCase(), strati: () => v.strati < 0 ? 'strati automatici' : v.strati >= t.maxStrati ? 'tutti gli strati' : v.strati + ' strati',
    anticipo: () => v.anticipo ? v.anticipo + (v.anticipo === 1 ? ' anticipato' : ' anticipati') : 'anticipo spento', blocco: () => 'blocco ' + num(v.blocco) }[k]()));
  return d.length ? d.join(', ') : 'valori iniziali';
}

// ---------- struttura: si ricostruisce solo se cambia il modello o i valori disponibili ----------
const perche = (k) => '<button class="perche" data-perche="' + k + '" aria-expanded="false" aria-label="Cosa significa: ' + (NOMI[k] || (k === 'scrive' ? 'token scritti' : 'token letti')) + '">?</button>';

function costruisci(m) {
  const t = m.tweak;
  let h = '<select id="t-modello" aria-label="Modello da regolare">' + S.modelli.map((x) => '<option value="' + esc(x.id) + '"' + (x.id === T.id ? ' selected' : '') + '>' + esc(x.nome) + '</option>').join('') + '</select>';
  for (const k of visibili(t)) {
    const corpo = k === 'kv'
      ? '<div class="tre" role="radiogroup" aria-label="' + NOMI.kv + '">' + Object.keys(KV).map((x) => '<button role="radio" data-kv="' + x + '">' + KV[x] + '</button>').join('') + '</div>'
      : '<input type="range" data-k="' + k + '" min="0" max="' + (scala(k, t).length - 1) + '" step="1" aria-label="' + NOMI[k] + '">';
    h += '<div class="manopola" data-riga="' + k + '"><label' + (k === 'kv' ? '' : ' for="t-' + k + '"') + '>' + NOMI[k] + '</label>' + perche(k) + '<span class="era"></span>' +
      (k === 'kv' ? '<span></span>' : '<input class="valore" id="t-' + k + '" data-k="' + k + '" autocomplete="off" spellcheck="false">') + corpo + '<p class="spiega" data-spiega="' + k + '" hidden></p></div>';
  }
  h += '<div id="t-prove"></div>';
  $('#t-valori').innerHTML = h;
}

function disegnaTweak() {
  if (scheda !== 'tweak' || !S.modelli) return;
  $('#t-esito').hidden = !S.modelli.length;
  if (!S.modelli.length) {
    clearTimeout(T.attesa); T.attesa = T.id = T.v = null; T.struttura = '';
    if (!$('#t-valori [data-az="comincia"]')) $('#t-valori').innerHTML = '<p class="vuoto-t">Qui regoli il modello: quanto testo ricorda, quanta memoria usa, quanto va veloce. Vedi la memoria che serve prima di caricarlo, poi misuri la velocità vera con un pulsante.</p><button class="tasto pieno" data-az="comincia">Scegli il primo modello</button>';
    return;
  }
  if (!modelloT()) { const p = S.modelli.find((m) => S.modello && m.id === S.modello.id) || S.modelli.find((m) => m.avvio) || S.modelli[0]; if (!p) return; T.id = p.id; T.v = null; }
  const m = modelloT(), t = m.tweak; if (!t) return;

  const p = S.prova || { fase: '' };
  if (T.faseVista && !p.fase) {                                // prova appena finita: i cursori tornano ai valori in uso
    const ultima = t.prove[0];
    T.errore = ultima && ultima.errore && ultima.t >= T.inizio ? ultima.errore + ' Ho rimesso i valori di prima.' : p.errore || '';
    T.v = null;
  }
  if (!T.faseVista && p.fase) T.inizio = p.da - 1000;
  T.faseVista = p.fase;
  if (!T.v) T.v = Object.assign({}, t.ora);

  const struttura = [T.id, S.modelli.map((x) => x.id), visibili(t), t.maxContesto, t.ora.c, t.iniziali.c].join('|');
  if (struttura !== T.struttura) { T.struttura = struttura; costruisci(m); }
  disegnaValori(t, !!p.fase);
  disegnaProve(t, !!p.fase);
  disegnaEsito(m, t, p);
  chiediStima();
}

function disegnaValori(t, fermo) {
  $('#t-modello').disabled = fermo;
  for (const k of visibili(t)) {
    const riga = $('[data-riga="' + k + '"]'), v = T.v[k], mosso = String(v) !== String(t.ora[k]);
    riga.classList.toggle('mosso', mosso);
    riga.querySelector('.era').textContent = mosso ? 'ora è ' + dillo(k, t, t.ora[k]) : '';
    if (k === 'kv') { for (const b of riga.querySelectorAll('[data-kv]')) { b.setAttribute('aria-checked', b.dataset.kv === v); b.disabled = fermo; } continue; }
    const c = riga.querySelector('[type=range]'), n = riga.querySelector('.valore'), i = posto(k, t, v);
    c.disabled = n.disabled = fermo;
    if (+c.value !== i) c.value = i;
    c.style.setProperty('--q', (100 * i / (c.max || 1)) + '%');
    c.setAttribute('aria-valuetext', tr(dillo(k, t, v)));
    if (document.activeElement !== n) n.value = tr(dillo(k, t, v));
  }
}

function disegnaProve(t, fermo) {
  const buone = t.prove.filter((p) => !p.errore).filter((p, i, l) => pari(l[0], p)), punta = buone.slice().sort((a, b) => b.scrive - a.scrive);
  const prima = punta.length > 1 && punta[0].scrive > punta[1].scrive * (1 + NORMALE / 100) ? punta[0] : null;
  let h = '';
  if (t.prove.length) {
    h = '<h2>Prove fatte</h2>' + t.prove.map((p, i) => '<button class="prova" data-prova="' + i + '"' + (fermo ? ' disabled' : '') + '><b>' + (p.errore ? '<i>no</i>' : velo(p.scrive)) + '</b><span class="sr">' + (p.errore ? 'prova non riuscita' : 'token al secondo scrivendo') + '</span><span>' + esc(racconta(t, p.valori)) +
      '<small>' + (p.errore ? esc(p.errore) : 'legge ' + num(p.legge) + (p.video ? ', ' + gb(p.video) + ' GB sulla scheda' : '')) + '</small></span><em>' + (uguali(t.ora, p.valori) ? 'in uso' : p === prima ? 'la più veloce' : '') + '</em></button>').join('');
  }
  const diversi = !uguali(t.iniziali, T.v);
  h += '<div class="inizio"><p>I valori provati restano in uso. Prima di cambiare salvo una copia della configurazione.</p><button class="tasto" data-az="t-iniziali"' + (diversi && !fermo ? '' : ' disabled') + '>Valori iniziali</button></div>';
  html($('#t-prove'), h);
}

/* Il numero grande: quanto è cambiata la velocità di scrittura nell'ultima misura.
   Il programma dà il confronto solo fra misure vere dello stesso modello, con la stessa lunghezza, lo stesso motore e la stessa scheda. */
function salto(p) {
  const c = p.confronto;
  if (!c) return p.altre ? '<p>Nessun confronto con le prove di prima: hanno lunghezza, motore o scheda diversi.</p>' : '';
  const d = 100 * (p.scrive / c.scrive - 1), soglia = Math.ceil(Math.max(NORMALE, p.oscilla || 0, c.oscilla || 0));
  const chi = { iniziali: 'che con i valori iniziali', stessi: 'della misura di prima, con gli stessi valori', precedente: 'della misura precedente' }[c.con];
  const da = '<small>Da ' + velo(c.scrive) + ' a ' + velo(p.scrive) + ' token al secondo</small>';
  if (Math.abs(d) < soglia) return '<b>Uguale</b><p><span>Scrive come prima</span><small>' + (c.con === 'iniziali' ? 'Rispetto ai valori iniziali' : 'Rispetto alla misura precedente') + '. Sotto il ' + soglia + '% è oscillazione</small></p>';
  const grande = d >= 200 ? '×' + num(p.scrive / c.scrive, p.scrive / c.scrive < 10 ? 1 : 0) : (d > 0 ? '+' : '−') + num(Math.abs(d)) + '%';   // «+1.071%» non si legge: meglio «×12»
  return '<b>' + grande + '</b><p><span>Scrive più ' + (d > 0 ? 'veloce ' : 'piano ') + chi + '</span>' + da + '</p>';
}

function disegnaEsito(m, t, p) {
  const s = T.stime.get(chiaveStima()), n = $('#t-stima'); let h = '', nota = '';
  for (const x of s || []) {
    const g = (S.schede || []).find((y) => y.nome === x.nome) || (S.schede || []).find((y) => y.nome.includes(x.nome)); if (!g) continue;
    const altri = Math.max(0, g.usata - g.llama);
    if (x.gb > g.totale) nota = 'Non ci sta nella scheda: può rallentare molto o non partire.';
    else if (x.gb + altri > g.totale && !nota) nota = 'Altri programmi ora usano ' + gb(altri) + ' GB della scheda: la misura verrebbe più lenta del normale.';
    h += barra(g.nome, x.gb, Math.min(g.totale, x.gb + altri), g.totale, 'Il modello occuperebbe circa ' + gb(x.gb) + ' GB, gli altri programmi ne usano ' + gb(altri)).replace(/<b>[^<]*<\/b>/, '<b>' + gb(x.gb) + '</b>');
  }
  if (s !== undefined || !n._h) html(n, h || '<p class="sotto">' + (s === null ? 'Non riesco a stimare la memoria.' : 'Calcolo la memoria…') + '</p>');

  html($('#t-nota'), T.errore ? '<span class="rosso">' + esc(T.errore) + '</span>' : nota);

  const adesso = misuraDi(t, T.v), mosso = !uguali(t.ora, T.v);
  const ultima = !p.fase && !mosso && !T.errore && adesso && adesso === t.prove[0] ? adesso : null;   // il numero grande vale solo per la misura appena fatta
  html($('#t-salto'), ultima ? salto(ultima) : '');
  const inUso = misuraDi(t, t.ora);
  const confronto = mosso ? (!adesso || inUso && pari(adesso, inUso) ? inUso : null) : ultima ? ultima.confronto : adesso && t.prove.find((x) => !x.errore && !uguali(t.ora, x.valori) && pari(adesso, x));
  let sx;
  if (p.fase) {
    const passati = durata(Date.now() - p.da);
    sx = '<p class="corso">' + (p.fase === 'carica' ? 'Carico il modello' : p.fase === 'base' ? 'Misuro prima com\'è adesso' : 'Misuro la velocità') + ', ' + passati + '</p>';
  } else {
    const cifra = (k, nome) => '<div class="misura"><b>' + (adesso ? velo(adesso[k]) : '–') + '</b><span>' + nome + '</span>' + perche(k) + '<small>' + (confronto ? (mosso ? 'ora ' : 'prima ') + velo(confronto[k]) : '') + '</small></div>';
    sx = cifra('scrive', 'scritti/s') + cifra('legge', 'letti/s');
  }
  html($('#t-numeri'), sx);
  const b = $('#t-prova');
  b.textContent = p.fase ? 'Interrompi' : mosso ? 'Applica e misura' : S.stato === 'spento' ? 'Accendi e misura' : misuraDi(t, t.ora) ? 'Rimisura' : 'Misura';
  b.className = 'tasto' + (p.fase ? '' : ' pieno');
  b.disabled = !p.fase && (S.stato === 'avvio' || S.stato === 'arresto' || !!m.errore && m.errore.startsWith('Manca') || (S.modello && S.modello.stato !== 'pronto'));
  for (const x of document.querySelectorAll('#t-esito .perche')) x.setAttribute('aria-expanded', T.aperta === x.dataset.perche);
}

// ---------- stima della memoria, una richiesta alla volta ----------
const chiaveStima = () => T.id + JSON.stringify(T.v);
function chiediStima() {
  const k = chiaveStima();
  if (T.stime.has(k) || T.chiesta || T.attesa || (S.prova && S.prova.fase)) return;
  T.attesa = setTimeout(() => { T.attesa = null; T.chiesta = chiaveStima(); manda('stima', { id: T.id, valori: T.v, chiave: T.chiesta }); }, 220);
}
function arrivaStima(m) {
  T.chiesta = null;
  if (T.stime.size > 60) T.stime.clear();
  T.stime.set(m.chiave, m.schede || null);
  if (S) disegnaTweak();
}

// ---------- comandi ----------
function muovi(k, v) {
  if (v == null || !T.v) return;
  T.v[k] = v; T.errore = '';
  clearTimeout(T.attesa); T.attesa = null;
  disegnaTweak();
}
function spiega(k) {
  const t = modelloT().tweak, giu = k === 'scrive' || k === 'legge';
  T.aperta = T.aperta === k ? null : k;
  for (const p of document.querySelectorAll('#scheda-tweak [data-spiega]')) {
    const si = giu && p.id === 't-spiega' ? !!T.aperta : p.dataset.spiega === T.aperta;
    p.hidden = !si; if (si) p.innerHTML = SPIEGA[T.aperta](t);
  }
  for (const b of document.querySelectorAll('#scheda-tweak .perche')) b.setAttribute('aria-expanded', b.dataset.perche === T.aperta);
  const p = document.querySelector('#t-valori [data-spiega="' + T.aperta + '"]');
  if (p) p.scrollIntoView({ block: 'nearest' });
}
function provaT() {
  if (S.prova && S.prova.fase) return manda('interrompi');
  const id = T.id, valori = Object.assign({}, T.v), altro = S.modello && S.modello.id !== id;
  const fai = () => memoriaBasta(id, () => { T.errore = ''; manda('prova', { id, valori }); });
  if (alLavoro()) return chiediAlLavoro('Se provi adesso, la risposta in corso si perde.', 'Prova lo stesso', altro ? 'Per la prova tolgo ' + S.modello.nome + ' e carico ' + modelloT().nome + '.' : 'Adesso puoi fare la prova senza perdere niente.', altro ? 'Cambia e prova' : 'Avvia la prova', fai);
  if (altro) return chiedi('Ora è caricato ' + S.modello.nome, 'Per la prova lo tolgo e carico ' + modelloT().nome + '.', 'Cambia e prova', fai);
  fai();
}

document.addEventListener('input', (e) => { if (e.target.type === 'range') muovi(e.target.dataset.k, scala(e.target.dataset.k, modelloT().tweak)[+e.target.value]); });
document.addEventListener('change', (e) => {
  if (e.target.id === 't-modello') { T.id = e.target.value; T.v = null; T.errore = ''; T.aperta = null; $('#t-spiega').hidden = true; disegnaTweak(); }
  else if (e.target.classList.contains('valore')) { const k = e.target.dataset.k, t = modelloT().tweak; muovi(k, capisci(k, t, e.target.value)); e.target.value = tr(dillo(k, t, T.v[k])); }
});
document.addEventListener('focusin', (e) => { if (e.target.classList.contains('valore')) e.target.select(); });
document.addEventListener('keydown', (e) => { if (e.key === 'Enter' && e.target.classList.contains('valore')) e.target.blur(); });
document.addEventListener('click', (e) => {
  const b = e.target.closest('#scheda-tweak button'); if (!b) return;
  if (!modelloT()) return;
  if (b.dataset.perche) return spiega(b.dataset.perche);
  if (b.dataset.kv) return muovi('kv', b.dataset.kv);
  if (b.id === 't-prova') return provaT();
  const t = modelloT().tweak;
  if (b.dataset.prova) { const v = t.prove[+b.dataset.prova].valori; T.v = Object.assign({}, t.ora); for (const k of visibili(t)) if (v[k] != null) T.v[k] = v[k]; T.errore = ''; disegnaTweak(); }
  if (b.dataset.az === 't-iniziali') { T.v = Object.assign({}, t.iniziali); T.errore = ''; disegnaTweak(); }
});
setInterval(() => { if (visibile && scheda === 'tweak' && S && S.prova && S.prova.fase) disegnaTweak(); }, 1000);
