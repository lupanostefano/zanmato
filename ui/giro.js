'use strict';
/* Il giro guidato del primo avvio. Niente diapositive: la pagina vera si spegne tutta tranne il pezzo di cui si parla, che resta al suo posto
   con i suoi dati. L'anello fa da avanzamento: prende la forma del nome della scheda video e cresce di una parte a ogni passo.
   Il programma ricorda una parola sola: '' = mai visto, 'visto' = giro mostrato, aspetto il primo modello, 'fatto' = non compare più da solo. */

const G = { passo: -1, tappe: [], da: null, deciso: null, cambio: 0, inizio: 0, partenza: 0, arrivo: 0, apre: 0 };
const inGiro = () => G.passo >= 0;
const ricordato = () => (G.deciso === null ? S.giro : G.deciso);
function ricorda(v) { G.deciso = v; manda('giro', { v }); }

// ---------- il PC, con i suoi dati veri ----------
const schedeVere = () => (S.aggiungi && S.aggiungi.scheda ? S.schede || [] : []);     // 0 = solo la grafica del processore
const nomeGiro = () => (schedeVere()[0] || { nome: 'Zanmato' }).nome;
function benvenuto() {
  const s = schedeVere(), una = (n) => (/^[aeiou]/i.test(n) ? 'un’' : 'una ') + n;
  const grande = Math.max(0, ...s.map((x) => x.totale));
  const vale = !s.length ? 'L’IA userà il processore: funziona, ma risponde più piano. Conviene partire da un modello piccolo.'
    : grande < 6 ? 'Basta per un modello piccolo, che risponde in fretta.'
    : grande < 12 ? 'Basta per un modello che scrive, traduce e guarda le immagini.'
    : grande < 20 ? 'Ci sta un modello capace, che scrive, ragiona e guarda le immagini.'
    : 'C’è posto anche per i modelli grandi, quelli più capaci.';
  return {
    titolo: !s.length ? 'Questo PC non ha una scheda video dedicata' : s.length === 1 ? 'Hai ' + una(s[0].nome) + ' con ' + num(s[0].totale) + ' GB' : 'Hai ' + num(s.length) + ' schede video, ' + num(s.reduce((t, x) => t + x.totale, 0)) + ' GB in tutto',
    testo: '<p class="nota-g">Questo è Zanmato</p>', sotto: (s.length > 1 ? '<p translate="no">' + s.map((x) => esc(x.nome) + ', ' + num(x.totale) + ' GB').join(' · ') + '</p>' : '') +
      '<p>' + vale + '</p><p>L’IA gira qui dentro. Niente account, e le conversazioni restano su questo PC.</p>',
  };
}

// ---------- apertura: l'impronta della scheda si disegna, i GB salgono con lei, poi l'anello si svuota e diventa l'avanzamento ----------
const APRE = { da: 250, disegna: 1250, svuota: 2050, dura: 750 };   // millesimi; i tempi del testo sono in stile.css, «si-accende»
function accendiGiro() {
  if (calmo || pannello.classList.contains('giro-stretto')) return;
  const s = schedeVere(), nomi = [...new Set(s.map((x) => x.nome))].map((n) => { const q = s.filter((x) => x.nome === n).length; return (q > 1 ? q + ' × ' : '') + n; });
  G.gb = s.length ? s.reduce((t, x) => t + x.totale, 0) : S.ram.totale; G.sotto = s.length > 1 ? 'GB in tutto' : s.length ? 'GB' : 'GB di RAM';
  html($('#giro-nome'), (nomi.length ? nomi : ['Questo PC']).map((n) => '<span' + (s.length ? ' translate="no"' : '') + '>' + esc(n) + '</span>').join(''));
  $('#giro-nome').classList.toggle('tanti', nomi.length > 2);
  G.apre = performance.now(); lung.fill(0); luce.fill(0); $('#giro').classList.add('si-accende');
}
function fineApertura() { G.apre = 0; $('#giro').classList.remove('si-accende'); disegnaCentro(); }
/// A che punto è l'apertura: le tacche accese vanno da «vuoto» a «pieno». null = finita o mai cominciata.
function apertura() {
  if (!G.apre) return null;
  const t = performance.now() - G.apre, a = Math.min(1, Math.max(0, (t - APRE.da) / APRE.disegna)), b = Math.min(1, Math.max(0, (t - APRE.svuota) / APRE.dura));
  if (b === 1) { fineApertura(); return null; }
  return { pieno: a < 0.5 ? 2 * a * a : 1 - 2 * (1 - a) * (1 - a), vuoto: b * b * (3 - 2 * b) };
}
function finale() {
  const s = schedeVere(), m = S.modello, pronto = m && m.stato === 'pronto', vuoto = !S.modelli.length;
  const poi = vuoto ? (trovati() ? 'Manca solo il modello. Ne ho trovati ' + num(trovati()) + ' già su questo PC.' : 'Manca solo il modello: te ne consiglio uno adatto al tuo PC.')
    : pronto ? esc(m.nome) + ' è acceso e ti aspetta.' : S.stato === 'spento' && S.avvioNome ? 'Premendo ON si carica ' + esc(S.avvioNome) + '.' : 'Manca solo il modello da usare.';
  return {
    titolo: s.length ? 'Questa è l’impronta del tuo PC' : 'Questa è un’impronta',
    sotto: '<p>' + (s.length ? 'La forma nasce dal nome della scheda, ' + esc(s[0].nome) + '. Ogni modello che accendi avrà la sua.' : 'La forma nasce da un nome. Ogni modello che accendi avrà la sua.') + '</p><p>' + poi + '</p>',
    si: vuoto ? 'Scegli il primo modello' : pronto ? 'Apri la chat' : S.stato === 'spento' && S.avvioNome ? 'Accendi' : 'Scegli un modello',
    fai: vuoto ? comincia : pronto ? () => manda('chat') : S.stato === 'spento' && S.avvioNome ? () => accendi() : () => vai('modelli'),
  };
}

