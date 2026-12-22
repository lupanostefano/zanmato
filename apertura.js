/* Le tre luci del sito: l'apertura, i colori dei modelli, la chiusa. L'anello è in anello.js.
   Apertura: buio, l'interruttore scatta, l'ambra gira, poi il taglio passa e la luce corre nei due versi. Una volta sola; dopo, l'interruttore è di chi guarda. */
(function () {
  'use strict';
  const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches, html = document.documentElement, $ = (s) => document.querySelector(s), chiaro = () => html.dataset.tema === 'chiaro';
  /* la luce di Zanmato: scuro e chiaro */
  const ZANMATO = [['#68d6ff', '#7e86ff', '#d680ff', '#ff8abe'], ['#0f6fa8', '#5a46c9', '#8a2fb8', '#b32c80']];
  /* i modelli consigliati, con i due colori che l'app dà a ciascuno: scuro e chiaro */
  const MODELLI = [
    ['Qwen3.8 27B', 'Qwen3.8-27B', ['#e3ecf4', '#7fa8d8'], ['#3c5068', '#2c5cb8']],
    ['Gemma 4 12B', 'gemma-4-12B', ['#d9ee6b', '#4fe0a8'], ['#5b6d00', '#0b7a50']],
    ['Qwen3-VL 8B', 'Qwen3-VL-8B', ['#6fd0ff', '#8a86ff'], ['#0f6fa8', '#5a46c9']],
    ['Qwen3-VL 4B', 'Qwen3-VL-4B', ['#5fe8d8', '#8df59a'], ['#0a7479', '#2f7a28']],
  ];
  const tingi = (due) => { html.style.setProperty('--t1', due[0]); html.style.setProperty('--t2', due[1]); };
  const casa = () => tingi(chiaro() ? ['#0f6fa8', '#7a3cc0'] : ['#6fd0ff', '#b07cff']); casa();

  /* ---- apertura ---- */
  const apre = $('#apre'), leva = $('#prova'), grande = anelloZanmato($('#anello'), { nome: 'Zanmato', colori: ZANMATO[+chiaro()] });
  let attesa = 0;
  function spegni() { clearTimeout(attesa); leva.classList.remove('attesa'); leva.setAttribute('aria-checked', 'false'); apre.classList.remove('accesa', 'taglia'); grande.stato('spento'); }
  function illumina() { leva.classList.remove('attesa'); leva.setAttribute('aria-checked', 'true'); apre.classList.add('accesa'); grande.stato('acceso'); }
  function accendi(ms) {
    clearTimeout(attesa); leva.classList.add('attesa'); grande.stato('cambia');
    attesa = setTimeout(() => { apre.classList.remove('taglia'); void apre.offsetWidth; apre.classList.add('taglia'); attesa = setTimeout(illumina, 330); }, ms);
  }
  leva.onclick = () => { if (leva.classList.contains('attesa')) return; if (leva.getAttribute('aria-checked') === 'true') spegni(); else if (calmo) illumina(); else accendi(700); };
  if (calmo) illumina(); else setTimeout(() => { if (leva.getAttribute('aria-checked') !== 'true') accendi(1100); }, 1500);

  /* ---- ogni modello ha la sua luce ---- */
  const scena = $('#luce'); let quale = 0, giro = 0, anelloLuce = null;
  if (scena) {
    const scelte = $('#scelte'), nome = $('#luce-nome'), tinte = (m) => m[2 + chiaro()];
    anelloLuce = anelloZanmato($('#anello-luce'), { nome: MODELLI[0][1], colori: tinte(MODELLI[0]) });
    const mostra = (i) => { quale = i; const m = MODELLI[i]; nome.textContent = m[0]; anelloLuce.stato('acceso'); anelloLuce.cambia({ nome: m[1], colori: tinte(m), dalTaglio: true }); tingi(tinte(m)); [...scelte.children].forEach((b, k) => b.setAttribute('aria-pressed', String(k === i))); };
    MODELLI.forEach((m, i) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'tasto'; b.textContent = m[0]; b.style.setProperty('--c1', m[2][0]); b.style.setProperty('--c2', m[2][1]); b.setAttribute('aria-pressed', 'false'); b.onclick = () => { clearInterval(giro); giro = -1; mostra(i); }; scelte.append(b); });
    new IntersectionObserver((v) => {
      if (v[0].isIntersecting) { mostra(quale); if (giro !== -1 && !calmo) { clearInterval(giro); giro = setInterval(() => mostra((quale + 1) % MODELLI.length), 3800); } }
      else { if (giro !== -1) { clearInterval(giro); giro = 0; } casa(); }
    }, { threshold: .35 }).observe(scena);
    document.addEventListener('zanmato-tema', () => { anelloLuce.cambia({ colori: tinte(MODELLI[quale]) }); });
  }

  /* ---- la chiusa: si accende quando ci arrivi ---- */
  const chiusa = anelloZanmato($('#anello-chiusa'), { nome: 'Zanmato', colori: ZANMATO[+chiaro()] });
  if (calmo) chiusa.stato('acceso'); else new IntersectionObserver((v, o) => { if (v[0].isIntersecting) { o.disconnect(); setTimeout(() => chiusa.stato('acceso'), 250); } }, { threshold: .4 }).observe($('#chiusa'));
  document.addEventListener('zanmato-tema', () => { casa(); grande.cambia({ colori: ZANMATO[+chiaro()] }); chiusa.cambia({ colori: ZANMATO[+chiaro()] }); });
})();
