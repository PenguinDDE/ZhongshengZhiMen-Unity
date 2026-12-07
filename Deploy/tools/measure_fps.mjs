// 《众生之门》WebGL 实机帧率测量（用真实 GPU，非 SwiftShader）
// 用法： node measure_fps.mjs --root "<Build/WebGL>" [--port 8100] [--seconds 10] [--shot fps.png]
// 说明：启动一个「屏幕外」的 Chrome 窗口（--window-position=-3200,0），所以不会挡你的桌面，
//       但它用的是真实 GPU，量出来的帧率才可信。测的是页面 rAF 间隔 = Unity 的主循环节奏。
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { spawn } from 'node:child_process';

const argv = process.argv.slice(2);
const arg = (n, d) => { const i = argv.indexOf('--' + n); return i >= 0 && argv[i + 1] ? argv[i + 1] : d; };
const ROOT = path.resolve(arg('root', '.'));
const PORT = parseInt(arg('port', '8100'), 10);
const SECONDS = parseInt(arg('seconds', '10'), 10);
const OUT = arg('shot', 'fps.png');
const W = parseInt(arg('w', '1600'), 10), H = parseInt(arg('h', '900'), 10);
const CHROME = arg('chrome', 'C:/Program Files/Google/Chrome/Application/chrome.exe');
const PROFILE = path.join(process.env.TEMP || '.', 'zs-fps-' + Date.now());

const MIME = { '.html': 'text/html; charset=utf-8', '.js': 'application/javascript; charset=utf-8', '.wasm': 'application/wasm', '.json': 'application/json; charset=utf-8' };
const mimeOf = f => MIME[path.extname(f).toLowerCase()] || 'application/octet-stream';

const server = http.createServer((req, res) => {
  const rel = decodeURIComponent((req.url || '/').split('?')[0]).replace(/^\/+/, '') || 'index.html';
  const full = path.join(ROOT, path.normalize(rel));
  const acc = req.headers['accept-encoding'] || '';
  let file = null, enc = null;
  if (fs.existsSync(full) && fs.statSync(full).isFile()) file = full;
  else if (acc.includes('br') && fs.existsSync(full + '.br')) { file = full + '.br'; enc = 'br'; }
  if (!file) return res.writeHead(404).end('404');
  const st = fs.statSync(file);
  const h = { 'Content-Type': mimeOf(full), 'Content-Length': st.size, 'Cache-Control': full.endsWith('.html') ? 'no-cache' : 'public, max-age=31536000' };
  if (enc) h['Content-Encoding'] = enc;
  res.writeHead(200, h);
  fs.createReadStream(file).pipe(res);
});

const sleep = ms => new Promise(r => setTimeout(r, ms));
const chrome = spawn(CHROME, [
  '--window-position=-3200,0', `--window-size=${W},${H}`, '--no-first-run', '--no-default-browser-check',
  '--disable-extensions', '--mute-audio', '--user-data-dir=' + PROFILE,
  '--remote-debugging-port=9334', '--autoplay-policy=no-user-gesture-required',
  '--disable-backgrounding-occluded-windows', '--disable-renderer-backgrounding',
  '--disable-features=CalculateNativeWinOcclusion', '--disable-frame-rate-limit',
  'about:blank',
], { stdio: 'ignore' });

async function wsUrl() {
  for (let i = 0; i < 60; i++) {
    try {
      const list = await (await fetch('http://127.0.0.1:9334/json/list')).json();
      const p = list.find(t => t.type === 'page');
      if (p) return p.webSocketDebuggerUrl;
    } catch { }
    await sleep(500);
  }
  throw new Error('chrome 未就绪');
}

