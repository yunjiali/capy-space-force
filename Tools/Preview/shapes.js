// Renders the batched-quad shape maths (Resources/Shaders/CzfShapes.hlsl): hostile bullets, friendly shots,
// particles, lasers, arcs and hazard zones. Preview harness output, NOT Unity output.
const path = require('path');
const { fragment } = require('./glsl');
const { withPage, savePng } = require('./lib/run');
const OUT = path.resolve(process.argv[2] || path.join(__dirname, '..', '..', 'docs', 'preview', 'shapes'));

const FS = fragment(['CzfCommon.hlsl', 'CzfShapes.hlsl'], `
uniform int uMode, uKind; uniform float uT, uWarn, uLive, uProgress, uLen, uParam, uSeed, uBg; uniform vec4 uCol, uCol2, uSize, uStyle;
in vec2 vLocal; out vec4 o;
void main() {
  if (uMode == 0) o = czf_bullet(uKind, vLocal, uCol.rgb, uT, uStyle);
  else if (uMode == 1) o = czf_shot(uKind, vLocal, uCol.rgb, uCol2.rgb, uT, 1.0);
  else if (uMode == 2) o = czf_particle(uKind, vLocal, uCol, uParam, uT);
  else if (uMode == 3) o = czf_laser(vLocal, uLen, uT, uWarn, uLive, uCol.rgb, uStyle.z);
  else if (uMode == 4) o = czf_arc(uKind, vLocal, uLen, uT, uSeed, 1.0, uCol.rgb);
  else if (uMode == 5) o = czf_zone(uKind, vLocal, uSize, uT, uWarn, uLive, uProgress, uCol.rgb, uSeed);
  else { float n = czf_fbm3(vLocal * 0.4); o = vec4(mix(vec3(0.02, 0.05, 0.10), vec3(0.10, 0.22, 0.30), n) * uBg, 1.0); }
}`);
const PALETTE = [[1.0, 0.25, 0.35], [1.0, 0.55, 0.1], [0.75, 0.3, 1.0], [0.2, 0.85, 1.0], [0.4, 1.0, 0.4], [1.0, 0.9, 0.2]];
function sq(x, y, r, angle) { const c = Math.cos(angle || 0), s = Math.sin(angle || 0); return { centre: [x, y], axisX: [c * r, s * r], axisY: [-s * r, c * r], localScale: [1, 1] }; }

