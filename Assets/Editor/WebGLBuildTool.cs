#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V32 《众生之门》WebGL 一键打包工具。
    /// 输出：Build/WebGL/（Brotli 压缩 + 内置 JS 解压兜底，可直接扔到 NAS / 静态服务器）
    /// 批处理用法：
    ///   Unity.exe -batchmode -quit -projectPath &lt;工程&gt; -executeMethod ZhongshengZhiMen.EditorTools.WebGLBuildTool.BuildWebGLBatch -logFile &lt;日志&gt;
    /// </summary>
    public static class WebGLBuildTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private const string OutDir = "Build/WebGL";
        private const string TemplateName = "PROJECT:ZhongshengWeb";

        [MenuItem("众生之门/打包/WebGL 网站版", false, 1)]
        public static void BuildWebGLMenu() => BuildWebGL(true);

        /// <summary>批处理入口（不切换平台，依赖调用方已切到 WebGL）。</summary>
        public static void BuildWebGLBatch() => BuildWebGL(false);

        /// <summary>批处理入口：先切 WebGL 平台再打包（首次使用，耗时最长：会重新压缩全部贴图/编译全部 Shader）。</summary>
        public static void SwitchAndBuildWebGLBatch()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                Debug.Log("[WEBGL] 切换构建目标到 WebGL（会触发全量贴图压缩与 Shader 重编，耗时较长）...");
                if (!Application.isBatchMode)
                    EditorUtility.DisplayProgressBar("众生之门 WebGL", "切换构建目标到 WebGL...", 0.5f);
                bool ok = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                Debug.Log("[WEBGL] 切换结果 = " + ok + " 当前目标 = " + EditorUserBuildSettings.activeBuildTarget);
                EditorUtility.ClearProgressBar();
            }
            BuildWebGL(false);
        }

        public static void BuildWebGL(bool interactive)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new Exception("[WEBGL-FAIL] 当前 Unity 未安装 WebGL Build Support 模块（PlaybackEngines/WebGLSupport 缺失）。");

            if (File.Exists(ScenePath) == false)
                throw new Exception("[WEBGL-FAIL] 主场景不存在: " + ScenePath);

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                Debug.LogWarning("[WEBGL] 当前激活平台不是 WebGL，将按现有平台设置打包；建议先用“切换平台并打包”。");

            ConfigurePlayerSettings();

            Directory.CreateDirectory(OutDir);
            var scenes = CollectScenes();

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };

            Debug.Log("[WEBGL] ===== 开始 WebGL 打包 ===== 场景数=" + scenes.Length);
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log($"[WEBGL] 结果={s.result} 用时={s.totalTime} 总大小={s.totalSize / (1024 * 1024)}MB 错误={s.totalErrors} 警告={s.totalWarnings}");

            WriteSizeReport(OutDir, s, report.steps);

            if (s.result != BuildResult.Succeeded)
                throw new Exception($"[WEBGL-FAIL] 打包失败: {s.result} errors={s.totalErrors}");
            Debug.Log("[WEBGL] ===== WebGL 打包成功: " + Path.GetFullPath(OutDir) + " =====");
        }

        private static string[] CollectScenes()
        {
            // 只打主场景：EditorBuildSettings 中 enabled 的场景，避免误把测试场景打进去
            var list = EditorBuildSettings.scenes.Where(x => x.enabled && File.Exists(x.path)).Select(x => x.path).ToList();
            if (list.Count == 0 || list.Contains(ScenePath) == false) list.Insert(0, ScenePath);
            foreach (var p in list) Debug.Log("[WEBGL] 打包场景: " + p);
            return list.ToArray();
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "LaoPan";
            PlayerSettings.productName = "ZhongshengZhiMen";
            PlayerSettings.bundleVersion = "0.32";
            PlayerSettings.runInBackground = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Release);
            // Low：反射（URP 内部字段、组件查找）在 WebGL + High 裁剪下容易失效，这里保守取 Low
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;

            PlayerSettings.WebGL.template = TemplateName;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            // 双保险：服务器没配 Content-Encoding: br 时，用内置 JS 解压兜底，避免卡死在加载条
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.threadsSupport = false;   // 单线程：不需要 COOP/COEP 响应头，普通 NAS 也能跑
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            TrySetInt("initialMemorySize", 512);
            TrySetInt("maximumMemorySize", 2048);

            Debug.Log($"[WEBGL] 模板={PlayerSettings.WebGL.template} 压缩={PlayerSettings.WebGL.compressionFormat} " +
                      $"解压兜底={PlayerSettings.WebGL.decompressionFallback} 数据缓存={PlayerSettings.WebGL.dataCaching} " +
                      $"线程={PlayerSettings.WebGL.threadsSupport} 异常={PlayerSettings.WebGL.exceptionSupport}");
        }

        private static void TrySetInt(string memberName, int value)
        {
            try
            {
                var t = typeof(PlayerSettings.WebGL);
                var p = t.GetProperty(memberName, BindingFlags.Public | BindingFlags.Static)
                        ?? t.GetField(memberName, BindingFlags.Public | BindingFlags.Static) as MemberInfo;
                if (p is PropertyInfo pi && pi.CanWrite) { pi.SetValue(null, value); Debug.Log($"[WEBGL] {memberName}={value}"); }
                else if (p is FieldInfo fi) { fi.SetValue(null, value); Debug.Log($"[WEBGL] {memberName}={value}"); }
                else Debug.LogWarning($"[WEBGL] 未找到 {memberName}，跳过");
            }
            catch (Exception e) { Debug.LogWarning($"[WEBGL] 设置 {memberName} 失败: {e.Message}"); }
        }

        private static void WriteSizeReport(string dir, BuildSummary summary, BuildStep[] steps)
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("# 《众生之门》WebGL Build Report");
                sb.AppendLine("时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("结果: " + summary.result + "  平台: " + summary.platform);
                sb.AppendLine("用时: " + summary.totalTime);
                sb.AppendLine("总大小: " + (summary.totalSize / 1024.0 / 1024.0).ToString("N2") + " MB");
                sb.AppendLine("错误: " + summary.totalErrors + "  警告: " + summary.totalWarnings);
                sb.AppendLine();
                sb.AppendLine("## 输出文件（按体积）");
                long total = 0;
                foreach (var f in new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories).OrderByDescending(x => x.Length))
                {
                    total += f.Length;
                    sb.AppendLine($"{f.Length / 1024.0 / 1024.0,10:N2} MB  {f.FullName.Substring(Path.GetFullPath(dir).Length).TrimStart('\\', '/')}");
                }
                sb.AppendLine();
                sb.AppendLine($"合计 {total / 1024.0 / 1024.0:N2} MB");
                sb.AppendLine();
                sb.AppendLine("## 构建步骤（阶段耗时）");
                foreach (var st in steps)
                    sb.AppendLine($"{st.name,-40} {st.duration.TotalSeconds,8:N1}s  {st.messages.Length} msg");

                var outFile = Path.Combine(Path.GetDirectoryName(dir) ?? ".", "webgl_build_report.md");
                File.WriteAllText(outFile, sb.ToString());
                Debug.Log("[WEBGL] 体积报表: " + Path.GetFullPath(outFile) + "\n" + sb);
            }
            catch (Exception e) { Debug.LogWarning("[WEBGL] 写报表失败: " + e.Message); }
        }
    }
}
#endif
