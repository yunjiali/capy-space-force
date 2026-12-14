// Node-side helper: opens headless Chromium, injects the HDR renderer and runs a render function in the page.
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

async function withPage(fn) {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  const errors = [];
  page.on('pageerror', e => errors.push(String(e)));
  page.on('console', m => { if (/GPU stall due to ReadPixels/.test(m.text())) return; if (m.type() === 'error' || m.type() === 'warning') errors.push(m.text()); else console.log('[page]', m.text()); });
  await page.setContent('<html><body style="margin:0;background:#000"></body></html>');
  await page.addScriptTag({ content: fs.readFileSync(path.join(__dirname, 'hdr.js'), 'utf8') });
  try { await fn(page); } finally { await browser.close(); }
  if (errors.length) { console.error(errors.join('\n')); process.exitCode = 1; }
}

function savePng(dataUrl, file) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, Buffer.from(dataUrl.split(',')[1], 'base64'));
  console.log('wrote', path.relative(process.cwd(), file));
}

module.exports = { withPage, savePng };
