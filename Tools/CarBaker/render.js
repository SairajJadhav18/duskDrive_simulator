// Renders GLB cars to PNG frames with three.js in headless Chromium (Playwright).
// usage: node render.js <models_dir> <out_dir> <jobs.json>
// jobs.json: [{ "id": "rally_coupe_basalto", "tag": "race", "size": 480, "meters": 6, "anchor": 0.2, "pitch": 24, "yaws": [0, 12] }, ...]
const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const [modelsDir, outDir, jobsFile] = process.argv.slice(2);
const jobs = JSON.parse(fs.readFileSync(jobsFile, 'utf8'));
const here = __dirname;
const nodeModules = path.join(here, 'node_modules');
const server = http.createServer((req, res) => {
  const url = decodeURIComponent(req.url.split('?')[0]);
  let p;
  if (url.startsWith('/models/')) p = path.join(modelsDir, path.basename(url));
  else if (url.startsWith('/node_modules/')) p = path.join(nodeModules, url.slice('/node_modules/'.length));
  else p = path.join(here, path.basename(url));
  fs.readFile(p, (e, d) => {
    if (e) { res.writeHead(404); res.end(); return; }
    const t = p.endsWith('.js') ? 'text/javascript' : p.endsWith('.html') ? 'text/html' : 'application/octet-stream';
    res.writeHead(200, { 'Content-Type': t }); res.end(d);
  });
}).listen(8765, async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const page = await browser.newPage();
  await page.goto('http://127.0.0.1:8765/index.html');
  await page.waitForFunction('window.ready === true');
  fs.mkdirSync(outDir, { recursive: true });
  for (const j of jobs) {
    const views = j.yaws.map((y, i) => ({ yaw: y, pitch: j.pitches ? j.pitches[i] : j.pitch }));
    const r = await page.evaluate(([u, v, s, m, a, w, c, rr, ns]) => window.renderCar(u, v, s, m, a, w, c, rr, ns), [`models/${j.id}.glb`, views, j.size, j.meters, j.anchor, j.wheel || null, j.rim || null, !!j.rear, !!j.noshadow]);
    r.frames.forEach((d, i) => fs.writeFileSync(path.join(outDir, `${j.id}_${j.tag}_${i}.png`), Buffer.from(d.split(',')[1], 'base64')));
    fs.writeFileSync(path.join(outDir, `${j.id}.json`), JSON.stringify({ size: r.size }));
    console.log(j.id, j.tag, r.frames.length, 'frames');
  }
  await browser.close(); server.close();
});
