'use strict';
/* I testi nascono in italiano. In inglese li cambia questo file, un attimo prima che si vedano:
   il resto della pagina non sa in che lingua è. Le frasi con parti variabili usano {0}, {1}... */

const INGLESE = new URLSearchParams(location.search).get('l') === 'en';
const LUOGO = INGLESE ? 'en-GB' : 'it-IT';
const SENZA = new Set();                                       // frasi senza traduzione: le guarda il collaudo
const numeri = (t) => t.replace(/(?<![\d.,])(\d{1,3}(?:\.\d{3})+)(,\d+)?(?![\d.]*\d)|(?<![\d.,])(\d+),(\d+)(?![\d,])/g, (_, m, d, i, f) => (m ? m.replace(/\./g, ',') + (d ? '.' + d.slice(1) : '') : i + '.' + f));

const tr = (() => {
  if (!INGLESE) return (t) => t;
  const forme = Object.keys(EN).filter((k) => k.includes('{0}')).sort((a, b) => b.replace(/\{\d\}/g, '').length - a.replace(/\{\d\}/g, '').length)
    .map((k) => { const ordine = []; return { ordine, en: EN[k], r: new RegExp('^' + k.split(/(\{\d\})/).map((x) => (/^\{\d\}$/.test(x) ? (ordine.push(+x[1]), '([\\s\\S]+?)') : x.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'))).join('') + '$') }; });
  const una = (t) => {
    if (Object.prototype.hasOwnProperty.call(EN, t)) return EN[t];
    for (const f of forme) {
      const m = f.r.exec(t); if (!m) continue;
      return f.en.replace(/\{(\d)\}/g, (_, n) => una(m[f.ordine.indexOf(+n) + 1]));
    }
    if (/\p{L}{3}/u.test(t)) SENZA.add(t);
    return numeri(t);
  };
  return (t) => { const s = String(t), m = /^(\s*)([\s\S]*?)(\s*)$/.exec(s); return m[2] ? m[1] + una(m[2]) + m[3] : s; };
})();

if (INGLESE) {
  document.documentElement.lang = 'en';
  const CAMPI = ['title', 'aria-label', 'placeholder'], fatti = new WeakMap();
  const testo = (n) => { if (fatti.get(n) === n.nodeValue || n.parentElement && n.parentElement.closest('script, style, pre, [translate=no]')) return; const v = tr(n.nodeValue); fatti.set(n, v); if (v !== n.nodeValue) n.nodeValue = v; };
  const campi = (e) => { for (const c of CAMPI) { const v = e.getAttribute(c); if (!v) continue; const gia = fatti.get(e) || {}; if (gia[c] === v) continue; gia[c] = tr(v); fatti.set(e, gia); if (gia[c] !== v) e.setAttribute(c, gia[c]); } };
  const tutto = (n) => {
    if (n.nodeType === 3) return testo(n);
    if (n.nodeType !== 1) return;
    campi(n); for (const e of n.querySelectorAll('[title], [aria-label], [placeholder]')) campi(e);
    const w = document.createTreeWalker(n, NodeFilter.SHOW_TEXT); while (w.nextNode()) testo(w.currentNode);
  };
  tutto(document.body);
  new MutationObserver((l) => { for (const m of l) { if (m.type === 'childList') m.addedNodes.forEach(tutto); else if (m.type === 'attributes') campi(m.target); else testo(m.target); } })
    .observe(document.body, { childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: CAMPI });
}
