// Renders the twelve procedural world backdrops (Resources/Shaders/CzfBackdrop.hlsl) side by side.
// Preview harness output, NOT Unity output. Palettes come from the content database (the balance tool's
// catalogue, out/catalogue.json) when available; otherwise a neutral placeholder palette is used and the sheet says so.
const fs = require('fs');
const path = require('path');
const { fragment } = require('./glsl');
const { withPage, savePng } = require('./lib/run');
const OUT = path.resolve(process.argv[2] || path.join(__dirname, '..', '..', 'docs', 'preview', 'backdrops'));
const FS = fragment(['CzfCommon.hlsl', 'CzfBackdrop.hlsl'], `
uniform int uStyle; uniform float uT, uScroll, uBright; uniform vec3 uTop, uBottom, uGround, uAccent, uFog;
in vec2 vLocal; out vec4 o;
void main() { o = vec4(czf_backdrop(uStyle, vLocal, uScroll, uT, uTop, uBottom, uGround, uAccent, uFog, 2.0) * uBright, 1.0); }`);
const hex = h => [((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255].map(c => Math.pow(c, 2.2));
// out/catalogue.json:  dotnet run --project Tools/SimTests/Balance -c Release -- catalogue > Tools/Preview/out/catalogue.json
const worldsFile = path.join(__dirname, 'out', 'catalogue.json');
const worlds = fs.existsSync(worldsFile) ? JSON.parse(fs.readFileSync(worldsFile, 'utf8')).worlds : null;
(async () => {
  await withPage(async page => {
    const quads = [];
    for (let i = 0; i < 12; i++) {
      const w = worlds ? worlds[i] : { skyTop: 0x244a7a, skyBottom: 0x10243f, ground: 0x2f6b46, accent: 0xff9a1f, fog: 0xbfe6ff };
      const col = i % 6, row = Math.floor(i / 6);
      quads.push({ q: { centre: [-13.5 + col * 5.4, 4.6 - row * 9.2], axisX: [2.55, 0], axisY: [0, 4.5], localScale: [4.5, 8] },
        u: { uStyle: i, uT: 12.3, uScroll: 37.0 + i * 11.0, uBright: 1.0, uTop: hex(w.skyTop), uBottom: hex(w.skyBottom), uGround: hex(w.ground), uAccent: hex(w.accent), uFog: hex(w.fog) } });
    }
    const url = await page.evaluate(({ FS, quads }) => {
      CZF.init(1920, 1080); CZF.program('b', FS); CZF.begin([0, 0, 16.2, 9.2], [0, 0, 0]);
      for (const q of quads) CZF.quad('b', q.q, q.u);
      return CZF.finish({ bloom: 0.3, vignette: 0.0 });
    }, { FS, quads });
    savePng(url, path.join(OUT, worlds ? 'backdrops.png' : 'backdrops_placeholder_palette.png'));
  });
})().catch(e => { console.error(e.message || e); process.exit(1); });