// ---------- le tappe ----------
const primaVoce = () => {
  const scelta = $('#hf-consigli .scelto');
  return !$('#hf').hidden && scelta ? scelta.closest('.voce') : $('#elenco-locale .voce') || $('#hf-viste');
};
const conManopole = () => !!(S.modelli.length && $('#t-valori .manopola'));
const TAPPE = [
  { pieno: true, scheda: 'riassunto', dove: () => $('#impronta'), dice: () => Object.assign(benvenuto(), { si: 'Fai il giro, un minuto' }) },
  { scheda: 'riassunto', filo: true, dove: () => $('#testa'), dice: () => ({ titolo: 'Che cosa sta facendo', sotto: '<p>La parola grande è lo stato. L’anello si muove quando il modello lavora e dice quanto è piena la memoria della chat. Adesso segna a che punto è il giro.</p>' }) },
  { scheda: 'riassunto', dove: () => $('#interruttore'), dice: () => ({ titolo: 'Un solo interruttore', sotto: '<p>ON carica il modello nella memoria. OFF la libera tutta, per i giochi e gli altri programmi.</p>' }) },
  { scheda: 'riassunto', dove: () => $('#memoria'), dice: () => ({ titolo: 'La memoria, dal vivo', sotto: '<p>In chiaro quello che usa l’IA, in grigio quello che usano gli altri programmi. Se è quasi piena, chiudi qualcosa o scegli un modello più piccolo.</p>' }) },
  { scheda: 'modelli', filo: true, prima: () => vistaHF(!S.modelli.length && !!(S.aggiungi.catalogo || []).length), dove: primaVoce, dice: () => ({ titolo: 'Il modello è l’IA che ti risponde',
    sotto: '<p>' + (S.modelli.length ? 'È un file sul tuo disco. Sotto al nome c’è quanto pesa: più è grande, più memoria gli serve.' : 'Si scarica una volta sola. «Consigliato» vuol dire scelto per la memoria di questo PC.') + '</p>' }) },
  { scheda: 'tweak', filo: true, dove: () => (conManopole() ? $('#t-valori .manopola') : $('#giro-esempio')), esempio: () => !conManopole(),
    dice: () => ({ titolo: 'Muovi, misuri, vedi', sotto: '<p>In Tweak cambi un valore e premi Misura. Un numero grande ti dice quanto è cambiata la velocità, sul tuo PC.</p>' }) },
  { scheda: 'opzioni', filo: true, dove: () => $('nav'), dice: () => ({ titolo: 'Il resto è quaggiù', sotto: '<p>' + ($('nav [data-scheda="harness"]').hidden ? '' : 'Harness decide che cosa può fare il modello nei programmi che lo usano, come OpenCode o Claude Code. ') + 'Registro racconta che cosa è successo. In Opzioni ci sono i comandi a voce, la lingua e questo giro.</p>' }) },
  { pieno: true, scheda: 'riassunto', dove: () => $('#impronta'), dice: finale },
];
// una volta sola, quando il primo modello è pronto: il momento in cui si capisce che funziona
const PRIMO = [{ scheda: 'riassunto', filo: true, dove: () => $('#testa'), proprio: true, dice: () => ({ titolo: 'Il tuo primo modello è pronto',
  sotto: '<p>Fagli una domanda: la chat si apre nel browser, ma gira tutta su questo PC.</p>', si: 'Apri la chat', no: 'Più tardi', fai: () => manda('chat') }) }];

