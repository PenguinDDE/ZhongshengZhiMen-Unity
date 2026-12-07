#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
《众生之门》WebGL 本地/临时托管服务器（零依赖，Python 3.8+）

用法：
    cd <解压后的目录>                 # 该目录下应有 index.html 和 Build/
    python serve_webgl.py             # 默认 http://0.0.0.0:8080

特性：
  * 自动处理 Unity 的 Brotli / Gzip 预压缩文件（xxx.data.br -> 请求 xxx.data）
  * .wasm 返回 application/wasm
  * index.html 不缓存，Build/ 下强缓存
若你的 NAS 不支持自定义响应头也没关系：游戏已开启 Decompression Fallback，
浏览器会自己在 JS 里解压，本脚本只是让“配置正确”的服务器跑得更快。
"""
import os
import sys
import http.server
import socketserver
from functools import partial

ROOT = os.path.abspath(sys.argv[2]) if len(sys.argv) > 2 else os.path.dirname(os.path.abspath(__file__))
PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8080

MIME = {
    ".html": "text/html; charset=utf-8",
    ".js": "application/javascript; charset=utf-8",
    ".css": "text/css; charset=utf-8",
    ".json": "application/json; charset=utf-8",
    ".wasm": "application/wasm",
    ".data": "application/octet-stream",
    ".mem": "application/octet-stream",
    ".unityweb": "application/octet-stream",
    ".png": "image/png",
    ".jpg": "image/jpeg",
    ".ico": "image/x-icon",
    ".svg": "image/svg+xml",
    ".txt": "text/plain; charset=utf-8",
}


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **kw):
        super().__init__(*a, directory=ROOT, **kw)

    def guess_type(self, path):
        ext = os.path.splitext(path)[1].lower()
        return MIME.get(ext, super().guess_type(path))

    def do_GET(self):
        accept = self.headers.get("Accept-Encoding", "")
        rel = self.path.split("?", 1)[0].split("#", 1)[0].lstrip("/") or "index.html"
        full = os.path.join(ROOT, rel.replace("/", os.sep))
        if not os.path.isfile(full):
            for enc, ext in (("br", ".br"), ("gzip", ".gz")):
                if os.path.isfile(full + ext) and enc in accept:
                    return self._send(full + ext, enc)
            self.send_error(404, "Not found: " + rel)
            return
        self._send(full, None)

    def _send(self, full, encoding):
        try:
            with open(full, "rb") as f:
                data = f.read()
        except OSError:
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", self.guess_type(full))
        self.send_header("Content-Length", str(len(data)))
        if encoding:
            self.send_header("Content-Encoding", encoding)
            self.send_header("Vary", "Accept-Encoding")
        if full.endswith(".html"):
            self.send_header("Cache-Control", "no-cache, no-store, must-revalidate")
        else:
            self.send_header("Cache-Control", "public, max-age=31536000, immutable")
        self.end_headers()
        try:
            self.wfile.write(data)
        except (BrokenPipeError, ConnectionResetError):
            pass

    def log_message(self, fmt, *args):
        sys.stderr.write("[%s] %s\n" % (self.log_date_time_string(), fmt % args))


class ReusableServer(socketserver.ThreadingTCPServer):
    allow_reuse_address = True
    daemon_threads = True


if __name__ == "__main__":
    print(f"《众生之门》WebGL 服务已启动： http://127.0.0.1:{PORT}/  (根目录 {ROOT})")
    with ReusableServer(("0.0.0.0", PORT), partial(Handler)) as httpd:
        try:
            httpd.serve_forever()
        except KeyboardInterrupt:
            print("\n已停止")
