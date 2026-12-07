// 《众生之门》WebGL 自动化验收脚本（Node 20+，零第三方依赖，走 Chrome DevTools Protocol）
//
// 用法：
//   node verify_webgl.mjs --root "C:\...\Build\WebGL" --port 8099 --wait 240 --out shot.png
//
// 它做四件事：
//   1) 起一个和 NAS 同规则的静态服务器（.br 协商 + application/wasm）
//   2) 无头 Chrome 打开 index.html，收集 console / 未捕获异常 / 失败请求
//   3) 等到 ZS_Bridge 的 onGameReady 事件（或超时），点一下画面进世界
//   4) 截图 + 输出 JSON 验收报告
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { spawn } from 'node:child_process';

const argv = process.argv.slice(2);
function arg(name, def) {
  const i = argv.indexOf('--' + name);
  return i >= 0 && argv[i + 1] ? argv[i + 1] : def;
}
const ROOT = path.resolve(arg('root', '.'));
const PORT = parseInt(arg('port', '8099'), 10);
const WAIT = parseInt(arg('wait', '240'), 10) * 1000;
const OUT = arg('out', 'webgl_verify.png');
const CHROME = arg('chrome', 'C:/Program Files/Google/Chrome/Application/chrome.exe');
const MOBILE = argv.includes('--mobile');
const PROFILE = path.join(process.env.TEMP || '.', 'zs-verify-profile-' + Date.now());

const MIME = {
  '.html': 'text/html; charset=utf-8', '.js': 'application/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8', '.json': 'application/json; charset=utf-8',
  '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.mem': 'application/octet-stream',
  '.unityweb': 'application/octet-stream', '.png': 'image/png', '.jpg': 'image/jpeg', '.ico': 'image/x-icon',
};
const mimeOf = f => MIME[path.extname(f).toLowerCase()] || 'application/octet-stream';

const server = http.createServer((req, res) => {
  const rel = decodeURIComponent((req.url || '/').split('?')[0]).replace(/^\/+/, '') || 'index.html';
  const full = path.join(ROOT, path.normalize(rel));
  const accept = req.headers['accept-encoding'] || '';
  let file = null, enc = null;
  if (fs.existsSync(full) && fs.statSync(full).isFile()) file = full;
  else if (accept.includes('br') && fs.existsSync(full + '.br')) { file = full + '.br'; enc = 'br'; }
  else if (accept.includes('gzip') && fs.existsSync(full + '.gz')) { file = full + '.gz'; enc = 'gzip'; }
  if (!file) { res.writeHead(404).end('404 ' + rel); return; }
  const st = fs.statSync(file);
  const h = {
    'Content-Type': mimeOf(full), 'Content-Length': st.size,
    'Cache-Control': full.endsWith('.html') ? 'no-cache' : 'public, max-age=31536000, immutable',
  };
  if (enc) { h['Content-Encoding'] = enc; h['Vary'] = 'Accept-Encoding'; }
  res.writeHead(200, h);
  fs.createReadStream(file).pipe(res);
});

const report = {
  startedAt: new Date().toISOString(), root: ROOT,
  consoleErrors: [], consoleWarnings: [], exceptions: [], failedRequests: [], logs: [],
  gameReady: false, progress: 0, screenshot: null, ok: false, notes: [],
};

const chrome = spawn(CHROME, [
  '--headless=new', '--disable-gpu-sandbox', '--enable-unsafe-swiftshader',
  '--use-angle=swiftshader', '--no-first-run', '--no-default-browser-check',
  '--disable-extensions', '--mute-audio', '--window-size=1600,900',
  '--user-data-dir=' + PROFILE,
  '--remote-debugging-port=9333',
  '--autoplay-policy=no-user-gesture-required',
  'about:blank',
], { stdio: 'ignore' });

const sleep = ms => new Promise(r => setTimeout(r, ms));

async function cdpTarget() {
  for (let i = 0; i < 60; i++) {
    try {
      const r = await fetch('http://127.0.0.1:9333/json/list');
      const list = await r.json();
      const page = list.find(t => t.type === 'page');
      if (page) return page.webSocketDebuggerUrl;
    } catch { }
    await sleep(500);
  }
  throw new Error('无法连接 Chrome 调试端口');
}

