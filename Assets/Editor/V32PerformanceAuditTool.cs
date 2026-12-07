#if UNITY_EDITOR
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>V32 只读性能审计：按分类统计渲染器/三角形/碰撞体/阴影与管线设置，不修改任何资产。</summary>
    public static class V32PerformanceAuditTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private static readonly string OutDir = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")), "Captures");

        private class Cat
        {
            public int renderers;
            public int enabledRenderers;
            public int shadowCasters;
            public int colliders;
            public long tris;
            public long trisEnabled;
        }

        public static void AuditScene()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var mrs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var allRenderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var smrs = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var lgs = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var anims = Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var agents = Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var pss = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            string[] names =
            {
                "树·荒野成簇", "树·林丛/城镇/散布", "敌人/角色", "粒子", "地形/水体", "地标/建筑/城镇",
                "营地/道具/宝箱", "UI/其他"
            };
            var cats = new Dictionary<string, Cat>();
            for (int i = 0; i < names.Length; i++) cats[names[i]] = new Cat();

            for (int i = 0; i < allRenderers.Length; i++)
            {
                var r = allRenderers[i];
                if (r == null) continue;
                var c = cats[Classify(r.transform)];
                c.renderers++;
                if (r.enabled && r.gameObject.activeInHierarchy) c.enabledRenderers++;
                if (r.shadowCastingMode != ShadowCastingMode.Off) c.shadowCasters++;
                long t = MeshTriangles(r);
                c.tris += t;
                if (r.enabled && r.gameObject.activeInHierarchy) c.trisEnabled += t;
            }

            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null) cats[Classify(cols[i].transform)].colliders++;

            long totalTris = 0, totalEnabled = 0;
            Debug.Log("[V32-AUDIT] ===== 场景分类统计（含未激活对象）=====");
            foreach (var kv in cats)
            {
                var c = kv.Value;
                totalTris += c.tris;
                totalEnabled += c.trisEnabled;
                Debug.Log($"[V32-AUDIT] {kv.Key,-14} renderers={c.renderers,6} enabled={c.enabledRenderers,6} shadowCasters={c.shadowCasters,6} colliders={c.colliders,6} tris={c.tris / 1000,8}k (enabled={c.trisEnabled / 1000,8}k)");
            }

            Debug.Log($"[V32-AUDIT] 总计 renderers={allRenderers.Length} meshRenderers={mrs.Length} skinned={smrs.Length} colliders={cols.Length} lodGroups={lgs.Length} animators={anims.Length} agents={agents.Length} particles={pss.Length} lights={lights.Length}");
            Debug.Log($"[V32-AUDIT] 三角面总 {totalTris / 1000}k（默认可见 {totalEnabled / 1000}k）");

            var rootCount = new Dictionary<string, int>();
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var r = allRenderers[i];
                if (r == null) continue;
                Transform t = r.transform;
                while (t.parent != null) t = t.parent;
                rootCount[t.name] = (rootCount.ContainsKey(t.name) ? rootCount[t.name] : 0) + 1;
            }
            var list = new List<KeyValuePair<string, int>>(rootCount);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < Mathf.Min(15, list.Count); i++)
                Debug.Log($"[V32-ROOT] {list[i].Key,-46} renderers={list[i].Value,6}");

            int instancedMats = 0;
            var matSet = new HashSet<Material>();
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var r = allRenderers[i];
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    matSet.Add(mats[m]);
                    if (mats[m].name.Contains("(Instance)")) instancedMats++;
                }
            }
            Debug.Log($"[V32-AUDIT] 唯一材质={matSet.Count} 其中 (Instance) 引用={instancedMats}");

            var terrain = Terrain.activeTerrain;
            if (terrain != null && terrain.terrainData != null)
            {
                var td = terrain.terrainData;
                Debug.Log($"[V32-AUDIT] Terrain size={td.size} heightRes={td.heightmapResolution} alphaRes={td.alphamapResolution} layers={td.alphamapLayers} treeInstances={td.treeInstanceCount} drawInstanced={terrain.drawInstanced} pixelError={terrain.heightmapPixelError} basemap={terrain.basemapDistance} treeDist={terrain.treeDistance} fullLOD={terrain.treeMaximumFullLODCount}");
            }

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
                Debug.Log($"[V32-AUDIT] URP renderScale={urp.renderScale} msaa={urp.msaaSampleCount} hdr={urp.supportsHDR} shadowDist={urp.shadowDistance} cascades={urp.shadowCascadeCount} mainShadowRes={urp.mainLightShadowmapResolution} addLights={urp.maxAdditionalLightsCount} depthTex={urp.supportsCameraDepthTexture} opaqueTex={urp.supportsCameraOpaqueTexture}");

            Debug.Log($"[V32-AUDIT] QualitySettings vSync={QualitySettings.vSyncCount} aa={QualitySettings.antiAliasing} shadowDist={QualitySettings.shadowDistance} shadowCascades={QualitySettings.shadowCascades} pixelLights={QualitySettings.pixelLightCount} lodBias={QualitySettings.lodBias} reflProbes={QualitySettings.realtimeReflectionProbes} texStreaming={QualitySettings.streamingMipmapsActive}");

            Debug.Log($"[V32-AUDIT] 场景文件 {new FileInfo(ScenePath).Length / (1024 * 1024)} MB");
            Debug.Log("[V32-AUDIT] ===== 审计结束 =====");
        }

        // ==================== Play Mode 实机帧耗时采样 ====================

        private static int _benchFrames;
        private static float _benchAccum;
        private static float _benchMin = 9999f;
        private static float _benchMax;
        private static double _benchStart;
        private static bool _benchWarm;
        private static bool _benchDone;

        public static void BenchmarkPlayMode()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            _benchFrames = 0;
            _benchAccum = 0f;
            _benchMin = 9999f;
            _benchMax = 0f;
            _benchWarm = false;
            _benchDone = false;
            EditorApplication.update += BenchTick;
            EditorApplication.isPlaying = true;
        }

        private static void BenchTick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode == false) return;
            if (Time.frameCount < 90) return; // 等场景初始化 / 首次剔除完成

            if (!_benchWarm)
            {
                _benchWarm = true;
                _benchStart = EditorApplication.timeSinceStartup;
                Debug.Log($"[V32-PLAY] 开始采样 | tier={(PerformanceQualityDirector.Instance != null ? PerformanceQualityDirector.Instance.CurrentTier : -1)} | renderScale={(GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset)?.renderScale:F2}");
            }

            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f)
            {
                _benchFrames++;
                _benchAccum += dt;
                if (dt < _benchMin) _benchMin = dt;
                if (dt > _benchMax) _benchMax = dt;
            }

            double elapsed = EditorApplication.timeSinceStartup - _benchStart;
            if (_benchFrames >= 240 || elapsed >= 8.0)
            {
                if (_benchDone) return;
                _benchDone = true;
                EditorApplication.update -= BenchTick;

                float avgMs = _benchAccum / Mathf.Max(1, _benchFrames) * 1000f;
                var p = PerformanceQualityDirector.Instance;
                var mrs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int enabledMr = 0;
                for (int i = 0; i < mrs.Length; i++)
                    if (mrs[i] != null && mrs[i].enabled && mrs[i].gameObject.activeInHierarchy) enabledMr++;
                Debug.Log($"[V32-PLAY] frames={_benchFrames} avg={avgMs:F2}ms ({1000f / Mathf.Max(0.01f, avgMs):F1} FPS) min={_benchMin * 1000f:F2}ms max={_benchMax * 1000f:F2}ms | 激活敌人={p?.ActiveEnemyCount} 粒子={p?.ActiveParticleCount} 点光={p?.ActivePointLightCount} | MeshRenderer 总={mrs.Length} 激活={enabledMr}");
                Debug.Log("[V32-PLAY] ===== Play Mode 采样结束 =====");

                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += () => EditorApplication.Exit(0);
            }
        }

        // ==================== 固定机位渲染基准（Batch / SetPass / 帧耗时）====================

        public static void BenchmarkRender()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(OutDir);
            var terrain = Terrain.activeTerrain;
            float SampleY(float x, float z) => terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : 30f;

            float yGate = SampleY(0f, 12f);
            float yLow = SampleY(0f, -260f);

            Bench("城门近景", new Vector3(1.8f, yGate + 3.2f, 26.5f), new Vector3(0f, yGate + 3.2f, -16f), 780f, true, new Vector3(0f, 0f, 10f));
            Bench("低空全景", new Vector3(0f, yLow + 105f, -260f), new Vector3(0f, yLow + 8f, 300f), 3600f, true, new Vector3(0f, 0f, 0f));
            Bench("高空全景", new Vector3(0f, 445f, -1420f), new Vector3(0f, 32f, 1480f), 4800f, false, Vector3.zero);

            Debug.Log("[V32-BENCH] ===== 基准结束（同机位 20 帧平均）=====");
        }

        private static void Bench(string label, Vector3 pos, Vector3 look, float farClip, bool drawGrass, Vector3 grassAnchor)
        {
            var camGo = new GameObject("TempV32BenchCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 54f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = farClip;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.depthTextureMode = DepthTextureMode.Depth;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.requiresDepthOption = CameraOverrideOption.On;
            urpCam.antialiasing = AntialiasingMode.None;
            camGo.transform.position = pos;
            camGo.transform.LookAt(look);

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            cam.targetTexture = rt;
            var tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var grass = Object.FindFirstObjectByType<InteractiveGrassField>();

            for (int i = 0; i < 5; i++)
            {
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                tex.Apply();
            }

            int frames = 20;
            var sw = new Stopwatch();
            sw.Start();
            for (int i = 0; i < frames; i++)
            {
                cam.Render();
                if (drawGrass && grass != null) grass.DrawForVerificationCamera(cam, grassAnchor);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                tex.Apply();
            }
            sw.Stop();
            float ms = (float)sw.Elapsed.TotalMilliseconds / frames;

            Debug.Log($"[V32-BENCH] {label,-8} avgFrame={ms,7:F2}ms | batches={Stat("batches"),7:F0} setPass={Stat("setPassCalls"),6:F0} tris={Stat("triangles") / 1000000f,6:F2}M shadowCasters={Stat("shadowCasters"),6:F0} skinned={Stat("visibleSkinnedMeshes"),4:F0}");

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
        }

        private static float Stat(string name)
        {
            var t = System.Type.GetType("UnityEditor.UnityStats, UnityEditor");
            var p = t?.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (p == null) return -1f;
            object v = p.GetValue(null);
            return v is int i ? i : v is float f ? f : -1f;
        }

        private static string Classify(Transform tf)
        {
            var t = tf;
            string path = "";
            while (t != null)
            {
                path = t.name + "/" + path;
                if (path.Length > 400) break;
                t = t.parent;
            }
            if (path.Contains("World_V28_WildernessEnrichment")) return "树·荒野成簇";
            if (tf.gameObject.name.ToLowerInvariant().Contains("stylized_tree")) return "树·林丛/城镇/散布";
            if (path.Contains("World_V16_HighDensity_POIs_Camps_Groves/NaturalForestGroves") ||
                path.Contains("World_V16_HighDensity_POIs_Camps_Groves/Settlement_")) return "树·林丛/城镇/散布";
            if (tf.GetComponentInParent<AAAEnemyAgent>() != null || path.Contains("Player_Hero") || path.Contains("Sanctuary_Human_Guards")) return "敌人/角色";
            if (tf.GetComponentInParent<ParticleSystem>() != null || path.Contains("Motes")) return "粒子";
            if (path.Contains("Lanxi") || path.Contains("MirrorSea") || path.Contains("CelestialSea") || path.Contains("Zhongsheng_BOTW_Terrain")) return "地形/水体";
            if (path.Contains("Landmark") || path.Contains("Town") || path.Contains("Gate") || path.Contains("Village") || path.Contains("Walled")) return "地标/建筑/城镇";
            if (tf.GetComponentInParent<ChoppableTreeNode>() != null) return "树·林丛/城镇/散布";
            if (path.Contains("Camp") || path.Contains("Chest") || path.Contains("Foraging") || path.Contains("Brazier") || path.Contains("POI")) return "营地/道具/宝箱";
            return "UI/其他";
        }

        private static long MeshTriangles(Renderer r)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) return mf.sharedMesh.triangles.Length / 3;
            if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) return smr.sharedMesh.triangles.Length / 3;
            return 0;
        }
    }
}
#endif
