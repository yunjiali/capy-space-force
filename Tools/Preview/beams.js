// Renders the premium beam shader maths (Resources/Shaders/CzfBeam.hlsl) in headless WebGL and writes PNG sheets.
// Usage: node beams.js [outDir] [sheet,sheet,...]
// These images come from the preview harness (software WebGL + an approximated bloom), NOT from Unity.
const path = require('path');
const { fragment } = require('./glsl');
const { withPage, savePng } = require('./lib/run');

const OUT = path.resolve(process.argv[2] || path.join(__dirname, '..', '..', 'docs', 'preview', 'beams'));
const ONLY = process.argv[3] ? process.argv[3].split(',') : null;
const NAMES = ['Solar Lance', 'Arc Lightning', 'Mystic Void', 'Frost Ray', 'Verdant Pulse', 'Phoenix Inferno', 'Prism Needle', 'Zen Nova Cannon'];

const FS = fragment(['CzfCommon.hlsl', 'CzfBeam.hlsl'], `
uniform int uPass, uType;
uniform float uLen, uHw, uT, uSeed, uLevel, uLife, uDiss, uEvolved, uCore, uHalo, uFlow, uFreq, uQuality, uHue;
uniform float uCharge, uFire, uFlash, uSpin, uPower;
in vec2 vLocal; in vec2 vUv; out vec4 o;
void main() {
  if (uPass == 0) {
    CzfBeamIn b; b.p = vLocal; b.len = uLen; b.hw = uHw; b.t = uT; b.seed = uSeed; b.level = uLevel; b.life = uLife; b.diss = uDiss;
    b.evolved = uEvolved; b.core = uCore; b.halo = uHalo; b.flow = uFlow; b.freq = uFreq; b.quality = uQuality; b.hue = uHue;
    o = czf_beam(uType, b);
  } else if (uPass == 1) {
    o = czf_muzzle(uType, vLocal, uT, uSeed, uLevel, uCharge, uFire, uFlash, uSpin, uQuality, uHue);
  } else if (uPass == 2) {
    o = czf_impact(uType, vLocal, uT, uSeed, uLevel, uPower, uQuality, uHue);
  } else {
    // backdrop: a dim star field so that contrast against a busy background can be judged
    vec2 p = vLocal; float n = czf_fbm3(p * 0.35 + 3.0); vec3 c = mix(vec3(0.006, 0.008, 0.022), vec3(0.022, 0.014, 0.04), n) * uPower;
    vec2 sc = floor(p * 7.0); vec2 sf = fract(p * 7.0) - 0.5; float s = step(0.985, czf_hash21(sc)) * czf_glow(length(sf), 0.09); c += vec3(0.6, 0.7, 1.0) * s * 0.5 * min(uPower, 1.0); o = vec4(c, 1.0);
  }
}`);

