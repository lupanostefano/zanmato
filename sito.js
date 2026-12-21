/* Zanmato, il sito: lingua, tema, video, scorrimento. Niente cookie, niente memoria, niente chiamate ad altri siti. */
(function () {
  'use strict';

  /* ---- Interruttori del sito: un solo posto per cambiarli ---- */
  // Novità della 1.2.0: accese dal 21/12/2026, quando la 1.2.0 è uscita sullo Store.
  const MOSTRA_NOVITA_1_2_0 = true;
  // Il video, uno per lingua, con la sua copertina.
  // Tre copie: 4K in AV1 per gli schermi fitti, 1080p in AV1 per gli altri, 1080p in H.264 per chi non legge AV1. Ne scarica una sola.
  // Per togliere il video e vedere il segnaposto: VIDEO = null
  const VIDEO = { it: ['video/zanmato-it', 'video/zanmato-it.jpg'], en: ['video/zanmato-en', 'video/zanmato-en.jpg'] };

  const html = document.documentElement, $ = (s) => document.querySelector(s), tutti = (s) => document.querySelectorAll(s);
  const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;
  if (!MOSTRA_NOVITA_1_2_0) tutti('[data-novita]').forEach((e) => e.remove());

  /* ---- lingua: dal browser, oppure ?lang=en; si cambia con il pulsante ---- */
  const TESTI = {
    it: { titolo: 'Zanmato: l\u2019IA sul tuo PC', altra: ['English', 'EN'], dire: 'Switch to English', chiaro: 'Chiaro', scuro: 'Scuro', aChiaro: 'Passa al tema chiaro', aScuro: 'Passa al tema scuro', pausa: 'Pausa', riprendi: 'Riproduci', audio: 'Attiva l\u2019audio', zitto: 'Togli l\u2019audio', prova: 'Prova l\u2019interruttore' },
    en: { titolo: 'Zanmato: local AI on your PC', altra: ['Italiano', 'IT'], dire: 'Passa all\u2019italiano', chiaro: 'Light', scuro: 'Dark', aChiaro: 'Switch to light theme', aScuro: 'Switch to dark theme', pausa: 'Pause', riprendi: 'Play', audio: 'Sound on', zitto: 'Sound off', prova: 'Try the switch' },
  };
  const bLingua = $('#lingua'), bTema = $('#tema'), bFilm = $('#film-tasto'), bAudio = $('#film-audio');
  let film = null;
  const T = () => TESTI[html.lang];
  function scrivi() {
    const t = T(), chiaro = html.dataset.tema === 'chiaro';
    document.title = t.titolo;
    bLingua.querySelector('.lungo').textContent = t.altra[0]; bLingua.querySelector('.corto').textContent = t.altra[1]; bLingua.setAttribute('aria-label', t.dire);
    bTema.textContent = chiaro ? t.scuro : t.chiaro; bTema.setAttribute('aria-label', chiaro ? t.aScuro : t.aChiaro);
    $('#prova').setAttribute('aria-label', t.prova);
    if (film) { bFilm.textContent = film.paused ? t.riprendi : t.pausa; bAudio.textContent = film.muted ? t.audio : t.zitto; }
  }
  function lingua(l) { html.lang = l; scrivi(); mettiFilm(); }
  bLingua.onclick = () => lingua(html.lang === 'it' ? 'en' : 'it');
  bTema.onclick = () => { html.dataset.tema = html.dataset.tema === 'chiaro' ? 'scuro' : 'chiaro'; scrivi(); document.dispatchEvent(new Event('zanmato-tema')); };

  /* ---- il video: parte da solo, muto, quando è sullo schermo; si ferma quando esce. L'audio si accende solo con il suo pulsante. Con «riduci animazioni» non parte da solo ---- */
  let fermatoDaMe = false, inVista = false, copia = '.mp4';
  /* quale copia: 4K solo se lo schermo mostra più di 1920 punti veri e il dispositivo lo regge senza fatica */
  async function scegliCopia() {
    const sa = async (codec, width, height, bitrate) => { try { const r = await navigator.mediaCapabilities.decodingInfo({ type: 'file', video: { contentType: 'video/mp4; codecs="' + codec + '"', width, height, bitrate, framerate: 30 } }); return r.supported && r.smooth && (width <= 1920 || r.powerEfficient); } catch { return false; } };
    const punti = $('#film').offsetWidth * devicePixelRatio, poco = navigator.connection && (navigator.connection.saveData || /2g|3g/.test(navigator.connection.effectiveType || ''));
    if (!poco && punti > 2000 && await sa('av01.0.12M.10', 3840, 2160, 9e6)) return '-4k.mp4';
    return await sa('av01.0.08M.10', 1920, 1080, 4e6) ? '-av1.mp4' : '.mp4';
  }
  function mettiFilm() {
    if (!VIDEO) return;
    const [nome, copertina] = VIDEO[html.lang], file = nome + copia;
    if (!film) {
      film = document.createElement('video');
      film.muted = true; film.loop = true; film.playsInline = true; film.preload = 'metadata'; film.setAttribute('aria-label', 'Zanmato');
      film.onerror = () => { film.remove(); film = null; bFilm.hidden = bAudio.hidden = true; $('.film-vuoto').hidden = false; };   // se il file manca resta il segnaposto
      film.onplay = film.onpause = scrivi;
      $('.film-vuoto').hidden = true; $('#film-quadro').append(film); bFilm.hidden = bAudio.hidden = false;
      bAudio.onclick = () => { film.muted = !film.muted; scrivi(); };
      bFilm.onclick = () => { if (film.paused) { fermatoDaMe = false; film.play(); } else { fermatoDaMe = true; film.pause(); } };
      new IntersectionObserver((v) => { inVista = v[0].isIntersecting; if (!film) return; if (inVista && !fermatoDaMe && !calmo) film.play().catch(() => 0); else film.pause(); }, { threshold: .35 }).observe($('#film-quadro'));
    }
    if (!film.src.endsWith(file)) { film.poster = copertina; film.src = file; if (inVista && !fermatoDaMe && !calmo) film.play().catch(() => 0); }
    scrivi();
  }

  const voluta = new URLSearchParams(location.search).get('lang');
  const avvia = () => lingua(['it', 'en'].includes(voluta) ? voluta : (navigator.language || 'it').toLowerCase().startsWith('it') ? 'it' : 'en');
  const filmDopo = mettiFilm; mettiFilm = () => {}; avvia(); mettiFilm = filmDopo; scegliCopia().then((x) => { copia = x; mettiFilm(); });     // i testi subito, il video appena si sa quale copia serve

  /* ---- le sezioni compaiono una volta sola, quando arrivano nello schermo ---- */
  if (!calmo && 'IntersectionObserver' in window) {
    const o = new IntersectionObserver((v) => v.forEach((e) => { if (e.isIntersecting) { e.target.classList.add('visto'); o.unobserve(e.target); } }), { threshold: .12, rootMargin: '0px 0px -6% 0px' });
    tutti('.capo, .numeri > div, .griglia > div, .tre > .foto, .due > *, .dati, .schede, .corpo, .chiusa > *, .film figcaption').forEach((e) => {
      if (e.closest('.entra')) return;
      const fratelli = [...e.parentElement.children].filter((x) => getComputedStyle(x).display !== 'none');
      e.style.setProperty('--n', Math.max(0, fratelli.indexOf(e)) % 6); e.classList.add('entra'); o.observe(e);
    });
  }

  /* ---- scorrimento: la barra si riempie, l'apertura si ritira, il video si allarga ---- */
  const testa = $('#testa'), apre = $('#apre'), avanza = $('#avanza'), quadro = $('#film'), voci = [...tutti('.voci a')];
  const sezioni = voci.map((a) => $(a.getAttribute('href')));
  let chiesto = false;
  function scorri() {
    chiesto = false;
    const y = scrollY, alto = innerHeight, tutto = document.documentElement.scrollHeight - alto;
    testa.classList.toggle('giu', y > 24);
    avanza.style.setProperty('--q', tutto > 0 ? Math.min(1, y / tutto).toFixed(4) : 0);
    if (!calmo) {
      apre.style.setProperty('--p', Math.min(1, y / (apre.offsetHeight * .8)).toFixed(3));
      const r = quadro.getBoundingClientRect(), q = Math.max(0, Math.min(1, (alto - r.top) / (alto * .75)));
      quadro.style.setProperty('--s', (.86 + .14 * (1 - Math.pow(1 - q, 3))).toFixed(4));
    }
    let ora = -1; sezioni.forEach((s, i) => { if (s && s.getBoundingClientRect().top < alto * .4) ora = i; });
    voci.forEach((a, i) => a.setAttribute('aria-current', String(i === ora)));
  }
  addEventListener('scroll', () => { if (!chiesto) { chiesto = true; requestAnimationFrame(scorri); } }, { passive: true });
  addEventListener('resize', scorri);
  scorri();
})();
