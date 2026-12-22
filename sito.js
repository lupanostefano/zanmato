/* Zanmato, il sito: lingua, tema, video, scorrimento. Niente cookie, niente memoria, niente chiamate ad altri siti. */
(function () {
  'use strict';

  /* ---- Interruttori del sito: un solo posto per cambiarli ---- */
  // Novità della 1.3.0: accese in questa bozza. Se il sito va online prima che la 1.3.0 sia sullo Store, qui si mette false.
  const MOSTRA_NOVITA_1_3_0 = true;
  // Il video, uno per lingua, con la sua copertina.
  // Tre copie: 4K in AV1 per gli schermi fitti, 1080p in AV1 per gli altri, 1080p in H.264 per chi non legge AV1. Ne scarica una sola.
  // Per togliere il video e vedere il segnaposto: VIDEO = null
  const VIDEO = { it: ['video/zanmato-it', 'video/zanmato-it.jpg'], en: ['video/zanmato-en', 'video/zanmato-en.jpg'] };

  const html = document.documentElement, $ = (s) => document.querySelector(s), tutti = (s) => document.querySelectorAll(s);
  const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;
  if (!MOSTRA_NOVITA_1_3_0) tutti('[data-novita]').forEach((e) => e.remove());

  /* ---- lingua: ogni lingua ha la sua pagina (/ e /en/), così i motori di ricerca le trovano entrambe. Si cambia con il pulsante; chi ha il browser in un'altra lingua lo vede scritto per intero. I vecchi link con ?lang= portano alla pagina giusta ---- */
  const TESTI = {
    it: { aChiaro: 'Passa al tema chiaro', aScuro: 'Passa al tema scuro', pausa: 'Pausa', riprendi: 'Riproduci', audio: 'Attiva l\u2019audio', zitto: 'Togli l\u2019audio', prova: 'Prova l\u2019interruttore' },
    en: { aChiaro: 'Switch to light theme', aScuro: 'Switch to dark theme', pausa: 'Pause', riprendi: 'Play', audio: 'Sound on', zitto: 'Sound off', prova: 'Try the switch' },
  };
  const bLingua = $('#lingua'), bTema = $('#tema'), bFilm = $('#film-tasto'), bAudio = $('#film-audio');
  let film = null;
  const T = () => TESTI[html.lang], voluta = new URLSearchParams(location.search).get('lang');
  if (['it', 'en'].includes(voluta) && voluta !== html.lang) { location.replace(bLingua.href + location.hash); return; }
  if (html.lang === 'it' && !(navigator.language || 'it').toLowerCase().startsWith('it')) { bLingua.textContent = 'English'; bLingua.classList.add('larga'); }
  function scrivi() {
    const t = T(), chiaro = html.dataset.tema === 'chiaro';
    bTema.setAttribute('aria-label', chiaro ? t.aScuro : t.aChiaro); bTema.title = chiaro ? t.aScuro : t.aChiaro;
    $('#prova').setAttribute('aria-label', t.prova);
    if (film) { bFilm.textContent = film.paused ? t.riprendi : t.pausa; $('#film-audio span').textContent = film.muted ? t.audio : t.zitto; bAudio.classList.toggle('muto', film.muted); }
  }
  /* le schermate dell'app seguono il tema del sito: ogni foto ha la sua copia chiara, con «-chiaro» nel nome */
  function fotoDelTema() { const chiaro = html.dataset.tema === 'chiaro'; tutti('img[data-chiaro]').forEach((i) => { const src = i.getAttribute('src').replace(/(-chiaro)?\.webp$/, (chiaro ? '-chiaro' : '') + '.webp'); if (src !== i.getAttribute('src')) i.setAttribute('src', src); }); }
  const cambiaTema = () => { html.dataset.tema = html.dataset.tema === 'chiaro' ? 'scuro' : 'chiaro'; fotoDelTema(); scrivi(); document.dispatchEvent(new Event('zanmato-tema')); };
  bTema.onclick = () => { if (document.startViewTransition && !calmo) document.startViewTransition(cambiaTema); else cambiaTema(); };
  fotoDelTema();

  /* ---- il video: parte da solo, con l'audio, quando arriva a metà schermo; si ferma quando esce o si cambia scheda. I browser tengono muta una pagina finché non la si tocca: in quel caso parte muto, e l'audio si accende al primo clic o tocco ovunque. Il tasto sul video lo spegne, e resta spento. Con «riduci animazioni» non parte da solo ---- */
  let fermatoDaMe = false, inVista = false, copia = '.mp4', conAudio = true;
  const vaDaSolo = () => film && inVista && !document.hidden && !fermatoDaMe;
  /* prova con l'audio; se il browser dice di no, riparte muto */
  function parti() {
    if (!film) return; const f = film; f.muted = !conAudio; scrivi();
    f.play().catch((e) => { if (e.name !== 'NotAllowedError' || f.muted) return; f.muted = true; scrivi(); f.play().catch(() => 0); });
  }
  const primoTocco = (e) => { if (!conAudio || !film || !film.muted || film.paused || !vaDaSolo() || e.target.closest?.('#film-audio, #film-tasto')) return; parti(); };
  ['click', 'touchend', 'keydown'].forEach((n) => addEventListener(n, primoTocco, { passive: true }));
  document.addEventListener('visibilitychange', () => { if (!film) return; if (document.hidden) film.pause(); else if (vaDaSolo() && !calmo) parti(); });
  /* quale copia: 4K solo se lo schermo mostra più di 1920 punti veri e il dispositivo lo regge senza fatica */
  async function scegliCopia() {
    const sa = async (codec, width, height, bitrate) => { try { const r = await navigator.mediaCapabilities.decodingInfo({ type: 'file', video: { contentType: 'video/mp4; codecs="' + codec + '"', width, height, bitrate, framerate: 30 } }); return r.supported && r.smooth && (width <= 1920 || r.powerEfficient); } catch { return false; } };
    const punti = $('#film').offsetWidth * devicePixelRatio, poco = navigator.connection && (navigator.connection.saveData || /2g|3g/.test(navigator.connection.effectiveType || ''));
    if (!poco && punti > 2000 && await sa('av01.0.12M.10', 3840, 2160, 9e6)) return '-4k.mp4';
    return await sa('av01.0.08M.10', 1920, 1080, 4e6) ? '-av1.mp4' : '.mp4';
  }
  function mettiFilm() {
    if (!VIDEO) return;
    const [nome, copertina] = VIDEO[html.lang].map((x) => (html.lang === 'it' ? '' : '../') + x), file = nome + copia;
    if (!film) {
      film = document.createElement('video');
      film.muted = true; film.loop = true; film.playsInline = true; film.preload = 'metadata'; film.setAttribute('aria-label', 'Zanmato');
      film.onerror = () => { film.remove(); film = null; bFilm.hidden = bAudio.hidden = true; $('.film-vuoto').hidden = false; };   // se il file manca resta il segnaposto
      film.onplay = film.onpause = film.onvolumechange = scrivi;
      $('.film-vuoto').hidden = true; $('#film-quadro').prepend(film); bFilm.hidden = bAudio.hidden = false;
      bAudio.onclick = () => { conAudio = film.muted; if (conAudio && film.paused) { fermatoDaMe = false; parti(); } else film.muted = !conAudio; scrivi(); };
      bFilm.onclick = () => { if (film.paused) { fermatoDaMe = false; parti(); } else { fermatoDaMe = true; film.pause(); } };
      new IntersectionObserver((v) => { const quanto = v.at(-1).intersectionRatio, prima = inVista; inVista = quanto >= (prima ? .35 : .55); if (!film || inVista === prima) return; if (vaDaSolo() && !calmo) parti(); else if (!inVista) film.pause(); }, { threshold: [0, .35, .55] }).observe($('#film-quadro'));
    }
    if (film.getAttribute('src') !== file) { film.poster = copertina; film.src = file; if (vaDaSolo() && !calmo) parti(); }
    scrivi();
  }

  scrivi(); scegliCopia().then((x) => { copia = x; mettiFilm(); });     // i testi subito, il video appena si sa quale copia serve

  /* ---- le scene compaiono una volta sola, quando arrivano nello schermo ---- */
  if (!calmo && 'IntersectionObserver' in window) {
    const o = new IntersectionObserver((v) => v.forEach((e) => { if (e.isIntersecting) { e.target.classList.add('visto'); o.unobserve(e.target); } }), { threshold: .08, rootMargin: '0px 0px -6% 0px' });
    tutti('.numeri > div, .capo, .griglia > div, .parte figure, .due > *, .dati, .corpo > *, .scelte, .gruppo, .film figcaption').forEach((e) => {
      if (e.closest('.entra') || (e.classList.contains('due'))) return;
      e.style.setProperty('--n', [...e.parentElement.children].indexOf(e) % 3); e.classList.add('entra'); o.observe(e);
    });
  }

  /* ---- la dichiarazione si accende parola per parola, mentre scorri ---- */
  const parole = [];
  if (!calmo) tutti('.dichiara p').forEach((p) => { const w = p.textContent.split(' '); p.setAttribute('aria-label', p.textContent); p.setAttribute('role', 'text'); p.replaceChildren(...w.flatMap((x) => { const i = document.createElement('i'); i.textContent = x; i.setAttribute('aria-hidden', 'true'); return [i, ' ']; })); parole.push([p, [...p.querySelectorAll('i')]]); });

  /* ---- scorrimento: l'apertura si ritira, il video si allarga, la barra dice dove sei ---- */
  const testa = $('#testa'), apre = $('#apre'), quadro = $('#film'), voci = [...tutti('.voci a')], sezioni = voci.map((a) => $(a.getAttribute('href')));
  let chiesto = false;
  function scorri() {
    chiesto = false; const y = scrollY, alto = innerHeight;
    testa.classList.toggle('giu', y > 24);
    if (!calmo) {
      apre.style.setProperty('--p', Math.min(1, y / (apre.offsetHeight * .8)).toFixed(3));
      const r = quadro.getBoundingClientRect(), q = Math.max(0, Math.min(1, (alto - r.top) / (alto * .8))); quadro.style.setProperty('--s', (.8 + .2 * (1 - Math.pow(1 - q, 3))).toFixed(4));
      for (const [p, w] of parole) { const b = p.getBoundingClientRect(); if (!b.height || b.bottom < -200 || b.top > alto + 200) continue; const fatto = (alto * .82 - b.top) / (b.height + alto * .28) * (w.length + 3); w.forEach((e, i) => e.style.setProperty('--o', Math.max(.14, Math.min(1, fatto - i)).toFixed(2))); }
    }
    let ora = -1, vicino = -1e9; sezioni.forEach((s, i) => { const t = s.getBoundingClientRect().top; if (t < alto * .4 && t > vicino) { ora = i; vicino = t; } }); const fine = $('#requisiti').getBoundingClientRect().bottom < alto * .3;
    voci.forEach((a, i) => a.setAttribute('aria-current', String(i === ora && !fine)));
  }
  const chiedi = () => { if (!chiesto) { chiesto = true; requestAnimationFrame(scorri); } };
  addEventListener('scroll', chiedi, { passive: true }); addEventListener('resize', chiedi); document.addEventListener('zanmato-tema', chiedi);
  scorri();
})();