// ---------- quando compare ----------
function forseGiro() {
  if (S && inGiro()) return seguiGiro();
  if (!S || !visibile || !$('#domanda').hidden) return;
  const r = ricordato(), m = S.modello;
  if (r !== '') buioPrima(false);
  if (r === '') {
    if (S.modelli.length) { buioPrima(false); return ricorda('fatto'); }                 // qualcuno che lo usa già: non si interrompe
    if (S.stato && S.stato !== 'spento') return buioPrima(false);                        // acceso da altri o un errore: non ci si mette sopra
    if (!S.stato || !S.ram) return buioPrima(true);                                      // i dati del PC arrivano fra un attimo
    ricorda('visto'); buioPrima(false); apriGiro(TAPPE); apri();
  } else if (r === 'visto' && S.stato === 'acceso' && m && m.stato === 'pronto' && S.attivita === 'ferma' && !(S.prova && S.prova.fase) && !S.aggiungi.impegnato && !/^(INPUT|SELECT)$/.test(document.activeElement.tagName)) {
    ricorda('fatto'); apriGiro(PRIMO);
  }
}
/// Il giro è aperto e qualcosa è cambiato: il testo resta vero. Se il primo modello non è più pronto, l'annuncio si chiude e tornerà.
function seguiGiro() {
  const m = S.modello;
  if (G.tappe === PRIMO && !(S.stato === 'acceso' && m && m.stato === 'pronto')) { ricorda('visto'); return chiudiGiro(); }
  if (!$('#giro-testo').classList.contains('cambia')) { scriviGiro(); posaGiro(); }
}
/// La pagina nasce nera e si mostra quando arrivano i dati: così non si vede mai vuota, e al primo avvio il benvenuto è la prima cosa. Dopo tre secondi si mostra comunque.
let nero = 0;
function buioPrima(si) {
  if (!si) { clearTimeout(nero); return pannello.classList.remove('buio'); }
  if (nero) return;
  pannello.classList.add('buio'); nero = setTimeout(() => pannello.classList.remove('buio'), 3000);
}
buioPrima(true);

