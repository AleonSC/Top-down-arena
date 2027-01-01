// Builds a small pick page (generated clips) and drives it in a browser with a stand-in db: picks, notes, the chain
// builder, saving, reloading and playback. Needs ffmpeg and Playwright. Usage: node Tools/PickPage/check.js
// Screenshots: Tools/PickPage/out/check/desktop.png and phone.png.
const { chromium } = require('playwright'), http = require('http'), fs = require('fs'), path = require('path');
const { execFileSync, spawnSync } = require('child_process');

const work = path.join(__dirname, 'out/check'), site = path.join(work, 'site');
fs.rmSync(work, { recursive: true, force: true });
fs.mkdirSync(work, { recursive: true });
const clip = (name, color) => execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'lavfi', '-i', `color=c=${color}:s=270x140:r=30:d=0.4`,
  '-c:v', 'libvpx-vp9', '-pix_fmt', 'yuv420p', path.join(work, name + '.webm')]);  // (webm: the test browser has no H.264)
const card = (id, color, more) => { clip(id, color); return Object.assign({ id, name: id.toUpperCase(), what: 'What ' + id + ' does.', chips: ['12'], file: id + '.webm' }, more); };
execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'lavfi', '-i', 'color=c=teal:s=270x140', '-frames:v', '1', path.join(work, 'pose.png')]);
const spec = {
  title: 'Check <page>', intro: 'Intro.', note: 'Nothing is real.', order: ['today', 'chain-valor', 'alt', 'extra'],
  sections: [
    { id: 'alt', title: 'Switch: pick one', short: 'Switch', pick: 'one', cards: [card('plant', 'red'), card('vault', 'blue')] },
    { id: 'extra', title: 'Extras: add any', pick: 'any', cards: [card('halo', 'yellow'), card('seal', 'green')] },
    { id: 'today', title: 'Today', pick: 'none', cards: [card('now', 'gray')] },
  ],
  chains: [{ id: 'valor', title: 'Valor chain', short: 'Valor', max: 5, today: ['cut', 'bash', 'cut'],
    moves: [card('cut', 'white'), card('bash', 'orange'), card('spin', 'purple'), card('rising', 'pink', { replaces: 'bash', new: true }),
      { id: 'pose', name: 'POSE', file: 'pose.png' }] }],
};
fs.writeFileSync(path.join(work, 'spec.json'), JSON.stringify(spec));
const build = f => spawnSync('python3', [path.join(__dirname, 'build.py'), f, site], { encoding: 'utf8' });

const bad = [];
const ok = (cond, what) => { if (!cond) bad.push(what); };

// A spec with mistakes is refused, and says which.
fs.writeFileSync(path.join(work, 'bad.json'), JSON.stringify({ title: 'x', order: ['c'], chains: [{ id: 'c', title: 'c', today: ['gone'], moves: [{ id: 'cut', name: 'Cut', file: 'none.webm', replaces: 'cut' }] }] }));
const refused = build(path.join(work, 'bad.json'));
ok(refused.status !== 0 && /gone/.test(refused.stderr) && /none\.webm/.test(refused.stderr) && /replaces/.test(refused.stderr) && /order/.test(refused.stderr), 'a bad spec builds, or says too little: ' + refused.stderr);
const made = build(path.join(work, 'spec.json'));
if (made.status !== 0) { console.log('Pick page check FAILED\n' + made.stderr); process.exit(1); }

ok(fs.existsSync(path.join(site, 'pose.webm')), 'a still in a chain is not made a clip');

