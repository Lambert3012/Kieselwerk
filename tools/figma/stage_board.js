// Figma-Board "Maschinen-Stufen I/II/III (Block F)" – EIN use_figma-Aufruf (Starter-Limit!).
// Datei: NWtnSZQbHEuH67HR5GNcXQ (Kieselwerk – Art Direction). Entfernt das halbfertige Board
// (StageCard-Komponente + Instanzen) und baut drei fertige Karten ohne Instanzen.
// Werte aus Machines.cs: LevelRate 1/2/4, LevelReach 1/1.15/1.3, LevelCostFactor 1/2, LevelTech 0/2/5.
let target = null, removed = [];
for (const p of figma.root.children) {
  await p.loadAsync();
  const hits = p.findAll(n => /Stufen|StageCard/i.test(n.name) && n.parent && n.parent.type === 'PAGE');
  if (hits.length) { target = p; for (const h of hits) { removed.push(h.name); h.remove(); } }
}
if (!target) target = figma.root.children[0];
await figma.setCurrentPageAsync(target);
for (const n of target.findAll(n => /StageCard/.test(n.name))) { removed.push(n.name); if (!n.removed) n.remove(); }

await figma.loadFontAsync({ family: 'Inter', style: 'Regular' });
await figma.loadFontAsync({ family: 'Inter', style: 'Bold' });
const C = (h) => ({ r: parseInt(h.slice(1,3),16)/255, g: parseInt(h.slice(3,5),16)/255, b: parseInt(h.slice(5,7),16)/255 });
const fill = (h, o) => [{ type: 'SOLID', color: C(h), opacity: o ?? 1 }];
function txt(s, size, bold, col, w) {
  const t = figma.createText();
  t.fontName = { family: 'Inter', style: bold ? 'Bold' : 'Regular' };
  t.characters = s; t.fontSize = size; t.fills = fill(col || '#E9E4D8');
  if (w) { t.resize(w, 20); t.textAutoResize = 'HEIGHT'; }
  return t;
}
let maxX = 0; for (const n of target.children) maxX = Math.max(maxX, n.x + n.width);
const board = figma.createAutoLayout('VERTICAL', { name: 'Maschinen-Stufen I/II/III (Block F)', itemSpacing: 28, paddingTop: 48, paddingBottom: 48, paddingLeft: 48, paddingRight: 48 });
board.x = maxX + 200; board.y = 0;
board.fills = fill('#1C1D1F');
board.cornerRadius = 6;
board.appendChild(txt('MASCHINEN-STUFEN  I · II · III', 40, true, '#F2B33D'));
board.appendChild(txt('Ausbau je Maschine (wie Mk I/II in Moon Sweepers) · an der Maschine U drücken · Lack + Anbauteile zeigen die Stufe auf einen Blick', 18, false, '#B9B2A3', 1100));

