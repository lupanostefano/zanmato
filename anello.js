/* L'anello di Zanmato: lame di luce curve, la cui forma nasce da un nome. Stessa forma e stessi colori dell'app.
   const a = anelloZanmato(tela, { nome: 'Zanmato', colori: [...], stato: 'spento' });   a.stato('cambia');  a.stato('acceso');  a.cambia({ nome, colori });
   'spento': un filo d'acciaio. 'cambia': una scia ambra che gira. 'acceso': la luce parte dal taglio e corre nei due versi, poi respira.
   Si muove solo quando è sullo schermo, al massimo 30 volte al secondo. Con «riduci animazioni» è fermo. */
(function (g) {
  'use strict';
  const GIRO = Math.PI * 2, PUNTI = 96, TAGLIO = 0.125;                      // il taglio passa in alto a destra e in basso a sinistra
  const calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const cifre = (c) => [1, 3, 5].map((i) => parseInt(c.slice(i, i + 2), 16));
  const carta = () => document.documentElement.dataset.tema === 'chiaro';

  function forma(nome) {
    let h = 2166136261; for (const c of nome) h = Math.imul(h ^ c.charCodeAt(0), 16777619) >>> 0;
    const caso = () => { h = (Math.imul(h, 1664525) + 1013904223) >>> 0; return h / 4294967296; };
    const onde = [2, 3, 5, 8, 13].map((k) => ({ k, a: (0.35 + caso()) / Math.sqrt(k), f: caso() * 6.283 }));
    const v = Array.from({ length: PUNTI }, (_, i) => onde.reduce((s, o) => s + o.a * Math.sin(o.k * i / PUNTI * 6.283 + o.f), 0) + (caso() - 0.5) * 0.5), min = Math.min(...v), max = Math.max(...v);
    return v.map((x) => 0.18 + 0.82 * (x - min) / (max - min));
  }
  const leggi = (v, p) => { const x = p * PUNTI, i = Math.floor(x), q = x - i; return v[i % PUNTI] * (1 - q) + v[(i + 1) % PUNTI] * q; };

  g.anelloZanmato = function (tela, o) {
    const lame = Number(tela.dataset.lame || 144), spesso = Number(tela.dataset.spesso || 1.2), alone = document.createElement('canvas'), c = tela.getContext('2d'), a = alone.getContext('2d');
    alone.className = 'alone'; alone.width = alone.height = 220; tela.before(alone);
    let nome = o.nome, f = forma(nome), tinte = [], stato = o.stato || 'spento', dal = 0, inVista = false, corre = false, ultimo = 0, gira = 0;
    const lung = new Float32Array(PUNTI).fill(0.04), luce = new Float32Array(PUNTI).fill(0.3), acceso = new Float32Array(PUNTI);
    const metti = (colori) => { tinte = colori.map(cifre); }; metti(o.colori);
    /* il colore lungo il giro: due tinte vanno e tornano, come nell'app; con più tinte si passa dall'una all'altra e si richiude */
    const tinta = (p) => {
      if (tinte.length === 2) { const q = 0.5 - 0.5 * Math.cos(p * GIRO + 0.9); return tinte[0].map((v, i) => v + (tinte[1][i] - v) * q); }
      const x = ((p + 0.08) % 1) * tinte.length, i = Math.floor(x), q = x - i, u = tinte[i % tinte.length], w = tinte[(i + 1) % tinte.length]; return u.map((v, k) => v + (w[k] - v) * q);
    };
    function traccia(g2, R, n, grosso, forza) {
      const su = carta(), acciaio = su ? [96, 106, 116] : [139, 150, 148], ambra = su ? [138, 83, 0] : [229, 170, 79], m = R / 2, r0 = R * 0.272;
      g2.lineCap = 'round'; g2.lineWidth = grosso;
      for (let i = 0; i < n; i++) {
        const p = i / n, A = Math.min(1, leggi(luce, p) * forza); if (A < 0.01) continue;
        const ang = p * GIRO - Math.PI / 2, L = R * 0.128 * (0.12 + leggi(lung, p)), r1 = r0 + L, giro = 0.16 + L / R * 1.5, rm = r0 + L * 0.62, k = leggi(acceso, p);
        const base = stato === 'cambia' ? ambra : acciaio, t = tinta(p), col = t.map((v, j) => Math.round(base[j] + (v - base[j]) * k)), punta = su ? col : col.map((v) => Math.round(v + (255 - v) * 0.42 * k));
        const x0 = m + Math.cos(ang) * r0, y0 = m + Math.sin(ang) * r0, x1 = m + Math.cos(ang + giro) * r1, y1 = m + Math.sin(ang + giro) * r1, s = g2.createLinearGradient(x0, y0, x1, y1);
        s.addColorStop(0, `rgba(${col},${A * 0.1})`); s.addColorStop(0.62, `rgba(${col},${A * 0.85})`); s.addColorStop(1, `rgba(${punta},${A * 0.92})`);
        g2.strokeStyle = s; g2.beginPath(); g2.moveTo(x0, y0); g2.quadraticCurveTo(m + Math.cos(ang + giro * 0.3) * rm, m + Math.sin(ang + giro * 0.3) * rm, x1, y1); g2.stroke();
      }
    }
    function passo(ms, subito) {
      const t = (ms - dal) / 1000, k = subito ? 1 : 0.2; gira = (ms / 1000) * (stato === 'cambia' ? 0.62 : 0.05) % 1;
      for (let i = 0; i < PUNTI; i++) {
        const p = i / PUNTI; let L = 0.04, A = 0.3, C = 0;
        if (stato === 'cambia') { const d = (gira - p + 1) % 1, coda = Math.max(0, 1 - d * 2.4); L = f[i] * 0.4 + coda * 0.6; A = 0.18 + coda * 0.82; }
        if (stato === 'acceso') {
          const lontano = Math.min(...[TAGLIO, TAGLIO + 0.5].map((x) => { const d = Math.abs(p - x) % 1; return Math.min(d, 1 - d); })) * 4;      // 0 sul taglio, 1 nel punto più lontano
          const q = subito ? 1 : Math.max(0, Math.min(1, t * 1.7 - lontano)), scintilla = subito ? 0 : Math.exp(-Math.pow((t * 1.7 - lontano - 0.12) * 5, 2));
          const onda = calmo ? 0.5 : Math.sin((p * 3 - gira * 3) * GIRO) * 0.6 + Math.sin((p * 5 + gira * 4) * GIRO) * 0.4;
          if (q > 0) { L = Math.min(1.5, f[i] * (0.86 + 0.16 * onda) + scintilla * 0.55); A = 0.8 + 0.2 * onda + scintilla * 0.2; C = 1; } else { L = 0.04; A = 0.22; }
        }
        lung[i] += (L - lung[i]) * k; luce[i] += (A - luce[i]) * k; acceso[i] += (C - acceso[i]) * (subito ? 1 : 0.3);
      }
    }
    function disegna() {
      const lato = Math.min(1900, Math.round((tela.clientWidth || 300) * Math.min(2, devicePixelRatio || 1))); if (tela.width !== lato) tela.width = tela.height = lato;
      c.clearRect(0, 0, lato, lato); traccia(c, lato, lame, Math.max(1, lato * spesso / 344 * (lato > 1000 ? 0.62 : 1)) * (carta() ? 1.5 : 1), 1);
      a.clearRect(0, 0, 220, 220); if (!carta()) traccia(a, 220, 72, 2.8, 0.8);
    }
    function quadro(ms) {
      if (!inVista || calmo) { corre = false; return; }
      requestAnimationFrame(quadro); if (ms - ultimo < 32) return; ultimo = ms;
      if (stato === 'spento' && ms - dal > 1600) return;                        // spento e già fermo: non ridisegna
      passo(ms); disegna();
    }
    const via = () => { if (calmo) { passo(performance.now(), true); disegna(); } else if (!corre && inVista) { corre = true; requestAnimationFrame(quadro); } };
    new IntersectionObserver((v) => { inVista = v[0].isIntersecting; via(); }, { rootMargin: '80px' }).observe(tela);
    const rifai = () => { if (stato === 'spento' || calmo) passo(performance.now(), true); disegna(); };
    addEventListener('resize', rifai); document.addEventListener('zanmato-tema', rifai); rifai();
    return {
      stato(s) { if (s === stato) return; stato = s; dal = performance.now(); via(); },
      cambia(n) { if (n.nome) { nome = n.nome; f = forma(nome); } if (n.colori) metti(n.colori); if (n.dalTaglio && !calmo) { acceso.fill(0); lung.fill(0.04); dal = performance.now(); } via(); disegna(); },
    };
  };
})(window);