const TYPES = { '.html': 'text/html; charset=utf-8', '.webm': 'video/webm', '.jpg': 'image/jpeg' };
const server = http.createServer((q, r) => {
  try { const f = path.basename(q.url) || 'index.html'; r.setHeader('Content-Type', TYPES[path.extname(f)] || 'text/plain'); r.end(fs.readFileSync(path.join(site, f))); }
  catch { r.statusCode = 404; r.end(); }
}).listen(0, async () => {
  const browser = await chromium.launch(), store = {};
  try {
    const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
    page.on('pageerror', e => bad.push('page error: ' + e.message));
    await page.exposeFunction('dbSet', (p, d) => { store[p] = d; });
    await page.exposeFunction('dbAll', c => Object.entries(store).filter(([p]) => p.startsWith(c + '/')).map(([p, d]) => [p.slice(c.length + 1), d]));
    await page.addInitScript(() => {
      window.claude = { use: async n => n === 'db' ? {
        doc: p => ({ set: async d => window.dbSet(p, JSON.parse(JSON.stringify(d))) }),
        collection: c => ({ onSnapshot: cb => { window.dbAll(c).then(all => cb({ docs: all.map(([id, d]) => ({ id, data: () => d })) })); return () => {}; } }),
      } : n === 'comments' ? { openComposer: async () => { window.composed = true; } } : null };
    });
    const url = 'http://localhost:' + server.address().port + '/';
    await page.goto(url);
    const heads = (await page.$$eval('#body > h2', h => h.map(x => x.textContent))).join();
    ok(heads === 'Today,Valor chain,Switch: pick one,Extras: add any', 'the parts are out of order: ' + heads);
    const settle = () => page.waitForTimeout(150);
    const press = async sel => { await page.click(sel); await settle(); };
    const steps = () => page.$$eval('#chain-valor .steps button', b => b.map(x => x.dataset.move));
    const is = async (want, what) => { const got = await steps(); ok(got.join() === want, `${what}: ${got} (want ${want})`); };
    const pick = id => `#card-${id} .row button >> nth=0`;

    ok(await page.textContent('h1') === 'Check <page>', 'the title is not shown as written');
    await press(pick('plant'));
    await press(pick('vault'));
    ok(store['picks/plant'].pick === false && store['picks/vault'].pick === true, 'pick one keeps two picked');
    await press(pick('halo'));
    await press(pick('seal'));
    ok(store['picks/halo'].pick && store['picks/seal'].pick, 'add any keeps only one');
    await page.fill('#note-halo', 'bigger');
    await page.waitForTimeout(900);
    ok(store['picks/halo'].note === 'bigger', 'a note is not saved');
    ok(await page.$('#card-now .row') === null, 'a compare card has a pick button');
    await press('#card-plant .row button >> nth=1');
    ok(await page.evaluate(() => window.composed === true), 'Comment opens no composer');

    await is('cut,bash,cut', 'the chain starts as today');
    await press(pick('rising'));
    await is('cut,rising,cut,rising', 'adding a move that takes a place');
    await page.waitForTimeout(600);
    const edited = await page.$eval('#chain-valor video.front', v => v.duration);
    ok(Math.abs(edited - 1.6) < 0.1, 'an edited chain is not joined anew: ' + edited);
    await press(pick('bash'));
    await is('cut,bash,cut,bash,bash', 'adding the old move back');
    ok(await page.isDisabled(pick('spin')), 'a full chain still takes a move');
    await press('#chain-valor .steps li:nth-child(2) button');
    await press(pick('spin'));
    await is('cut,spin,cut,bash,bash', 'putting a move at a step');
    await press('#chain-valor .steps li:nth-child(2) button');
    await press('#chain-valor button[aria-label="Move step earlier"]');
    await is('spin,cut,cut,bash,bash', 'moving a step');
    await press('#chain-valor button:text-is("Remove")');
    await is('cut,cut,bash,bash', 'removing the selected step');
    await press('#chain-valor button:text-is("Remove")');
    await is('cut,cut,bash', 'removing the last step');
    ok(store['picks/chain-valor'].chain.join() === 'cut,cut,bash', 'the chain is not saved');
    ok(/Switch: VAULT/.test(await page.textContent('#sum')) && /Valor: 3 steps/.test(await page.textContent('#sum')), 'the summary: ' + await page.textContent('#sum'));

    await page.reload();
    await page.waitForTimeout(500);
    await is('cut,cut,bash', 'after a reload');
    ok(await page.getAttribute(pick('vault'), 'aria-pressed') === 'true' && await page.inputValue('#note-halo') === 'bigger', 'picks or notes lost on reload');

    // The chain is one stream: its length is its clips together, with no hole between them.
    await page.locator('#chain-valor .screen').scrollIntoViewIfNeeded();
    await page.waitForTimeout(600);
    const stream = () => page.$eval('#chain-valor video.front', v => ({ joined: v.src.startsWith('blob:'), length: v.duration, parts: v.buffered.length }));
    const one = await stream();
    ok(one.joined && one.parts === 1 && Math.abs(one.length - 1.2) < 0.1, 'the chain is not one joined stream: ' + JSON.stringify(one));

    // Playback walks the chain.
    const seen = new Set();
    for (let i = 0; i < 30 && seen.size < 3; i++) { seen.add((await page.textContent('#chain-valor .now')).split('/')[0]); await page.waitForTimeout(150); }
    ok(seen.size === 3, 'the chain does not play through: saw steps ' + [...seen]);
    await press('#pause');
    const held = await page.textContent('#chain-valor .now');
    await page.waitForTimeout(1200);
    ok(await page.textContent('#chain-valor .now') === held, 'Pause does not hold the chain');
    await press('#pause');
    await press('#chain-valor button:text-is("Today\'s chain")');
    await is('cut,bash,cut', 'back to today');

    await page.screenshot({ path: path.join(work, 'desktop.png') });
    const old = await browser.newPage();
    old.on('pageerror', e => bad.push('page error without Media Source: ' + e.message));
    await old.addInitScript(() => { delete window.MediaSource; delete window.ManagedMediaSource; });
    await old.goto(url);
    await old.locator('#chain-valor .screen').scrollIntoViewIfNeeded();
    const steps1 = new Set();
    for (let i = 0; i < 30 && steps1.size < 3; i++) { steps1.add((await old.textContent('#chain-valor .now')).split('/')[0]); await old.waitForTimeout(150); }
    ok(steps1.size === 3, 'without Media Source the chain does not play through: saw steps ' + [...steps1]);
    await old.close();
    await page.setViewportSize({ width: 400, height: 800 });
    await page.locator('#card-spin').scrollIntoViewIfNeeded();
    await page.waitForTimeout(400);
    const [wide, top] = await page.evaluate(() => [document.documentElement.scrollWidth, document.querySelector('#chain-valor .screen').getBoundingClientRect().top]);
    ok(wide <= 400, 'the phone page scrolls sideways: ' + wide);
    ok(top >= 0 && top < 200, 'the chain player scrolls away on a phone: top ' + top);
    await page.screenshot({ path: path.join(work, 'phone.png') });
  } catch (e) { bad.push(e.message); }
  await browser.close();
  server.close();
  console.log(bad.length ? 'Pick page check FAILED\n' + bad.join('\n') : 'Pick page check passed');
  process.exitCode = bad.length ? 1 : 0;
});