const stages = [
  { n: 'I', name: 'Werkszustand', lack: '#E8B520', rate: '×1', reach: '100 %', price: 'Kauf der Maschine', tech: 'Technik 0', parts: ['Gelber Werkslack', 'Serien-Schaufel / -Kralle', 'Kein Mast'], beacon: false, mast: false },
  { n: 'II', name: 'Verstärkt', lack: '#E36A1E', rate: '×2', reach: '115 %', price: '1 × Neupreis des Typs', tech: 'Technik-Skill 2', parts: ['Oranger Lack', 'Arbeitsmast + 2 Scheinwerfer', 'Stufenschild „II“', 'Mulde wächst mit dem Tempo'], beacon: false, mast: true },
  { n: 'III', name: 'Hochleistung', lack: '#C2281E', rate: '×4', reach: '130 %', price: '2 × Neupreis des Typs', tech: 'Technik-Skill 5', parts: ['Roter Lack', 'Rundumleuchte (Bernstein, blinkt versetzt)', 'Chrom-Auspuff', 'Stufenschild „III“', 'Leuchte aus bei voller Mulde'], beacon: true, mast: true },
];
const row = figma.createAutoLayout('HORIZONTAL', { name: 'Karten', itemSpacing: 28 });
row.fills = [];
board.appendChild(row);
const ids = [];
for (const s of stages) {
  const card = figma.createAutoLayout('VERTICAL', { name: 'Stufe ' + s.n, itemSpacing: 16, paddingTop: 0, paddingBottom: 24, paddingLeft: 0, paddingRight: 0 });
  card.fills = fill('#2A2B2E'); card.cornerRadius = 4;
  card.strokes = fill('#45464A'); card.strokeWeight = 2;
  row.appendChild(card);
  card.resize(380, card.height); card.counterAxisSizingMode = 'FIXED';
  const band = figma.createFrame(); band.name = 'Lackband'; band.resize(380, 10); band.fills = fill(s.lack);
  card.appendChild(band); band.layoutSizingHorizontal = 'FILL';
  const pic = figma.createFrame(); pic.name = 'Piktogramm'; pic.resize(380, 190); pic.fills = fill('#202124'); pic.clipsContent = true;
  card.appendChild(pic); pic.layoutSizingHorizontal = 'FILL';
  const add = (node, x, y) => { pic.appendChild(node); node.x = x; node.y = y; return node; };
  const rect = (w, h, col, r) => { const q = figma.createRectangle(); q.resize(w, h); q.fills = fill(col); q.cornerRadius = r || 0; return q; };
  add(rect(380, 30, '#3A332A'), 0, 160);
  add(rect(170, 54, s.lack, 6), 90, 92);
  add(rect(64, 58, s.lack, 6), 190, 40);
  add(rect(46, 36, '#9FC4D6', 3), 199, 48);
  const arm = rect(110, 14, s.lack, 4); add(arm, 40, 80); arm.rotation = 28;
  add(rect(40, 30, '#55565A', 4), 28, 112);
  for (const wx of [100, 200]) { const w = figma.createEllipse(); w.resize(52, 52); w.fills = fill('#141414'); w.strokes = fill('#5A5A5A'); w.strokeWeight = 6; add(w, wx, 128); }
  add(rect(8, 30, s.beacon ? '#D8D8DC' : '#2E2E2E', 2), 160, 64);
  if (s.mast) { add(rect(6, 60, '#77787C'), 258, 0); add(rect(22, 12, '#FFF2B0', 3), 252, 0); add(rect(22, 12, '#FFF2B0', 3), 266, 14);
    const pl = rect(34, 22, '#F2EDE0', 2); add(pl, 106, 104); const pt = txt(s.n, 14, true, '#1C1D1F'); add(pt, 114 - (s.n.length-2)*3, 106); }
  if (s.beacon) { const b = figma.createEllipse(); b.resize(20, 20); b.fills = fill('#FFB21A'); b.effects = [{ type: 'DROP_SHADOW', color: { r: 1, g: 0.7, b: 0.1, a: 0.9 }, offset: { x: 0, y: 0 }, radius: 18, spread: 4, visible: true, blendMode: 'NORMAL' }]; add(b, 212, 22); }
  const big = txt(s.n, 64, true, s.lack); add(big, 300, 70); big.opacity = 0.9;
  const body = figma.createAutoLayout('VERTICAL', { name: 'Inhalt', itemSpacing: 12, paddingLeft: 24, paddingRight: 24 }); body.fills = [];
  card.appendChild(body); body.layoutSizingHorizontal = 'FILL';
  body.appendChild(txt('STUFE ' + s.n + ' · ' + s.name.toUpperCase(), 22, true, '#F2EDE0'));
  for (const [k, v] of [['Grabtempo', s.rate], ['Reichweite', s.reach], ['Preis', s.price], ['Freigabe', s.tech]]) {
    const r = figma.createAutoLayout('HORIZONTAL', { name: k, itemSpacing: 8 }); r.fills = [];
    body.appendChild(r); r.layoutSizingHorizontal = 'FILL'; r.primaryAxisAlignItems = 'SPACE_BETWEEN';
    r.appendChild(txt(k, 15, false, '#9C968A')); r.appendChild(txt(v, 15, true, '#E9E4D8'));
  }
  const sep = rect(332, 1, '#45464A'); body.appendChild(sep); sep.layoutSizingHorizontal = 'FILL';
  for (const p of s.parts) body.appendChild(txt('▸  ' + p, 14, false, '#CFC8B8', 332));
  ids.push(card.id);
}
board.appendChild(txt('Regeln: Stufe kauft man an der Maschine (U) · Bot-geprüft 01.12.: III = 2× Preis, bleibt Endspiel-Option · Farbenblind-tauglich: Stufe steht zusätzlich als Zahl auf Schild + Karte', 14, false, '#8C8679', 1100));
figma.viewport.scrollAndZoomIntoView([board]);
await board.screenshot();
return { page: target.name, removed, boardId: board.id, cardIds: ids };