function bullets(bg, style) {
  const q = [];
  for (let s = 0; s < 12; s++) for (let k = 0; k < 6; k++) {
    const r = [0.14, 0.22, 0.34, 0.14, 0.22, 0.34][k];
    q.push({ q: sq(-7.0 + s * 1.27, 3.4 - k * 1.3, r * 1.45, Math.PI / 2), u: { uMode: 0, uKind: s, uCol: [...PALETTE[k], 1], uT: 1.3 + s, uStyle: style } });
  }
  return q;
}
function misc() {
  const q = [];
  for (let s = 0; s < 20; s++) q.push({ q: sq(-7.3 + s * 0.77, 3.8, 0.3, Math.PI / 2), u: { uMode: 1, uKind: s, uCol: [1.0, 0.6, 0.1, 1], uCol2: [1.0, 0.4, 0.05, 1], uT: 1.0 } });
  for (let s = 0; s < 7; s++) q.push({ q: sq(-7.0 + s * 1.2, 2.7, 0.45, 0), u: { uMode: 2, uKind: s, uCol: [0.4, 0.9, 1.0, 1], uParam: s === 5 ? 3 : 0.3, uT: 1.0 } });
  // lasers: warning 30 %, warning 90 %, firing
  [[0.3, 0], [0.9, 0], [1, 1]].forEach(([w, live], i) => q.push({ q: { centre: [-4.5 + i * 4.5, 1.5], axisX: [2.0, 0], axisY: [0, 0.3], localScale: [2.0, 1], localOffset: [2.0, 0] }, u: { uMode: 3, uLen: 4, uWarn: w, uLive: live, uCol: [1, 0.25, 0.35, 1], uT: 2.1, uStyle: [1, 1, 0, 0] } }));
  for (let s = 0; s < 7; s++) q.push({ q: { centre: [-6.8 + s * 2.2, 0.6], axisX: [1.0, 0], axisY: [0, 0.5], localScale: [1.0, 0.5], localOffset: [1.0, 0] }, u: { uMode: 4, uKind: s, uLen: 2, uSeed: s * 3.3, uCol: [[0.3, 0.8, 1], [1, 1, 1], [1, 0.8, 0.3], [0.7, 0.3, 1], [0.6, 0.9, 1], [0.4, 1, 0.6], [1, 0.85, 0.3]][s].concat(1), uT: 0.5 } });
  return q;
}
function zones(live, warn, progress) {
  const q = [];
  for (let k = 0; k < 32; k++) {
    const col = k % 8, row = Math.floor(k / 8), x = -7.0 + col * 2.0, y = 3.3 - row * 2.2;
    // size = (Radius, Width, Height, Param) exactly as the simulation's Zone carries them
    const rect = [1, 3, 4, 6, 7, 10, 25].includes(k);
    let size = rect ? [0, 1.6, 0.5, k === 3 ? 0.6 : 0] : [0.8, 0, 0, 0];
    if (k === 13) size = [0.85, 0.16, 0.18, 3];      // rotating barrier: arms from 0.18 to 0.85, 0.16 thick
    if (k === 14) size = [0.7, 0.22, 0.32, 3];       // shockwave: band 0.22 thick, three gaps of half-angle 0.32
    q.push({ q: sq(x, y, 1.0, 0), u: { uMode: 5, uKind: k, uSize: size, uT: 2.4, uWarn: warn, uLive: live, uProgress: progress, uCol: [[0.4, 0.8, 1.0], [0.4, 1.0, 0.5], [0.3, 0.7, 1.0], [0.6, 0.9, 1.0], [1.0, 0.6, 0.8], [0.7, 0.3, 1.0], [0.7, 0.3, 1.0], [1, 1, 1], [0.4, 0.9, 0.3], [1.0, 0.5, 0.1], [0.5, 0.8, 1.0], [0.5, 0.9, 1.0], [1.0, 0.85, 0.3], [0.5, 0.8, 1.0]][Math.max(0, k - 18)].concat(1), uSeed: k * 1.7 } });
  }
  return q;
}
const sheets = {
  bullets_dark: { quads: bullets(0.25, [1, 1, 0, 0]), bg: 0.25 },
  bullets_bright_background: { quads: bullets(3.5, [1, 1, 0, 0]), bg: 3.5 },
  bullets_high_contrast: { quads: bullets(3.5, [1.6, 0.4, 1, 0]), bg: 3.5 },
  shots_particles_lasers_arcs: { quads: misc(), bg: 0.4 },
  zones_warning: { quads: zones(0, 0.7, 0), bg: 0.6 },
  zones_active: { quads: zones(1, 1, 0.45), bg: 0.6 },
};
(async () => {
  for (const [name, sheet] of Object.entries(sheets)) {
    await withPage(async page => {
      const url = await page.evaluate(({ FS, sheet }) => {
        CZF.init(1920, 1080); CZF.program('s', FS); CZF.begin([0, 0, 8, 4.5], [0, 0, 0]);
        CZF.quad('s', { centre: [0, 0], axisX: [8, 0], axisY: [0, 4.5], localScale: [8, 4.5] }, { uMode: 9, uBg: sheet.bg });
        for (const q of sheet.quads) CZF.quad('s', q.q, q.u);
        return CZF.finish({});
      }, { FS, sheet });
      savePng(url, path.join(OUT, name + '.png'));
    });
  }
})().catch(e => { console.error(e.message || e); process.exit(1); });
