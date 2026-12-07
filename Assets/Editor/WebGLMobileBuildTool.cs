#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V33 手机（中高端 Android / iPhone）专用 WebGL 打包。
    /// 和桌面版的差别只有三件事：贴图压到 ETC2 + 1024/512（内存/下载砍 3~4 倍）、
    /// WASM 堆 256/1024（手机浏览器内存上限）、默认画质档在运行时走 tier 0。
    /// 输出：Build/WebGL_Mobile/
    ///
    /// 批处理：-executeMethod ZhongshengZhiMen.EditorTools.WebGLMobileBuildTool.BuildMobileWebGLBatch
    /// </summary>
    public static class WebGLMobileBuildTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private const string OutDir = "Build/WebGL_Mobile";
        private const string TemplateName = "PROJECT:ZhongshengWeb";

        [MenuItem("众生之门/打包/WebGL 手机版（ETC2 1024）", false, 2)]
        public static void BuildMenu() => Build(true);

        public static void BuildMobileWebGLBatch() => Build(false);

        private static void Build(bool interactive)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new Exception("[MOBILE-WEBGL-FAIL] 未安装 WebGL Build Support。");

            PlayerSettings.companyName = "LaoPan";
            PlayerSettings.productName = "ZhongshengZhiMen";
            PlayerSettings.bundleVersion = "0.33";
            PlayerSettings.runInBackground = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;

            PlayerSettings.WebGL.template = TemplateName;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.Default;
            // 手机浏览器内存上限远低于桌面：384MB 起，上限 1024MB（超过容易被系统直接杀标签页）
            SetInt("initialMemorySize", 384);
            SetInt("maximumMemorySize", 1024);

            ApplyTextureOverrides();

            Directory.CreateDirectory(OutDir);
            var scenes = new[] { ScenePath };
            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };

            Debug.Log("[MOBILE-WEBGL] ===== 开始手机版打包（ETC2 1024） =====");
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(opts);
            }
            finally
            {
                RestoreTextureOverrides();
            }

            var s = report.summary;
            Debug.Log($"[MOBILE-WEBGL] 结果={s.result} 用时={s.totalTime} 总大小={s.totalSize / (1024 * 1024)}MB 错误={s.totalErrors}");
            if (s.result != BuildResult.Succeeded)
                throw new Exception($"[MOBILE-WEBGL-FAIL] 打包失败: {s.result} errors={s.totalErrors}");
            Debug.Log("[MOBILE-WEBGL] ===== 手机版打包成功: " + Path.GetFullPath(OutDir) + " =====");
        }

        // ── 贴图压缩覆写 ───────────────────────────────────────────────────────
        private static readonly List<string> _touched = new List<string>();

        private static void ApplyTextureOverrides()
        {
            _touched.Clear();
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" })
                                    .Select(AssetDatabase.GUIDToAssetPath)
                                    .Where(p => !string.IsNullOrEmpty(p))
                                    .Distinct()
                                    .ToList();
            Debug.Log($"[MOBILE-WEBGL] 需要覆写的贴图数：{paths.Count}");

            int i = 0;
            foreach (var p in paths)
            {
                try
                {
                    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (imp == null) continue;

                    // 法线/粗糙/遮罩这类贴图 512 足够；颜色贴图保 1024
                    string lower = p.ToLowerInvariant();
                    bool isDataMap = lower.Contains("_nor") || lower.Contains("normal") || lower.Contains("_rough")
                                     || lower.Contains("_mask") || lower.Contains("_metal") || lower.Contains("_ao")
                                     || lower.Contains("maskmap");
                    int maxSize = isDataMap ? 512 : 1024;

                    var ps = imp.GetPlatformTextureSettings("WebGL");
                    ps.name = "WebGL";
                    ps.overridden = true;
                    ps.maxTextureSize = maxSize;
                    ps.format = TextureImporterFormat.ETC2_RGBA8;   // WebGL2 通用，Android/iOS 都吃
                    ps.textureCompression = TextureImporterCompression.Compressed;
                    ps.compressionQuality = 50;
                    imp.SetPlatformTextureSettings(ps);
                    imp.SaveAndReimport();
                    _touched.Add(p);

                    if (++i % 40 == 0) Debug.Log($"[MOBILE-WEBGL] 已处理 {i}/{paths.Count}");
                }
                catch (Exception e) { Debug.LogWarning($"[MOBILE-WEBGL] 跳过 {p}: {e.Message}"); }
            }
            Debug.Log($"[MOBILE-WEBGL] 贴图覆写完成：{_touched.Count} 张");
        }

        private static void RestoreTextureOverrides()
        {
            foreach (var p in _touched)
            {
                try
                {
                    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (imp == null) continue;
                    var ps = imp.GetPlatformTextureSettings("WebGL");
                    ps.overridden = false;
                    imp.SetPlatformTextureSettings(ps);
                    imp.SaveAndReimport();
                }
                catch { }
            }
            Debug.Log("[MOBILE-WEBGL] 已恢复 WebGL 平台贴图覆写为默认（桌面版构建不受影响）");
        }

        private static void SetInt(string member, int value)
        {
            try
            {
                var t = typeof(PlayerSettings.WebGL);
                var pi = t.GetProperty(member, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (pi != null && pi.CanWrite) { pi.SetValue(null, value); Debug.Log($"[MOBILE-WEBGL] {member}={value}"); return; }
                var fi = t.GetField(member, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (fi != null) { fi.SetValue(null, value); Debug.Log($"[MOBILE-WEBGL] {member}={value}"); }
            }
            catch (Exception e) { Debug.LogWarning("[MOBILE-WEBGL] 设置 " + member + " 失败: " + e.Message); }
        }
    }
}
#endif