function makeClient(wsUrl) {
  const ws = new WebSocket(wsUrl);
  let id = 0;
  const pending = new Map();
  const handlers = new Map();
  const ready = new Promise((res, rej) => {
    ws.onopen = () => res();
    ws.onerror = e => rej(e);
  });
  ws.onmessage = ev => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); return; }
    const h = handlers.get(msg.method);
    if (h) h(msg.params);
  };
  return {
    ready,
    send(method, params = {}) {
      const mid = ++id;
      ws.send(JSON.stringify({ id: mid, method, params }));
      return new Promise(res => pending.set(mid, res));
    },
    on(method, fn) { handlers.set(method, fn); },
    close() { try { ws.close(); } catch { } },
  };
}

try {
  await new Promise(res => server.listen(PORT, res));
  report.notes.push(`静态服务器 http://127.0.0.1:${PORT}/`);

  const wsUrl = await cdpTarget();
  const c = makeClient(wsUrl);
  await c.ready;

  c.on('Runtime.consoleAPICalled', p => {
    const text = (p.args || []).map(a => a.value ?? a.description ?? '').join(' ');
    if (p.type === 'error') report.consoleErrors.push(text);
    else if (p.type === 'warning') report.consoleWarnings.push(text);
    else report.logs.push(p.type + ': ' + text.slice(0, 400));
  });
  c.on('Runtime.exceptionThrown', p => {
    report.exceptions.push((p.exceptionDetails?.exception?.description || p.exceptionDetails?.text || '').slice(0, 800));
  });
  c.on('Network.loadingFailed', p => {
    if (p.type === 'Other' || p.type === 'Fetch' || p.type === 'XHR' || p.type === 'Script')
      report.failedRequests.push(`${p.errorText} ${p.blockedReason || ''} (${p.type})`);
  });
  c.on('Network.responseReceived', p => {
    const u = p.response.url;
    if (/\.(wasm|data\.br|data)$/.test(u)) report.notes.push(`200 ${p.response.status} ${path.basename(u)} ${(p.response.encodedDataLength / 1048576).toFixed(1)}MB`);
  });

  await c.send('Runtime.enable');
  await c.send('Network.enable');
  await c.send('Page.enable');
  if (MOBILE) {
    // 模拟中高端 Android 手机：UA + 触控点 + 412x915 DPR2.625
    await c.send('Network.setUserAgentOverride', {
      userAgent: 'Mozilla/5.0 (Linux; Android 13; SM-S918B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Mobile Safari/537.36',
      platform: 'Linux armv8l',
    });
    if (!argv.includes('--no-touch'))
      await c.send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 });
    // 横屏：游戏官方推荐手机横屏
    await c.send('Emulation.setDeviceMetricsOverride', { width: 915, height: 412, deviceScaleFactor: 2.625, mobile: true });
    report.notes.push('移动端模拟：915x412 横屏 DPR2.625 + touch(5) + Android UA');
  } else {
    await c.send('Emulation.setDeviceMetricsOverride', { width: 1600, height: 900, deviceScaleFactor: 1, mobile: false });
  }

  const VW = MOBILE ? 412 : 1600, VH = MOBILE ? 915 : 900;

  await c.send('Page.navigate', { url: `http://127.0.0.1:${PORT}/index.html` });

  const t0 = Date.now();
  let lastProgress = 0;
  while (Date.now() - t0 < WAIT) {
    await sleep(3000);
    const r = await c.send('Runtime.evaluate', {
      expression: `(function(){var b=window.ZS_Bridge||{};var el=document.getElementById('zs-percent');
        return JSON.stringify({ready: window.__zsReady===true, pct: el?el.textContent:'', stage:(document.getElementById('zs-stage')||{}).textContent||'',
        hasInstance: !!window.unityInstance, canvas: (function(){var c=document.getElementById('unity-canvas');return c?c.width+'x'+c.height:'none'})()});})()`,
      returnByValue: true,
    });
    try {
      const v = JSON.parse(r.result.result.value);
      const pct = parseInt(v.pct) || 0;
      if (pct !== lastProgress) { lastProgress = pct; report.notes.push(`进度 ${pct}% ${v.stage}`); }
      report.progress = pct;
      if (v.hasInstance && !report.gameReady) {
        report.gameReady = true;
        // 等「点击进入」遮罩真正显示后再点，避免点到加载遮罩上
        await sleep(2500);
        const clicked = await c.send('Runtime.evaluate', {
          expression: `(function(){var b=document.getElementById('zs-enter');if(!b)return 'no-button';
            var r=b.getBoundingClientRect();if(r.width<2)return 'hidden';
            b.click();return 'clicked ' + Math.round(r.x+r.width/2) + ',' + Math.round(r.y+r.height/2);})()`,
          returnByValue: true,
        });
        report.notes.push('点击进入: ' + (clicked.result?.result?.value ?? 'unknown'));
        await sleep(6000);
        // 再点「踏入众生之门」进入世界
        if (MOBILE) {
          // 手机横屏布局：先试真实触摸，再补鼠标点击（部分环境 Unity 只吃其一）
          const taps = [[0.148, 0.536], [0.5, 0.62], [0.28, 0.72]];
          for (const [fx, fy] of taps) {
            const x = Math.round(915 * fx), y = Math.round(412 * fy);
            await c.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y, id: 1, radiusX: 8, radiusY: 8, force: 1 }] });
            await sleep(90);
            await c.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
            await sleep(600);
            await c.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y, buttons: 0 });
            await sleep(200);
            await c.send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1, buttons: 1 });
            await sleep(90);
            await c.send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1, buttons: 0 });
            await sleep(2500);
          }
        } else {
          const bx = Math.round(VW * 0.15), by = Math.round(VH * 0.578);
          for (let i = 0; i < 3; i++) {
            await c.send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: bx, y: by, buttons: 0 });
            await sleep(250);
            await c.send('Input.dispatchMouseEvent', { type: 'mousePressed', x: bx, y: by, button: 'left', clickCount: 1, buttons: 1 });
            await sleep(110);
            await c.send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: bx, y: by, button: 'left', clickCount: 1, buttons: 0 });
            await sleep(3000);
          }
        }
        await sleep(25000);
        const state = await c.send('Runtime.evaluate', {
          expression: `JSON.stringify({tools:document.getElementById('zs-tools').classList.contains('show'),
            loadingHidden:document.getElementById('zs-loading').classList.contains('hide'),
            gate:document.getElementById('zs-gate').classList.contains('show')})`,
          returnByValue: true,
        });
        report.notes.push('进入后状态: ' + state.result?.result?.value);
        break;
      }
    } catch { }
  }

  const shot = await c.send('Page.captureScreenshot', { format: 'png' });
  if (shot.result?.data) {
    fs.writeFileSync(OUT, Buffer.from(shot.result.data, 'base64'));
    report.screenshot = path.resolve(OUT);
  }

  const stats = await c.send('Runtime.evaluate', {
    expression: `(function(){var c=document.getElementById('unity-canvas');var g=null;
      try{g=c&&(c.getContext('webgl2')||c.getContext('webgl'));}catch(e){}
      return JSON.stringify({canvas:c?c.width+'x'+c.height:'none',gl:!!g,loader:!!window.unityInstance,
        ua:navigator.userAgent.slice(0,120),errs:(window.__zsErrors||[]).length});})()`,
    returnByValue: true,
  });
  report.notes.push('页面状态: ' + stats.result.result.value);

  report.ok = report.gameReady && report.exceptions.length === 0 && report.consoleErrors.length === 0;
  c.close();
} catch (e) {
  report.notes.push('脚本异常: ' + e.message);
} finally {
  try { server.close(); } catch { }
  try { chrome.kill(); } catch { }
  fs.writeFileSync(OUT.replace(/\.png$/, '') + '.json', JSON.stringify(report, null, 2));
  console.log(JSON.stringify(report, null, 2));
  try { fs.rmSync(PROFILE, { recursive: true, force: true }); } catch { }
  process.exit(report.ok ? 0 : 2);
}
