/* L'apertura del sito. L'interruttore si accende da solo: prima ambra (sta cambiando), poi porcellana (acceso).
   L'anello è quello vero (impronta.js). Intorno, finché Zanmato è acceso, le sue tacche si propagano verso l'esterno:
   è il segno che sta lavorando. Con OFF tutto si ferma. Con «riduci animazioni» non si muove niente.
   La forma delle tacche usa la stessa formula di impronta.js (nasce dal nome «Zanmato»). */
(function () {
  'use strict';
  const N = 96, GIRO = Math.PI * 2;
  const apre = document.getElementById('apre'), tela = document.getElementById('campo'), c = tela.getContext('2d');
  const telaAnello = document.getElementById('anello'), prova = document.getElementById('prova'), testo = document.getElementById('anello-testo');
  const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;

  function forma(nome) {
    let h = 2166136261;
    for (const ch of nome) h = Math.imul(h ^ ch.charCodeAt(0), 16777619) >>> 0;
    const caso = () => { h = (Math.imul(h, 1664525) + 1013904223) >>> 0; return h / 4294967296; };
    const onde = [2, 3, 5, 8, 13].map((k) => ({ k, a: (0.35 + caso()) / Math.sqrt(k), f: caso() * 6.283 }));
    const v = Array.from({ length: N }, (_, i) => onde.reduce((s, o) => s + o.a * Math.sin(o.k * i / N * 6.283 + o.f), 0) + (caso() - 0.5) * 0.5);
    const min = Math.min(...v), max = Math.max(...v);
    return v.map((x) => 0.18 + 0.82 * (x - min) / (max - min));
  }
  const f = forma('Zanmato');

  /* ---- il campo di tacche ---- */
  let w = 0, h = 0, cx = 0, cy = 0, raggio = 0, lontano = 0, energia = 0, meta = 0, ambra = 0, metaAmbra = 0, tempo = 0, ultimo = 0, corre = false, inVista = true;
  let luce = [245, 241, 231], colAmbra = [229, 170, 79];
  const esa = (s, riserva) => { const m = /^#?([0-9a-f]{6})$/i.exec(s.trim()); return m ? [0, 2, 4].map((i) => parseInt(m[1].slice(i, i + 2), 16)) : riserva; };
  function colori() { const s = getComputedStyle(document.documentElement); luce = esa(s.getPropertyValue('--z-luce'), luce); colAmbra = esa(s.getPropertyValue('--z-ambra'), colAmbra); }
  function misura() {
    const d = Math.min(devicePixelRatio || 1, 2), a = apre.getBoundingClientRect(), r = telaAnello.getBoundingClientRect();
    w = a.width; h = a.height; tela.width = Math.round(w * d); tela.height = Math.round(h * d); c.setTransform(d, 0, 0, d, 0, 0);
    cx = r.left - a.left + r.width / 2; cy = r.top - a.top + r.height / 2; raggio = r.width / 2;
    lontano = Math.hypot(Math.max(cx, w - cx), Math.max(cy, h - cy));
  }
  function disegna() {
    c.clearRect(0, 0, w, h);
    if (energia < 0.004) return;
    const k = raggio / 152, passo = Math.max(22, 30 * k), col = [0, 1, 2].map((i) => Math.round(luce[i] + (colAmbra[i] - luce[i]) * ambra));
    const giri = Math.min(40, Math.ceil((lontano - raggio) / passo));
    c.lineWidth = Math.max(1.5, 2.2 * k);
    for (let j = 1; j <= giri; j++) {
      const r = raggio * 1.04 + j * passo + j * j * 0.5 * k, cala = Math.pow(1 - j / (giri + 1), 1.6);
      const onda = 0.5 + 0.5 * Math.sin(j * 1.05 - tempo * 1.9), alfa = energia * cala * (0.1 + 0.9 * onda) * 0.34;
      if (alfa < 0.012) continue;
      c.strokeStyle = 'rgba(' + col[0] + ',' + col[1] + ',' + col[2] + ',' + alfa.toFixed(3) + ')';
      c.beginPath();
      for (let i = 0; i < N; i++) {
        const a = i / N * GIRO - Math.PI / 2, x = Math.cos(a), y = Math.sin(a), l = (5 + f[(i + j * 7) % N] * 17) * k;
        c.moveTo(cx + x * r, cy + y * r); c.lineTo(cx + x * (r + l), cy + y * (r + l));
      }
      c.stroke();
    }
  }
  function quadro(ora) {
    if (!corre) return;
    if (ora - ultimo < 38) { requestAnimationFrame(quadro); return; }
    const passo = Math.min(0.1, (ora - ultimo) / 1000 || 0.04); ultimo = ora; tempo += passo;
    energia += (meta - energia) * 0.07; ambra += (metaAmbra - ambra) * 0.12;
    disegna();
    if (!inVista || (meta === 0 && energia < 0.004)) { corre = false; if (meta === 0) { energia = 0; c.clearRect(0, 0, w, h); } return; }
    requestAnimationFrame(quadro);
  }
  const via = () => { if (calmo) { energia = meta; ambra = metaAmbra; disegna(); return; } if (!corre && inVista) { corre = true; ultimo = performance.now(); requestAnimationFrame(quadro); } };

  /* ---- l'anello e l'interruttore ---- */
  const anello = zanmatoImpronta(telaAnello, { nome: 'Zanmato', pieno: 0, stato: 'spento' });
  let attesa = null;
  function spento() { clearTimeout(attesa); prova.classList.remove('z-attesa'); prova.setAttribute('aria-checked', 'false'); testo.textContent = 'OFF'; anello.aggiorna({ stato: 'spento', pieno: 0 }); meta = 0; metaAmbra = 0; via(); }
  function acceso() { prova.classList.remove('z-attesa'); prova.setAttribute('aria-checked', 'true'); testo.textContent = 'ON'; anello.aggiorna({ stato: calmo ? 'fermo' : 'lavora', pieno: 1 }); meta = 1; metaAmbra = 0; via(); }
  function accendi(ms) {                                          // prima ambra, poi acceso
    clearTimeout(attesa); prova.classList.add('z-attesa'); testo.textContent = '\u2026'; anello.aggiorna({ stato: 'cambia' }); meta = 0.35; metaAmbra = 1; via();
    attesa = setTimeout(acceso, ms);
  }
  prova.onclick = () => { if (prova.classList.contains('z-attesa')) return; if (prova.getAttribute('aria-checked') === 'true') spento(); else accendi(900); };

  colori(); misura();
  document.addEventListener('zanmato-tema', () => { colori(); via(); disegna(); });
  addEventListener('resize', () => { misura(); disegna(); });
  if ('ResizeObserver' in window) new ResizeObserver(() => { misura(); disegna(); }).observe(apre);
  if ('IntersectionObserver' in window) new IntersectionObserver((v) => { inVista = v[0].isIntersecting; if (inVista) via(); }).observe(apre);

  if (calmo) acceso();
  else setTimeout(() => accendi(1500), 1300);                     // la scena d'apertura: OFF, poi si accende da solo
})();
