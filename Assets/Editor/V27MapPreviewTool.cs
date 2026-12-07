#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>V27 地图预览：烘焙底图 → 打开主场景 → 构建 HUD 预览 → 输出 1920x1080 大地图截图。</summary>
    public static class V27MapPreviewTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private static readonly string OutDir = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")), "Captures");

        [MenuItem("众生之门 (Zhongsheng)/V27 烘焙 + 预览大地图截图")]
        public static void BakeAndShoot() => Run(true);

        [MenuItem("众生之门 (Zhongsheng)/V27 仅预览大地图截图")]
        public static void ShootOnly() => Run(false);

        private static void Run(bool bake)
        {
            if (bake)
            {
                WorldMapAtlasBaker.Bake(true);
                AssetDatabase.Refresh();
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(OutDir);

            var terr = Terrain.activeTerrain;
            float y = terr != null ? terr.SampleHeight(new Vector3(1.8f, 0f, 23.2f)) + terr.transform.position.y : 12f;

            var camGo = new GameObject("TempV27MapCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 680f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.depthTextureMode = DepthTextureMode.Depth;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.requiresDepthOption = CameraOverrideOption.On;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            camGo.transform.position = new Vector3(1.8f, y + 2.7f, 23.2f);
            camGo.transform.LookAt(new Vector3(0f, y + 2.8f, -16f));

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            cam.targetTexture = rt;

            var sampleSave = new OpenWorldSaveData
            {
                gold = 820, level = 8, hunger = 90f, gatheredTotal = 14, cookedTotal = 6,
                spiritStones = 120, freeAttrPoints = 9,
                race = RaceId.CatYaoguai, hasDualSpiritSpace = true
            };

            var hudHost = new GameObject("Temp_V27_HUD_Preview");
            var hud = hudHost.AddComponent<AAACanvasHUD>();
            hud.EditorBuildAndShowPreview(cam, 3, sampleSave);
            Canvas.ForceUpdateCanvases();

            // UI 在 ScreenSpaceCamera 下会被后处理（ACES）染色，关掉后处理才能看到地图真实颜色
            urpCam.renderPostProcessing = false;

            cam.Render();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, "v27_map_preview.png"), tex.EncodeToPNG());

            hud.EditorDestroyPreviewCanvas();
            Object.DestroyImmediate(hudHost);
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);

            Debug.Log("[V27-MAP-SHOT] v27_map_preview.png 已输出到 " + OutDir);
        }

        [MenuItem("众生之门 (Zhongsheng)/V27 重绘地表 + 空中对比截图")]
        public static void RepaintAndShootAerial()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            TerrainSurfaceRepainter.Repaint();
            ShootAerialInternal("v27_aerial_after_repaint.png");
            ShootOnly();
        }

        [MenuItem("众生之门 (Zhongsheng)/V27 仅空中截图")]
        public static void ShootAerialOnly()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ShootAerialInternal("v27_aerial_check.png");
        }

        private static void ShootAerialInternal(string fileName)
        {
            Directory.CreateDirectory(OutDir);
            var terr = Terrain.activeTerrain;
            float SampleY(float x, float z) => (terr != null ? terr.SampleHeight(new Vector3(x, 0f, z)) + terr.transform.position.y : 30f);
            float y1 = SampleY(0f, 1480f);

            var camGo = new GameObject("TempV27AerialCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 54f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 4800f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.depthTextureMode = DepthTextureMode.Depth;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.requiresDepthOption = CameraOverrideOption.On;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            camGo.transform.position = new Vector3(0f, 445f, -1420f);
            camGo.transform.LookAt(new Vector3(0f, 32f, 1480f));

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            cam.targetTexture = rt;

            var grass = Object.FindFirstObjectByType<InteractiveGrassField>();
            cam.Render();
            if (grass != null) grass.DrawForVerificationCamera(cam, new Vector3(0f, 0f, 0f));
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, fileName), tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
            Debug.Log("[V27-AERIAL] " + fileName + " 已输出");
        }

        [MenuItem("众生之门 (Zhongsheng)/V27 调薄远景雾 + 空中/低空截图")]
        public static void ThinFogAndShoot()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00022f;
            RenderSettings.fogColor = new Color(0.64f, 0.755f, 0.86f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[V27-ATMO] 雾已调薄并保存场景");

            ShootAerialInternal("v27_aerial_thin_fog.png");
            ShootLowInternal("v27_low_thin_fog.png");
        }

        private static void ShootLowInternal(string fileName)
        {
            Directory.CreateDirectory(OutDir);
            var terr = Terrain.activeTerrain;
            float y = terr != null ? terr.SampleHeight(new Vector3(0f, 0f, -260f)) + terr.transform.position.y : 30f;

            var camGo = new GameObject("TempV27LowCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 3600f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.depthTextureMode = DepthTextureMode.Depth;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.requiresDepthOption = CameraOverrideOption.On;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            camGo.transform.position = new Vector3(0f, y + 105f, -260f);
            camGo.transform.LookAt(new Vector3(0f, y + 8f, 300f));

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            cam.targetTexture = rt;
            var grass = Object.FindFirstObjectByType<InteractiveGrassField>();
            cam.Render();
            if (grass != null) grass.DrawForVerificationCamera(cam, new Vector3(0f, 0f, 0f));
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, fileName), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
            Debug.Log("[V27-LOW] " + fileName + " 已输出");
        }

        [MenuItem("众生之门 (Zhongsheng)/V27 树冠配色 + 低空/空中截图")]
        public static void PolishAndShoot()
        {
            FoliagePaletteTuner.Apply();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ShootAerialInternal("v27_aerial_polish.png");
            ShootLowInternal("v27_low_polish.png");
        }
    }
}
#endif