// ---------- apertura, passi, chiusura ----------
function apriGiro(tappe) {
  G.tappe = tappe; G.da = { scheda, fuoco: document.activeElement, online: !$('#hf').hidden }; G.partenza = G.arrivo = 0; G.passo = -1;
  sfondoInerte(true); $('#giro').hidden = false; pannello.classList.add('in-giro');
  $('#giro-luce').classList.add('subito'); passa_a(0, true); void $('#giro-luce').offsetWidth; $('#giro-luce').classList.remove('subito');
  if (tappe === TAPPE) accendiGiro();
}
function passa_a(n, subito) {
  const t = G.tappe[n]; if (!t) return;
  if (G.apre) fineApertura();
  G.passo = n;
  if (scheda !== t.scheda) vai(t.scheda); if (t.prima) t.prima();
  G.partenza = fino(); G.inizio = performance.now(); G.arrivo = Math.min(1, n / (G.tappe.length - 2));
  disegnaCentro(); battito();
  // la luce parte subito, il testo si spegne e torna accanto al pezzo nuovo: non passa mai sopra a quello acceso
  const testo = $('#giro-testo');
  clearTimeout(G.cambio); testo.classList.toggle('cambia', !subito && !calmo);
  const scrivi = () => { scriviGiro(); testo.classList.remove('cambia'); posaGiro(); };
  if (subito || calmo) scrivi(); else { posaGiro(); G.cambio = setTimeout(scrivi, 200); }
}
function scriviGiro() {
  const t = G.tappe[G.passo], d = t.dice(), ultimo = G.passo === G.tappe.length - 1;
  G.fai = d.fai;
  $('#giro-testo').classList.toggle('pieno', !!t.pieno);
  $('#giro-dice').setAttribute('aria-live', G.passo ? 'polite' : 'off');   // il primo titolo lo legge già il riquadro che si apre: così si sente una volta sola
  html($('#giro-dice'), (d.testo || '') + '<h2 id="giro-titolo"' + (d.titolo.length > 34 ? ' class="lungo"' : '') + '>' + esc(d.titolo) + '</h2><div id="giro-sotto">' + d.sotto + '</div>' + (t.pieno || t.proprio ? '' : '<span class="sr">Passo ' + G.passo + ' di ' + (G.tappe.length - 2) + '</span>'));
  if ($('#giro-si').textContent !== (d.si || 'Avanti')) $('#giro-si').textContent = d.si || 'Avanti';
  $('#giro-no').hidden = G.passo === 0;
  $('#giro-basta').textContent = d.no || (ultimo ? 'Chiudi' : 'Salta');
  if (!$('#giro').contains(document.activeElement)) $('#giro-si').focus({ preventScroll: true });
}
/// Mette la luce sul pezzo e il testo accanto: sotto se ci sta, altrimenti sopra. Non copre mai né il pezzo né l'anello.
function posaGiro() {
  if (!inGiro()) return;
  const t = G.tappe[G.passo], W = pannello.clientWidth, H = pannello.clientHeight, bassa = H < 560, aria = bassa ? 4 : 8;   // bassa: schermo piccolo con Windows al 200%
  $('#giro-esempio').hidden = !(t.esempio && t.esempio());
  pannello.classList.toggle('con-esempio', !$('#giro-esempio').hidden); pannello.classList.toggle('giro-pieno', !!t.pieno);
  const e = t.dove(); if (!e) return;
  const corpo = $('main').getBoundingClientRect(), dentro = e.closest('.scheda');
  if (dentro) {                                                 // porta il pezzo in cima alla parte visibile, sotto a quello che resta fisso
    const scorre = e.closest('#t-valori') || dentro, fisso = e.closest('.voce') ? $('#hf-viste').offsetHeight + 4 : aria;
    const manca = e.getBoundingClientRect().top - corpo.top - fisso; if (Math.abs(manca) > 1) scorre.scrollTop += manca;
  }
  const r = e.getBoundingClientRect(), x = t.pieno ? 0 : 10, y = t.pieno || t.filo ? 0 : aria;
  let su = r.top - y, giu = r.bottom + y; const sx = Math.max(4, r.left - x), dx = Math.min(W - 4, r.right + x);
  if (dentro) { su = Math.max(su, corpo.top + 2); giu = Math.min(giu, corpo.bottom); }
  const testo = $('#giro-testo'), alto = testo.offsetHeight, spazio = bassa ? 8 : 12, linguette = $('nav').getBoundingClientRect().top, testa = $('#testa').getBoundingClientRect().bottom;
  let dove = giu + spazio, sopra = false;
  const stretto = !!t.pieno && giu + 20 + alto > H - 8; pannello.classList.toggle('giro-stretto', stretto);      // non ci stanno tutti e due: il testo prende il posto dell'anello
  if (t.pieno) dove = stretto ? Math.max(8, (H - alto) / 2) : giu + 20;
  else if (dove + alto > linguette - 8) {
    if (su - spazio - alto >= testa + 8) { dove = su - spazio - alto; sopra = true; }
    else if (dove + alto > H - 8) { dove = H - 8 - alto; giu = Math.max(su + 24, dove - spazio); }   // finestra bassa: del pezzo si vede la parte alta
  }
  const luce = $('#giro-luce').style;
  luce.left = sx + 'px'; luce.top = su + 'px'; luce.width = dx - sx + 'px'; luce.height = giu - su + 'px';
  $('#giro-luce').classList.toggle('pieno', !!t.pieno);
  if (!testo.classList.contains('cambia')) { testo.style.top = dove + 'px'; testo.classList.toggle('sopra', sopra); }
}
function chiudiGiro() {
  if (!inGiro()) return;
  clearTimeout(G.cambio); const { scheda: era, fuoco, online } = G.da;
  G.passo = -1; if (G.apre) fineApertura(); $('#giro').hidden = true; pannello.classList.remove('in-giro', 'con-esempio', 'giro-pieno', 'giro-stretto'); sfondoInerte(false);
  if (!$('#hf').hidden !== online) vistaHF(online);
  vai(era); battito();
  if (fuoco && document.contains(fuoco) && fuoco !== document.body) fuoco.focus();
}
function avantiGiro() {
  if (G.passo > 0 && performance.now() - G.inizio < 300) return;      // il secondo colpo di un doppio clic: il pulsante ha ancora la scritta di prima
  if (G.passo < G.tappe.length - 1) return passa_a(G.passo + 1);
  const f = G.fai; chiudiGiro(); if (f) f();
}
const indietroGiro = () => { if (G.passo > 0) passa_a(G.passo - 1); };

$('#giro-si').onclick = avantiGiro; $('#giro-no').onclick = indietroGiro; $('#giro-basta').onclick = chiudiGiro;
addEventListener('resize', posaGiro);
document.addEventListener('keydown', (e) => {
  if (!inGiro() || e.altKey || e.ctrlKey || e.metaKey) return;
  if (e.key === 'ArrowRight' && G.passo < G.tappe.length - 1 || e.key === 'Enter' && !$('#giro').contains(document.activeElement)) { e.preventDefault(); avantiGiro(); }   // la freccia non accende e non apre niente: per l'ultimo pulsante serve Invio
  else if (e.key === 'ArrowLeft') { e.preventDefault(); indietroGiro(); }
});

// ---------- anello: quante tacche sono piene adesso, da 0 a 1 ----------
function fino() {
  const x = calmo ? 1 : Math.min(1, (performance.now() - G.inizio) / 500), c = 1 - Math.pow(1 - x, 3);
  return G.partenza + (G.arrivo - G.partenza) * c;
}
const anelloGiro = () => inGiro() && !G.tappe[G.passo].proprio;
