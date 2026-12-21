/* Zanmato: l'impronta. Un anello di 96 tacche la cui forma nasce dal nome.
   const a = zanmatoImpronta(canvas, { nome: 'Versocon', pieno: 0.4, stato: 'fermo' });
   a.aggiorna({ stato: 'lavora' });   a.ferma();
   stato: 'spento' | 'fermo' | 'lavora' | 'cambia' | 'errore'     pieno: da 0 a 1
   Si ridisegna solo quando serve, al massimo 25 volte al secondo. */
(function (g) {
  'use strict';
  const N = 96, GIRO = Math.PI * 2;

  function forma(nome) {
    let h = 2166136261;
    for (const c of nome) h = Math.imul(h ^ c.charCodeAt(0), 16777619) >>> 0;
    const caso = () => { h = (Math.imul(h, 1664525) + 1013904223) >>> 0; return h / 4294967296; };
    const onde = [2, 3, 5, 8, 13].map((k) => ({ k, a: (0.35 + caso()) / Math.sqrt(k), f: caso() * 6.283 }));
    const v = Array.from({ length: N }, (_, i) => onde.reduce((s, o) => s + o.a * Math.sin(o.k * i / N * 6.283 + o.f), 0) + (caso() - 0.5) * 0.5);
    const min = Math.min(...v), max = Math.max(...v);
    return v.map((x) => 0.18 + 0.82 * (x - min) / (max - min));
  }

  g.zanmatoImpronta = function (tela, opzioni) {
    const c = tela.getContext('2d'), calmo = matchMedia('(prefers-reduced-motion: reduce)').matches;
    const lung = new Float32Array(N), luce = new Float32Array(N);
    let o = Object.assign({ nome: '', pieno: 0, stato: 'fermo' }, opzioni), f = forma(o.nome), gira = 0, ultimo = 0, vivo = true, corre = false;

    function quadro(t) {
      if (!vivo) return;
      if (t - ultimo < 40) { requestAnimationFrame(quadro); return; }
      ultimo = t;
      const lato = Math.round(tela.clientWidth * (g.devicePixelRatio || 1)) || 304;
      if (tela.width !== lato) tela.width = tela.height = lato;
      const k = lato / 304, cambia = o.stato === 'cambia', lavora = o.stato === 'lavora', anima = (cambia || lavora) && !calmo;
      if (anima) gira = (gira + (cambia ? 0.011 : 0.017)) % 1;
      let muove = anima;
      for (let i = 0; i < N; i++) {
        const p = i / N;
        let L = 0.04, A = 0.25;
        if (o.stato === 'fermo' || lavora) { L = f[i]; A = p < o.pieno ? 1 : 0.42; }
        if (cambia) { const d = (gira - p + 1) % 1, coda = Math.max(0, 1 - d * 2.4); L = f[i] * 0.45 + coda * 0.55; A = 0.25 + coda * 0.75; }
        else if (lavora && anima) { const w = Math.sin((p * 6 - gira * 6) * GIRO); L = Math.min(1, f[i] * (0.8 + 0.28 * w)); A = 0.6 + 0.4 * w; }
        lung[i] += (L - lung[i]) * (calmo ? 1 : 0.22); luce[i] += (A - luce[i]) * (calmo ? 1 : 0.22);
        if (Math.abs(L - lung[i]) > 0.004 || Math.abs(A - luce[i]) > 0.01) muove = true;
      }
      c.setTransform(k, 0, 0, k, 0, 0); c.clearRect(0, 0, 304, 304); c.lineWidth = 3;
      const tinta = o.stato === 'errore' ? '240,112,90' : cambia ? '229,170,79' : '245,241,231';
      for (let i = 0; i < N; i++) {
        const a = i / N * GIRO - Math.PI / 2, x = Math.cos(a), y = Math.sin(a), r = 97 + lung[i] * 52;
        c.strokeStyle = 'rgba(' + tinta + ',' + luce[i].toFixed(3) + ')';
        c.beginPath(); c.moveTo(152 + x * 92, 152 + y * 92); c.lineTo(152 + x * r, 152 + y * r); c.stroke();
      }
      if (muove) requestAnimationFrame(quadro); else corre = false;
    }
    const via = () => { if (!corre && vivo) { corre = true; requestAnimationFrame(quadro); } };
    via();
    return {
      aggiorna(n) { if (n.nome !== undefined && n.nome !== o.nome) f = forma(n.nome); Object.assign(o, n); via(); },
      ferma() { vivo = false; },
    };
  };
})(window);
