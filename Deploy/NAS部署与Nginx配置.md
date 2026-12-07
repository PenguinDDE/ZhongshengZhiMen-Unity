# 《众生之门》WebGL · NAS / Nginx 部署配置模板

> 组里两套方案，**二选一**：
> - **方案 A（推荐，零配置）**：直接静态托管 `Build/WebGL/` 里的全部文件，游戏内置的 JS 解压兜底会自动处理 `.br`，服务器不加任何响应头也能跑。
> - **方案 B（省流量）**：让 nginx 正确返回 `Content-Encoding: br`，再由浏览器原生解压。

把 `Build/WebGL/` 里的东西放到 NAS 的 web 根目录，例如：

```
/volume1/web/zhongsheng/
├── index.html
├── Build/
│   ├── ZhongshengZhiMen.loader.js
│   ├── ZhongshengZhiMen.framework.js.br
│   ├── ZhongshengZhiMen.data.br
│   └── ZhongshengZhiMen.wasm.br
└── StreamingAssets/   (若有)
```

---

## 方案 A：纯静态（Web Station / 任意静态服务器）

1. 把 `Build/WebGL/` 整个目录丢进 Web Station 的站点根目录。
2. 确保默认文档是 `index.html`。
3. 打开 `http://NAS地址/` 即可。

> **必须**确保静态服务器**不会**给 `.br` 文件额外加 `Content-Encoding: br`（除非你真的做了解压协商），
> 也不要给 `.wasm` 返回 `text/plain`。若 NAS 面板无法配置，方案 A 依然能跑，只是下载体积偏大。

---

## 方案 B：Nginx（Synology / QNAP / TrueNAS / 群晖 Docker 均可）

```nginx
server {
    listen 80;
    server_name game.example.com;          # 或 NAS 的局域网地址
    root /volume1/web/zhongsheng;          # ← 改成你的实际目录
    index index.html;
    charset utf-8;

    # —— WASM 必须是对应的 MIME，否则 Chrome 会拒绝 WebAssembly.instantiateStreaming ——
    location ~* \.wasm$ {
        types { application/wasm wasm; }
        gzip off;
        add_header Cache-Control "public, max-age=31536000, immutable";
        # Brotli 预压缩 + 真编码（需 nginx 已编译 ngx_brotli，或系统自带）
        try_files $uri.br $uri =404;
        add_header Content-Encoding br;
    }

    # —— .data / 框架 JS：Unity 的 Brotli 产物 ——
    location ~* \.(data|mem|unityweb|framework\.js)$ {
        gzip off;
        add_header Cache-Control "public, max-age=31536000, immutable";
        try_files $uri.br $uri =404;
        add_header Content-Encoding br;
    }

    # —— index.html 与 loader 不要长缓存，方便你更新版本后玩家立刻拿到新版 ——
    location = /index.html {
        add_header Cache-Control "no-cache, no-store, must-revalidate";
    }
    location ~* \.loader\.js$ {
        add_header Cache-Control "no-cache";
    }

    location / {
        try_files $uri $uri/ =404;
    }
}
```

**注意**：上面 `try_files $uri.br $uri` + `add_header Content-Encoding br` 只有在
「.br 文件一定存在」时成立。如果你的版本没有预压缩文件（例如压缩格式选了 Disabled），
请把这两行删掉，走方案 A。

### 群晖（DSM 7）落地步骤
1. 套件中心装 **Web Station** + **Nginx**（Web Station 自带 nginx）。
2. File Station 把 `Build/WebGL/` 上传到 `/volume1/web/zhongsheng/`。
3. Web Station → 网站 → 新建「静态网站」，文档根 `zhongsheng`，端口 80/8080。
4. 若要方案 B：控制面板 → 终端机 → SSH 登录后编辑
   `/etc/nginx/conf.d/zhongsheng.conf`（DSM 升级会重置，注意备份），
   或在 Web Station 的「自定义 Nginx 配置」里贴上面的 server 块片段，然后
   `sudo nginx -t && sudo nginx -s reload`。

### QNAP（QTS）
1. 启用「Web 服务器」(Apache 或 Nginx)。
2. 上传到 `/share/Web/zhongsheng/`。
3. 用 `.htaccess`（Apache）时给 `.wasm` 加 `AddType application/wasm .wasm`；
   Brotli 预压缩文件不要加 `Content-Encoding`（走方案 A）。

---

## 用 iframe 嵌进你自己的网站

见 `embed_iframe.html`。关键点：

```html
<iframe src="/zhongsheng/index.html"
        allow="autoplay; fullscreen; pointer-lock; gamepad"
        allowfullscreen
        style="width:100%;height:100vh;border:0"></iframe>
```

- `pointer-lock` 缺失时游戏会自动降级为「右键拖拽转视角 + 左键出刀」，不会卡死；
- 跨域嵌入时 `.wasm` / `.data` 需要允许 CORS，或把游戏与页面放到同域（推荐同域）。

---

## 常见故障对照表

| 现象 | 原因 | 处理 |
|---|---|---|
| 卡在加载条 90% 不动 | 服务器给 `.br` 加了错误的 `Content-Encoding`，或没加却按压缩流返回 | 换方案 A（去掉响应头），确认 `decompressionFallback` 已开启 |
| 控制台 `Incorrect response MIME type: text/plain` | `.wasm` 未声明 `application/wasm` | 按方案 B 的 `types` 配置 |
| `Out of memory` / 页面崩溃 | 浏览器 32 位标签页或移动端内存不足 | 换 Chrome/Edge 64 位，关闭其他标签页；参考包体优化报告 |
| 鼠标无法锁定视角 | 未在用户点击后请求，或 iframe 缺 `allow="pointer-lock"` | 先点一下游戏画面；iframe 补 `pointer-lock` |
| 刷新后存档丢失 | 站点域名/IP 变了（IndexedDB 按站点隔离） | 固定访问地址；用「导出存档」按钮做备份 |
