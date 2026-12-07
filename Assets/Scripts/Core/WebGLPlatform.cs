using System.Runtime.InteropServices;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V32 WebGL 平台桥（核心移植层）。
    /// 把浏览器能力（移动端 UA 识别、PointerLock 可用性、全屏、存档导出/导入、宿主事件）
    /// 以与桌面端完全一致的 API 暴露给运行时脚本，桌面/编辑器下自动退化为本地实现，不会影响原工程。
    /// 对应 JS 实现：Assets/Plugins/WebGL/ZhongshengWebBridge.jslib
    /// </summary>
    public static class WebGLPlatform
    {
        /// <summary>WebGL 端存档使用的 PlayerPrefs 键（PlayerPrefs 在 WebGL 由 Unity 自动持久化到 IndexedDB）。</summary>
        public const string WebSaveKey = "zhongsheng_botw_v7";

#if UNITY_WEBGL && !UNITY_EDITOR
        // 对应 Assets/Plugins/WebGL/ZhongshengWebBridge.jslib 中的 mergeInto 导出函数
        [DllImport("__Internal")] private static extern int ZS_IsMobileWeb();
        [DllImport("__Internal")] private static extern int ZS_HasPointerLock();
        [DllImport("__Internal")] private static extern void ZS_RequestFullscreen();
        [DllImport("__Internal")] private static extern void ZS_Notify(string eventName, string payloadJson);
        [DllImport("__Internal")] private static extern void ZS_DownloadText(string fileName, string text);
        [DllImport("__Internal")] private static extern int ZS_ConsumePendingCommand(byte[] buffer, int bufferLength);
        [DllImport("__Internal")] private static extern int ZS_ConsumePendingText(byte[] buffer, int bufferLength);
#endif

        public static bool IsWebGL
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private static int _cachedMobile = -1;
        private static int _cachedPointerLock = -1;
#endif

        /// <summary>真实浏览器移动端判断（UA + 触点数），高分屏平板/安卓平板 Screen.width 很大时也能识别。</summary>
        public static bool IsMobileWeb
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (_cachedMobile < 0)
                {
                    try { _cachedMobile = ZS_IsMobileWeb(); }
                    catch (System.Exception) { _cachedMobile = 0; }
                }
                return _cachedMobile != 0;
#else
                return Application.isMobilePlatform;
#endif
            }
        }

        /// <summary>浏览器是否允许 Pointer Lock（iframe 缺少 allow="pointer-lock" 时为 false，需走右键拖拽降级方案）。</summary>
        public static bool PointerLockSupported
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (_cachedPointerLock < 0)
                {
                    try { _cachedPointerLock = ZS_HasPointerLock(); }
                    catch (System.Exception) { _cachedPointerLock = 1; }
                }
                return _cachedPointerLock != 0;
#else
                return true;
#endif
            }
        }

        public static void RequestFullscreen()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { ZS_RequestFullscreen(); } catch (System.Exception) { }
#endif
        }

        /// <summary>向网站宿主广播事件：onGameReady / onSaveUpdated / onSaveExported 等，宿主网页可据此驱动外框 UI。</summary>
        public static void Notify(string eventName, string payloadJson = "")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { ZS_Notify(eventName ?? "", payloadJson ?? ""); } catch (System.Exception) { }
#endif
        }

        /// <summary>导出存档 JSON：WebGL 端触发浏览器下载。</summary>
        public static void DownloadText(string fileName, string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { ZS_DownloadText(fileName ?? "zhongsheng_save.json", text ?? "{}"); } catch (System.Exception) { }
#endif
        }

        // ---------------------------------------------------------------
        // 宿主网页 -> Unity 指令队列（JS 侧 window.ZS_Bridge.pushCommand / pushImportFile）
        // 由 PerformanceQualityDirector.Update 轮询消费，无需改动 385MB 主场景即可接收页面事件。
        // ---------------------------------------------------------------

        private static byte[] _pollBuffer = new byte[1 << 19]; // 512KB
        private static float _coordPollTimer;

        /// <summary>取出宿主网页 pushCommand 过来的单条指令（无则返回 null）。</summary>
        public static string ConsumeCommand()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                int n = ZS_ConsumePendingCommand(_pollBuffer, _pollBuffer.Length);
                if (n > 0) return System.Text.Encoding.UTF8.GetString(_pollBuffer, 0, Mathf.Min(n, _pollBuffer.Length));
            }
            catch (System.Exception) { }
#endif
            return null;
        }

        /// <summary>取出宿主网页上传的存档 JSON 文本（无则返回 null）。</summary>
        public static string ConsumeImportedSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                int n = ZS_ConsumePendingText(_pollBuffer, _pollBuffer.Length);
                if (n > 0) return System.Text.Encoding.UTF8.GetString(_pollBuffer, 0, Mathf.Min(n, _pollBuffer.Length));
            }
            catch (System.Exception) { }
#endif
            return null;
        }

        public static bool ShouldPollNow(float deltaTime)
        {
            if (!IsWebGL) return false;
            _coordPollTimer += deltaTime;
            if (_coordPollTimer < 0.25f) return false;
            _coordPollTimer = 0f;
            return true;
        }
    }
}