// A beam description mirrors what BeamRenderer feeds the Unity shader.
function beamQuads(b) {
  const dx = b.x1 - b.x0, dy = b.y1 - b.y0, len = Math.hypot(dx, dy), ux = dx / len, uy = dy / len;
  const PAD = 3.6, hw = b.hw, ext = 1.6 * hw;
  const common = { uType: b.type, uT: b.t, uSeed: b.seed || 0.37, uLevel: b.level, uQuality: b.quality === undefined ? 2 : b.quality, uHue: b.hue || 0 };
  const quads = [];
  if (b.life > 0.001) quads.push({ q: { centre: [(b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2], axisX: [ux * (len / 2 + ext), uy * (len / 2 + ext)], axisY: [-uy * hw * PAD, ux * hw * PAD],
      localScale: [len / 2 + ext, hw * PAD], localOffset: [len / 2, 0] },
    u: Object.assign({ uPass: 0, uLen: len, uHw: hw, uLife: b.life, uDiss: b.diss || 0, uEvolved: b.evolved ? 1 : 0, uCore: b.core || 1, uHalo: b.halo || 1, uFlow: b.flow || 1, uFreq: b.freq || 1 }, common) });
  const mr = b.muzzleRadius || hw * 4.2;
  quads.push({ q: { centre: [b.x0, b.y0], axisX: [ux * mr * 1.5, uy * mr * 1.5], axisY: [-uy * mr * 1.5, ux * mr * 1.5], localScale: [1.5, 1.5] },
    u: Object.assign({ uPass: 1, uCharge: b.charge || 0, uFire: b.fire === undefined ? 1 : b.fire, uFlash: b.flash || 0, uSpin: b.spin || 1 }, common) });
  if (b.hitting && b.life > 0.001) { const ir = b.impactRadius || hw * 4.0;
    quads.push({ q: { centre: [b.x1, b.y1], axisX: [ux * ir * 1.2, uy * ir * 1.2], axisY: [-uy * ir * 1.2, ux * ir * 1.2], localScale: [1.2, 1.2] }, u: Object.assign({ uPass: 2, uPower: b.life * (b.impact || 1) }, common) }); }
  return quads;
}

const WIDTHS = [0.26, 0.24, 0.27, 0.26, 0.26, 0.28, 0.15, 0.62];
function column(i, n, viewW) { return -viewW / 2 + viewW * (i + 0.5) / n; }

const sheets = {
  // all eight, fully upgraded and evolved, sustained and hitting a target
  beams_sustain_max: { w: 1920, h: 1080, view: [0, 0, 16, 9], bg: 1, beams: (t) => NAMES.map((_, i) => ({ type: i, x0: column(i, 8, 32), y0: -7.2, x1: column(i, 8, 32), y1: 6.2, hw: WIDTHS[i] * 1.15, t, level: 6, evolved: true, life: 1, hitting: true })) },
  // first level, straight out of the box
  beams_sustain_level1: { w: 1920, h: 1080, view: [0, 0, 16, 9], bg: 1, beams: (t) => NAMES.map((_, i) => ({ type: i, x0: column(i, 8, 32), y0: -7.2, x1: column(i, 8, 32), y1: 6.2, hw: WIDTHS[i] * 0.85, t, level: 1, evolved: false, life: 1, hitting: true })) },
  // close-ups, two rows of four
  beams_closeup: { w: 1920, h: 1080, view: [0, 0, 8, 4.5], bg: 1, beams: (t) => NAMES.map((_, i) => { const row = i < 4 ? 1 : -1, x = -8 + 0.6 + (i % 4) * 4.0;
      return { type: i, x0: x, y0: row * 2.25, x1: x + 3.0, y1: row * 2.25, hw: WIDTHS[i] * (i === 7 ? 0.7 : 1.3), t, level: 6, evolved: true, life: 1, hitting: true, muzzleRadius: 0.95, impactRadius: 0.9 }; }) },
  // low-quality fallback
  beams_quality_low: { w: 1920, h: 1080, view: [0, 0, 16, 9], bg: 1, beams: (t) => NAMES.map((_, i) => ({ type: i, x0: column(i, 8, 32), y0: -7.2, x1: column(i, 8, 32), y1: 6.2, hw: WIDTHS[i] * 1.15, t, level: 6, evolved: true, life: 1, hitting: true, quality: 0 })) },
  // against a bright background
  beams_bright_background: { w: 1920, h: 1080, view: [0, 0, 16, 9], bg: 9, beams: (t) => NAMES.map((_, i) => ({ type: i, x0: column(i, 8, 32), y0: -7.2, x1: column(i, 8, 32), y1: 6.2, hw: WIDTHS[i] * 1.15, t, level: 6, evolved: true, life: 1, hitting: true })) },
};
// lifecycle strips: one sheet per beam, eight moments left to right
const STAGES = [
  { label: 'idle', charge: 0.0, fire: 0.0, life: 0.0 },
  { label: 'charge 40%', charge: 0.4, fire: 0.0, life: 0.0 },
  { label: 'charge 100%', charge: 1.0, fire: 0.0, life: 0.0 },
  { label: 'release', charge: 0.0, fire: 1.0, flash: 1.0, life: 0.55, widthMul: 0.45, lenMul: 0.55 },
  { label: 'expansion', charge: 0.0, fire: 1.0, flash: 0.45, life: 1.0, widthMul: 1.3, hitting: true },
  { label: 'sustain', charge: 0.0, fire: 1.0, life: 1.0, hitting: true },
  { label: 'dissipate 45%', charge: 0.0, fire: 0.55, life: 0.8, diss: 0.45 },
  { label: 'dissipate 85%', charge: 0.0, fire: 0.15, life: 0.5, diss: 0.85 },
];
NAMES.forEach((name, i) => {
  sheets['lifecycle_' + name.toLowerCase().replace(/ /g, '_')] = { w: 1920, h: 1080, view: [0, 0, 16, 9], bg: 1, beams: (t) => STAGES.map((s, k) => {
    const x = column(k, 8, 32);
    return { type: i, x0: x, y0: -7.0, x1: x, y1: -7.0 + 13.0 * (s.lenMul || 1), hw: WIDTHS[i] * 1.1 * (s.widthMul || 1), t: t + k * 0.37, level: 5, evolved: true,
      life: s.life, diss: s.diss || 0, charge: s.charge, fire: s.fire, flash: s.flash || 0, hitting: !!s.hitting, muzzleRadius: WIDTHS[i] * 1.1 * 4.2 };
  }) };
});

(async () => {
  for (const [name, sheet] of Object.entries(sheets)) {
    if (ONLY && !ONLY.some(o => name.startsWith(o))) continue;
    await withPage(async page => {
      const quads = [];
      for (const b of sheet.beams(sheet.t === undefined ? 3.21 : sheet.t)) quads.push(...beamQuads(b));
      const url = await page.evaluate(({ FS, sheet, quads }) => {
        CZF.init(sheet.w, sheet.h); CZF.program('beam', FS);
        CZF.begin(sheet.view, [0, 0, 0]);
        CZF.quad('beam', { centre: [sheet.view[0], sheet.view[1]], axisX: [sheet.view[2], 0], axisY: [0, sheet.view[3]], localScale: [sheet.view[2], sheet.view[3]] }, { uPass: 3, uPower: sheet.bg });
        for (const q of quads) CZF.quad('beam', q.q, q.u);
        return CZF.finish({});
      }, { FS, sheet: { w: sheet.w, h: sheet.h, view: sheet.view, bg: sheet.bg }, quads });
      savePng(url, path.join(OUT, name + '.png'));
    });
  }
})().catch(e => { console.error(e.message || e); process.exit(1); });
