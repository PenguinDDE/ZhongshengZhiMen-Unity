// 《众生之门》WebGL 网站桥接层（V32）
// 由 Assets/Scripts/Core/WebGLPlatform.cs 通过 [DllImport("__Internal")] 调用。
// 职责：移动端/触控识别、PointerLock 可用性、全屏、宿主事件广播、存档导出下载、网页指令队列。
var ZS_Bridge = {
  pendingCommand: "",
  pendingText: "",
  listeners: {}
};

(function () {
  "use strict";

  if (typeof window === "undefined") return;

  window.ZS_Bridge = window.ZS_Bridge;
  var ZS = window.ZS_Bridge;

  function ua() { return (navigator && navigator.userAgent) || ""; }
  function maxTouch() { return (navigator && navigator.maxTouchPoints) || 0; }

  ZS.isTouchDevice = function () {
    try {
      return maxTouch() > 0 || ("ontouchstart" in window) || (navigator.msMaxTouchPoints || 0) > 0;
    } catch (e) { return false; }
  };

  // 移动浏览器判定：UA 关键词 + 触点数，覆盖高分屏平板 / 安卓平板（Screen.width 可能 >= 1400）
  ZS.isMobileWeb = function () {
    try {
      var s = ua();
      var touch = ZS.isTouchDevice();
      if (/iPad|iPhone|iPod|Android|HarmonyOS|OpenHarmony|Mobile|Tablet|Silk|Kindle|PlayBook/i.test(s)) return true;
      if (/Macintosh/i.test(s) && maxTouch() > 1) return true; // iPadOS 13+ 伪装成 macOS
      if (maxTouch() > 0 && /Linux/i.test(s) && !/X11/i.test(s)) return true; // Android 平板桌面模式
      return false;
    } catch (e) { return false; }
  };

  ZS.hasPointerLock = function () {
    try {
      if (typeof document === "undefined") return false;
      if (window.self !== window.top) {
        // 嵌入式 iframe：未声明 allow="pointer-lock" 时会抛 SecurityError
        try {
          var a = document.createElement("canvas");
          if (typeof a.requestPointerLock === "undefined") return false;
          return true;
        } catch (e) { return false; }
      }
      return typeof (document.body && document.body.requestPointerLock) === "function";
    } catch (e) { return false; }
  };

  ZS.requestFullscreen = function () {
    try {
      var el = document.documentElement;
      var fn = el.requestFullscreen || el.webkitRequestFullscreen || el.msRequestFullscreen;
      if (fn) fn.call(el);
      else if (window.unityInstance && window.unityInstance.SetFullscreen) window.unityInstance.SetFullscreen(1);
    } catch (e) { }
  };

  ZS.downloadText = function (fileName, text) {
    try {
      var blob = new Blob([text], { type: "application/json;charset=utf-8" });
      var url = URL.createObjectURL(blob);
      var a = document.createElement("a");
      a.href = url;
      a.download = fileName || "zhongsheng_save.json";
      document.body.appendChild(a);
      a.click();
      setTimeout(function () { document.body.removeChild(a); URL.revokeObjectURL(url); }, 1500);
    } catch (e) { }
  };

  // 宿主网页可调用：ZS_Bridge.pushCommand("export_save" | "fullscreen" | "request_pointer_lock")
  ZS.pushCommand = function (cmd) { ZS.pendingCommand = String(cmd || ""); };

  // 宿主网页可调用：ZS_Bridge.pushImportFile(jsonText) 导入存档
  ZS.pushImportFile = function (jsonText) { ZS.pendingText = String(jsonText || ""); };

  // 宿主网页可监听：window.addEventListener("zs:" + evt, e => e.detail)
  ZS.on = function (evt, fn) {
    if (!ZS.listeners[evt]) ZS.listeners[evt] = [];
    ZS.listeners[evt].push(fn);
  };

  ZS.emit = function (evt, payload) {
    try {
      var detail = payload ? JSON.parse(payload) : {};
      window.dispatchEvent(new CustomEvent("zs:" + evt, { detail: detail }));
      (ZS.listeners[evt] || []).forEach(function (fn) { try { fn(detail); } catch (e) { } });
      if (evt === "onGameReady") {
        ZS.emit("hideLoading", "{}");
      }
    } catch (e) { }
  };
})();

mergeInto(LibraryManager.library, {
  ZS_IsMobileWeb: function () {
    try { return window.ZS_Bridge && window.ZS_Bridge.isMobileWeb() ? 1 : 0; } catch (e) { return 0; }
  },

  ZS_HasPointerLock: function () {
    try { return window.ZS_Bridge && window.ZS_Bridge.hasPointerLock() ? 1 : 0; } catch (e) { return 0; }
  },

  ZS_RequestFullscreen: function () {
    try { window.ZS_Bridge && window.ZS_Bridge.requestFullscreen(); } catch (e) { }
  },

  ZS_Notify: function (evtPtr, payloadPtr) {
    try {
      var evt = UTF8ToString(evtPtr);
      var payload = payloadPtr ? UTF8ToString(payloadPtr) : "";
      window.ZS_Bridge && window.ZS_Bridge.emit(evt, payload);
      if (window.console && window.__ZS_DEBUG) console.log("[ZS]", evt, payload);
    } catch (e) { }
  },

  ZS_DownloadText: function (namePtr, textPtr) {
    try {
      var name = UTF8ToString(namePtr);
      var text = UTF8ToString(textPtr);
      window.ZS_Bridge && window.ZS_Bridge.downloadText(name, text);
    } catch (e) { }
  },

  // 返回写入字节数，0 表示队列为空。C# 侧 512KB 缓冲轮询。
  ZS_ConsumePendingCommand: function (bufPtr, bufLen) {
    try {
      var s = window.ZS_Bridge && window.ZS_Bridge.pendingCommand;
      if (!s) return 0;
      window.ZS_Bridge.pendingCommand = "";
      var need = lengthBytesUTF8(s) + 1;
      if (need > bufLen) return 0;
      stringToUTF8(s, bufPtr, bufLen);
      return need - 1;
    } catch (e) { return 0; }
  },

  ZS_ConsumePendingText: function (bufPtr, bufLen) {
    try {
      var s = window.ZS_Bridge && window.ZS_Bridge.pendingText;
      if (!s) return 0;
      window.ZS_Bridge.pendingText = "";
      var need = lengthBytesUTF8(s) + 1;
      if (need > bufLen) {
        window.ZS_Bridge && window.ZS_Bridge.emit("onSaveImportError", "{\"reason\":\"too_large\"}");
        return 0;
      }
      stringToUTF8(s, bufPtr, bufLen);
      return need - 1;
    } catch (e) { return 0; }
  }
});
