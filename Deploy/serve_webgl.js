// 《众生之门》WebGL 静态托管服务器（Node 14+，零第三方依赖）
// 用法： node serve_webgl.js [端口]   → 默认 http://0.0.0.0:8080
// 自动处理 Unity 的 .br / .gz 预压缩文件、application/wasm、缓存策略。
const http = require('http');
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');

const ROOT = process.argv[3] ? path.resolve(process.argv[3]) : __dirname;
const PORT = parseInt(process.argv[2] || '8080', 10);

const MIME = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.wasm': 'application/wasm',
  '.data': 'application/octet-stream',
  '.mem': 'application/octet-stream',
  '.unityweb': 'application/octet-stream',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.ico': 'image/x-icon',
  '.txt': 'text/plain; charset=utf-8',
};

function mime(file) {
  return MIME[path.extname(file).toLowerCase()] || 'application/octet-stream';
}

http.createServer((req, res) => {
  const urlPath = decodeURIComponent((req.url || '/').split('?')[0]).replace(/^\/+/, '') || 'index.html';
  const rel = path.normalize(urlPath).replace(/^(\.\.[\/\\])+/, '');
  const full = path.join(ROOT, rel);
  if (!full.startsWith(ROOT)) { res.writeHead(403).end('Forbidden'); return; }

  const accept = req.headers['accept-encoding'] || '';
  let file = null, enc = null;
  if (fs.existsSync(full) && fs.statSync(full).isFile()) file = full;
  else if (accept.includes('br') && fs.existsSync(full + '.br')) { file = full + '.br'; enc = 'br'; }
  else if (accept.includes('gzip') && fs.existsSync(full + '.gz')) { file = full + '.gz'; enc = 'gzip'; }

  if (!file) { res.writeHead(404, { 'Content-Type': 'text/plain; charset=utf-8' }).end('404 ' + rel); return; }

  const stat = fs.statSync(file);
  const headers = {
    'Content-Type': mime(full),
    'Content-Length': stat.size,
    'Cache-Control': full.endsWith('.html') ? 'no-cache' : 'public, max-age=31536000, immutable',
  };
  if (enc) { headers['Content-Encoding'] = enc; headers['Vary'] = 'Accept-Encoding'; }

  // .br 文件但浏览器不声明支持：在服务端解压后原样返回，保证 100% 能跑
  if (!enc && /\.br$/.test(full)) {
    res.writeHead(200, { ...headers, 'Content-Type': mime(full.replace(/\.br$/, '')) });
    fs.createReadStream(full).pipe(zlib.createBrotliDecompress()).pipe(res);
    return;
  }

  res.writeHead(200, headers);
  fs.createReadStream(file).pipe(res);
}).listen(PORT, () => {
  console.log(`《众生之门》WebGL 服务已启动： http://127.0.0.1:${PORT}/  (根目录 ${ROOT})`);
});
