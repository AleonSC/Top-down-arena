// Opens out/site in a browser: fails on a page error or on anything in data.json the tree has no node for; saves out/tree.png and out/phone.png.
const { chromium } = require('playwright'), http = require('http'), fs = require('fs'), path = require('path');
const site = path.join(__dirname, 'out/site');
const server = http.createServer((q, r) => {
  try { const f = path.basename(q.url) || 'index.html'; if (f.endsWith('.html')) r.setHeader('Content-Type', 'text/html'); r.end(fs.readFileSync(path.join(site, f))); }
  catch { r.statusCode = 404; r.end(); }
}).listen(0, async () => {
  const browser = await chromium.launch(), bad = [];
  try {
    for (const [name, viewport] of [['tree', { width: 1280, height: 800 }], ['phone', { width: 400, height: 800 }]]) {
      const page = await browser.newPage({ viewport });
      page.on('pageerror', e => bad.push(e.message));
      page.on('console', m => m.text().startsWith('Not in the tree') && bad.push(m.text()));
      await page.goto('http://localhost:' + server.address().port + '/');
      await page.waitForSelector('.n', { timeout: 15000 });
      await page.waitForTimeout(400);
      await page.screenshot({ path: path.join(__dirname, 'out', name + '.png') });
      await page.click('#order [data-v="class"]');  // the other order builds the tree again
      await page.waitForTimeout(200);
    }
  } catch (e) { bad.push(e.message); }
  await browser.close();
  server.close();
  console.log(bad.length ? 'Page check FAILED\n' + bad.join('\n') : 'Page check passed');
  process.exitCode = bad.length ? 1 : 0;
});