function client(u) {
  const ws = new WebSocket(u); let id = 0; const pend = new Map();
  const ready = new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
  ws.onmessage = e => { const m = JSON.parse(e.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
  return {
    ready,
    send(method, params = {}) { const i = ++id; ws.send(JSON.stringify({ id: i, method, params })); return new Promise(r => pend.set(i, r)); },
    close() { try { ws.close(); } catch { } },
  };
}

const out = { root: ROOT, window: `${W}x${H}`, seconds: SECONDS };
try {
  await new Promise(r => server.listen(PORT, r));
  const c = client(await wsUrl());
  await c.ready;
  await c.send('Runtime.enable');
  await c.send('Page.enable');
  await c.send('Emulation.setDeviceMetricsOverride', { width: W, height: H, deviceScaleFactor: 1, mobile: false });
  await c.send('Page.navigate', { url: `http://127.0.0.1:${PORT}/index.html` });

  const t0 = Date.now();
  while (Date.now() - t0 < 300000) {
    await sleep(3000);
    const r = await c.send('Runtime.evaluate', { expression: `!!(window.unityInstance)`, returnByValue: true });
    if (r.result?.result?.value) break;
  }
  await sleep(2500);
  await c.send('Runtime.evaluate', { expression: `(document.getElementById('zs-enter')||{click(){}}).click()`, returnByValue: true });
  await sleep(8000); // 标题界面渲染稳定

  // 点“踏入众生之门”按钮进入世界（Unity UI 需要先 mouseMoved 更新指针位置，再 press/release）
  const bx = Math.round(W * 0.15), by = Math.round(H * 0.578);
  for (let i = 0; i < 3; i++) {
    await c.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: bx, y: by, buttons: 0 });
    await sleep(300);
    await c.send('Input.dispatchMouseEvent', { type: 'mousePressed', x: bx, y: by, button: 'left', clickCount: 1, buttons: 1 });
    await sleep(120);
    await c.send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: bx, y: by, button: 'left', clickCount: 1, buttons: 0 });
    await sleep(3500);
  }
  await sleep(20000); // 进入世界、加载 LOD、物理稳定

  const probe = await c.send('Runtime.evaluate', {
    expression: `new Promise(function(res){
      var t=[],last=performance.now(),t0=performance.now(),done=false;
      function finish(){ if(done)return; done=true;
        res(JSON.stringify({frames:t.length, sum:(last-t0), elapsed:(performance.now()-t0)})); }
      setTimeout(finish, ${SECONDS * 1000 + 8000});   // 兜底：rAF 被节流也不会卡死
      function f(){var n=performance.now();t.push(n-last);last=n;
        if(n-t0 < ${SECONDS * 1000}) requestAnimationFrame(f);
        else finish();}
      requestAnimationFrame(f);})`,
    awaitPromise: true, returnByValue: true,
  });
  const raw = JSON.parse(probe.result.result.value);
  out.frames = raw.frames;
  if (raw.frames > 2 && raw.sum > 0) {
    const fps = raw.frames / (raw.sum / 1000);
    out.avgFps = Math.round(fps * 10) / 10;
    out.frameMs = Math.round((raw.sum / raw.frames) * 100) / 100;
  } else {
    out.avgFps = -1;
    out.note = 'rAF 被浏览器节流（窗口不可见），无法测量；请用窗口模式重试';
  }

  const gpu = await c.send('Runtime.evaluate', {
    expression: `(function(){try{var c=document.createElement('canvas');var g=c.getContext('webgl2');var e=g.getExtension('WEBGL_debug_renderer_info');
      return e? g.getParameter(e.UNMASKED_RENDERER_WEBGL):'unknown';}catch(x){return 'err';}})()`,
    returnByValue: true,
  });
  out.renderer = gpu.result?.result?.value;

  const shot = await c.send('Page.captureScreenshot', { format: 'png' });
  if (shot.result?.data) { fs.writeFileSync(OUT, Buffer.from(shot.result.data, 'base64')); out.screenshot = path.resolve(OUT); }
  c.close();
} catch (e) {
  out.error = e.message;
} finally {
  try { server.close(); } catch { }
  try { chrome.kill(); } catch { }
  try { fs.rmSync(PROFILE, { recursive: true, force: true }); } catch { }
  console.log(JSON.stringify(out, null, 2));
}
