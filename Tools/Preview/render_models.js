#!/usr/bin/env node
/*
 * CAPYBARA Space Force — contact sheets of the procedural models.
 *
 *   dotnet run -c Release --project Tools/Bake/Bake.csproj -- models Tools/Preview/out/models
 *   (cd Tools/Preview && npm install && node render_models.js --data out/models --out ../../docs/preview/models)
 *
 * This is a preview harness (three.js in headless Chromium via the pre-installed Playwright), not
 * the game and not Unity output. It mimics the game's viewpoint and toon look closely enough to
 * judge silhouettes, colour blocking and readability.
 */
const fs = require('fs');
const path = require('path');
const http = require('http');
const { chromium } = require('playwright');

function arg(name, fallback) {
  const i = process.argv.indexOf('--' + name);
  return i >= 0 && i + 1 < process.argv.length ? process.argv[i + 1] : fallback;
}

const dataDir = path.resolve(arg('data', path.join(__dirname, 'out', 'models')));
const outDir = path.resolve(arg('out', path.join(__dirname, '..', '..', 'docs', 'preview', 'models')));
const only = arg('only', null);
const pick = arg('pick', null);   // comma-separated substrings of model ids: renders just those to pick.png (for look-dev iterations)

// Which groups go on which sheet. "view" overrides the per-model view baked into index.json.
const SHEETS = [
  { file: 'aircraft', title: 'Player aircraft — game view (camera pitched 25° towards the nose), default skin, default pilot bust mounted', groups: ['aircraft'], cols: 4, cell: 330 },
  { file: 'aircraft_hangar', title: 'Player aircraft — hangar three-quarter view', groups: ['aircraft'], cols: 4, cell: 330, view: 'hero' },
  { file: 'pilots', title: 'Capybara pilots — full figures, three-quarter view', groups: ['pilots'], cols: 5, cell: 300, view: 'hero' },
  { file: 'pilots_busts', title: 'Capybara pilot busts — game view (as seen in the cockpit), then three-quarter view', groups: ['busts', 'busts_hero'], cols: 7, cell: 210 },
  { file: 'enemies_content', title: 'Enemies in the content database — game view (turned to face down the screen)', groups: ['enemies'], cols: 7, cell: 210, perSheet: 49 },
  { file: 'enemies_keywords', title: 'Enemy keyword layer: made-up <kind>_<theme> ids and fallbacks — game view', groups: ['enemy_keywords'], cols: 8, cell: 180, perSheet: 64 },
  { file: 'bosses', title: 'Bosses — body + modules per phase, game view (facing down the screen)', groups: ['bosses'], cols: 4, cell: 330, perSheet: 24 },
  { file: 'bosses_unknown', title: 'Boss keyword layer and fallbacks: made-up and unknown boss ids (phase 2, three stock modules) — game view', groups: ['bosses_unknown'], cols: 4, cell: 330 },
  { file: 'boss_modules', title: 'Boss modules — game view', groups: ['boss_modules'], cols: 8, cell: 170, perSheet: 64 },
  { file: 'pickups_props', title: 'Pickups, orbiters and scenery props', groups: ['pickups', 'orbiters'], cols: 9, cell: 150 },
  { file: 'props', title: 'Scenery props per world (variants 0–7) — game view', groups: ['props'], cols: 8, cell: 180, perSheet: 64 }
];

const MIME = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.czfm': 'application/octet-stream' };

function serve() {
  const server = http.createServer((req, res) => {
    const url = decodeURIComponent(req.url.split('?')[0]);
    let file;
    if (url === '/' || url === '/viewer.html') file = path.join(__dirname, 'viewer.html');
    else if (url === '/three.module.js') file = path.join(__dirname, 'node_modules', 'three', 'build', 'three.module.js');
    else if (url.startsWith('/data/')) file = path.join(dataDir, path.basename(url));
    if (!file || !fs.existsSync(file)) { res.writeHead(404); res.end('not found'); return; }
    res.writeHead(200, { 'Content-Type': MIME[path.extname(file)] || 'application/octet-stream' });
    fs.createReadStream(file).pipe(res);
  });
  return new Promise(resolve => server.listen(0, '127.0.0.1', () => resolve(server)));
}

(async () => {
  const index = JSON.parse(fs.readFileSync(path.join(dataDir, 'index.json'), 'utf8'));
  fs.mkdirSync(outDir, { recursive: true });
  const server = await serve();
  const port = server.address().port;
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const page = await browser.newPage({ viewport: { width: 800, height: 600 } });
  page.on('console', m => { if (m.type() === 'error') console.error('[page]', m.text()); });
  page.on('pageerror', e => console.error('[page error]', e.message));
  await page.goto('http://127.0.0.1:' + port + '/viewer.html');
  await page.waitForFunction('window.viewerReady === true', null, { timeout: 30000 });
  console.log('WebGL renderer:', await page.evaluate(() => window.glInfo()));

  const written = [];
  if (pick) {
    const wanted = pick.split(',');
    const items = index.models.filter(m => wanted.some(w => (m.group + ':' + m.id).includes(w)));
    const title = 'Selected models (' + pick + ')   — preview harness render (three.js / SwiftShader), not Unity';
    const dataUrl = await page.evaluate(spec => window.renderSheet(spec), { title, cols: Math.min(5, Math.max(1, items.length)), cell: 300, view: arg('view', null), items });
    fs.writeFileSync(path.join(outDir, 'pick.png'), Buffer.from(dataUrl.split(',')[1], 'base64'));
    console.log('wrote', path.join(outDir, 'pick.png'), '(' + items.length + ' models)');
    await browser.close();
    server.close();
    return;
  }
  for (const sheet of SHEETS) {
    if (only && !only.split(',').includes(sheet.file)) continue;
    let items = [];
    for (const g of sheet.groups) items = items.concat(index.models.filter(m => m.group === g));
    if (items.length === 0) continue;
    const per = sheet.perSheet || items.length;
    const pages = Math.ceil(items.length / per);
    for (let p = 0; p < pages; p++) {
      const slice = items.slice(p * per, (p + 1) * per);
      const name = sheet.file + (pages > 1 ? '_' + (p + 1) : '') + '.png';
      const title = sheet.title + (pages > 1 ? '  [' + (p + 1) + '/' + pages + ']' : '') + '   — preview harness render (three.js / SwiftShader), not Unity';
      const dataUrl = await page.evaluate(spec => window.renderSheet(spec), { title, cols: sheet.cols, cell: sheet.cell, view: sheet.view || null, items: slice });
      fs.writeFileSync(path.join(outDir, name), Buffer.from(dataUrl.split(',')[1], 'base64'));
      written.push(name);
      console.log('wrote', path.join(outDir, name), '(' + slice.length + ' models)');
    }
  }
  await browser.close();
  server.close();
  if (written.length === 0) { console.error('nothing rendered'); process.exit(1); }
})().catch(e => { console.error(e); process.exit(1); });
