#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V26 五倍超大世界（7260m x 7260m = 52.71 km²）全流程构建、全系统零回归审计与 1080P 实机截图工具：
    /// 1. 重新生成 7260m x 7260m 十六大区域、沧溟/镜海/蓝溪三海域、28座传送锚点、18座边疆村镇与16位世界魔王；
    /// 2. 自动串联 V23 深度碰撞体检修复与 7 项物理回归测试（含 ±3598m 边界墙与 540m 天穹）；
    /// 3. 自动串联 V24 写实 PBR 烘焙、7600m IBL 探针、静态合批与性能裁剪；
    /// 4. 自动串联 V25 全员原著属性初始化与 7 项手机端复苏/五行属性单元测试；
    /// 5. 校验 4 个新增极地疆域全部非空（地标+村镇+锚点+25+实体）且总性能预算健康，再输出 7 张 1920x1080 HDR+PostFX 实机图！
    /// </summary>
    public static class V26MegaContinentBuildAndVerifyTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private static readonly string OutDir = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")), "Captures");

        [MenuItem("众生之门 (Zhongsheng)/V26 五倍超大世界构建 · 全系统回归验证 · 实机截图")]
        public static void RunV26FullBuildAuditAndScreenshots()
        {
            Debug.Log("==================== [V26-STAGE 1] 构建 7260m x 7260m (52.71 km²) 超大开放大陆 ====================");
            ZhongshengWorldBuilder.BuildFullOpenWorld();

            Debug.Log("==================== [V26-STAGE 2] 运行 V23 深度碰撞修复与 7 项物理回归验证 ====================");
            bool collisionOk = CollisionAuditAndRepairTool.RunDeepAuditRepairAndVerifyInternal(false);
            if (!collisionOk)
                throw new Exception("[V26-FAIL] V23 碰撞审计与物理射线回归验证存在未通过项！");

            Debug.Log("==================== [V26-STAGE 3] 运行 V24 物理写实画质与全栈性能优化 ====================");
            PhotorealAndPerfUpgradeTool.RunFullPhotorealAndPerfUpgrade(false);

            Debug.Log("==================== [V26-STAGE 4] 运行 V25 手机端复苏与原著属性系统全检 ====================");
            V25AttributeAndMobileAuditTool.RunFullV25Audit(false);

            Debug.Log("==================== [V26-STAGE 5] 执行 V26 五倍超大世界硬性指标与非空验收 ====================");
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new Exception("[V26-FAIL] 无法重新打开已保存主场景: " + ScenePath);

            VerifyV26MegaContinentAssertions();

            Debug.Log("==================== [V27-STAGE 5.5] 重绘地表质感 + 烘焙全境地形图底图 ====================");
            TerrainSurfaceRepainter.Repaint();
            WorldMapAtlasBaker.Bake(false);
            AssetDatabase.Refresh();

            Debug.Log("==================== [V26-STAGE 6] 渲染 7 张 1920x1080 HDR+PostFX 实机验收截图 ====================");
            CaptureV26Screenshots();

            Debug.Log("✅ [V26-COMPLETE] 52.71 km² 五倍超大《众生之门》开放世界全构建、全碰撞、全画质优化、全功能审计与截图验收圆满完成！");
        }

        [MenuItem("众生之门 (Zhongsheng)/V27 游泳物理修复 · 全系统零回归验收")]
        public static void RunSwimmingFixRepairAndFullVerify()
        {
            Debug.Log("==================== [V27-STAGE 1] 运行 V23 水体碰撞清理与 8 项物理回归验证 ====================");
            bool collisionOk = CollisionAuditAndRepairTool.RunDeepAuditRepairAndVerifyInternal(false);
            if (!collisionOk)
                throw new Exception("[V27-FAIL] V23 碰撞审计与物理射线回归验证存在未通过项！");

            Debug.Log("==================== [V27-STAGE 2] 运行 V24 物理写实画质与全栈性能优化（含碰撞守卫） ====================");
            PhotorealAndPerfUpgradeTool.RunFullPhotorealAndPerfUpgrade(false);

            Debug.Log("==================== [V27-STAGE 3] 运行 V25 手机端复苏与原著属性系统全检 ====================");
            V25AttributeAndMobileAuditTool.RunFullV25Audit(false);

            Debug.Log("==================== [V27-STAGE 4] 执行 V26 大大陆验收与 V27 游泳端到端物理验证 ====================");
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new Exception("[V27-FAIL] 无法重新打开主场景: " + ScenePath);

            Physics.SyncTransforms();
            VerifyV26MegaContinentAssertions();
            Debug.Log("✅ [V27-COMPLETE] 三海域水体零碰撞、游泳进出状态机、V23/V24/V25/V26 全系统零回归验收全部通过！");
        }

        [MenuItem("众生之门 (Zhongsheng)/V31 远山林冠填充 + 全系统与游泳回归验收")]
        public static void RunV31CanopyAndFullVerify()
        {
            DistantForestCanopyBuilder.BuildFromMenu();
            RunSwimmingFixRepairAndFullVerify();
            V27MapPreviewTool.ShootAerialOnly();
            Debug.Log("✅ [V31-COMPLETE] 远山林冠填充、游泳物理复检、全系统回归与高空验收截图全部完成！");
        }

        private static void VerifyV26MegaContinentAssertions()
        {
            var terr = Terrain.activeTerrain;
            if (terr == null || terr.terrainData == null)
                throw new Exception("[V26-FAIL] Terrain.activeTerrain 缺失！");
            Vector3 sz = terr.terrainData.size;
            if (Mathf.Abs(sz.x - GameCatalog.WorldSize) > 1f || Mathf.Abs(sz.z - GameCatalog.WorldSize) > 1f || sz.y < 300f)
                throw new Exception($"[V26-FAIL] 地形尺寸非预期: {sz} (期望 {GameCatalog.WorldSize}x360x{GameCatalog.WorldSize})");
            if (!terr.drawInstanced)
                throw new Exception("[V26-FAIL] Terrain.drawInstanced 未开启！");

            var wps = UnityEngine.Object.FindObjectsByType<SpiritWaypoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var agents = UnityEngine.Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var camps = UnityEngine.Object.FindObjectsByType<EnemyCampZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var pots = UnityEngine.Object.FindObjectsByType<CookingPotStation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var trees = UnityEngine.Object.FindObjectsByType<ChoppableTreeNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var mrs = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var cols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var anims = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var pss = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int bosses = 0;
            int celCount = 0, jadeCount = 0, abyssCount = 0, crimCount = 0;
            for (int i = 0; i < agents.Length; i++)
            {
                var a = agents[i];
                if (a == null) continue;
                if (a.role == BotRole.WorldBoss) bosses++;
                var b = GameCatalog.GetBiome(a.transform.position);
                if (b == BiomeId.CelestialSea) celCount++;
                else if (b == BiomeId.JadeSwordPeaks) jadeCount++;
                else if (b == BiomeId.AbyssalGlacier) abyssCount++;
                else if (b == BiomeId.CrimsonCaldera) crimCount++;
            }

            int celWps = 0, jadeWps = 0, abyssWps = 0, crimWps = 0;
            for (int i = 0; i < wps.Length; i++)
            {
                if (wps[i] == null) continue;
                if (wps[i].biome == BiomeId.CelestialSea) celWps++;
                else if (wps[i].biome == BiomeId.JadeSwordPeaks) jadeWps++;
                else if (wps[i].biome == BiomeId.AbyssalGlacier) abyssWps++;
                else if (wps[i].biome == BiomeId.CrimsonCaldera) crimWps++;
            }

            int unculledAnims = 0;
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null && anims[i].cullingMode == AnimatorCullingMode.AlwaysAnimate)
                    unculledAnims++;
            }

            int staticBatched = 0;
            for (int i = 0; i < mrs.Length; i++)
            {
                if (mrs[i] != null && (GameObjectUtility.GetStaticEditorFlags(mrs[i].gameObject) & StaticEditorFlags.BatchingStatic) != 0)
                    staticBatched++;
            }

            if (wps.Length != 28) throw new Exception($"[V26-FAIL] 传送锚点数量={wps.Length} (期望 28)");
            if (bosses != 16) throw new Exception($"[V26-FAIL] 世界魔王数量={bosses} (期望 16)");
            if (pots.Length < 36) throw new Exception($"[V26-FAIL] 烹饪锅数量={pots.Length} (<36)");
            if (mrs.Length >= 135000) throw new Exception($"[V26-FAIL] MeshRenderer数量={mrs.Length} 超出性能上限 (<135000)");
            if (unculledAnims > 0) throw new Exception($"[V26-FAIL] 发现未配置 CullCompletely 的 Animator: {unculledAnims}");

            if (celCount < 12 || jadeCount < 25 || abyssCount < 25 || crimCount < 25)
                throw new Exception($"[V26-FAIL] 极地新大洲内容过空! 沧溟={celCount}, 青岚={jadeCount}, 永冻={abyssCount}, 赤渊={crimCount}");
            if (celWps < 2 || jadeWps < 2 || abyssWps < 2 || crimWps < 2)
                throw new Exception($"[V26-FAIL] 极地新大洲锚点不足! 沧溟={celWps}, 青岚={jadeWps}, 永冻={abyssWps}, 赤渊={crimWps}");

            string[] requiredLandmarks =
            {
                "Landmark_V26_Celestial_Observatory",
                "Landmark_V26_JadeSword_Citadel",
                "Landmark_V26_Abyssal_Glacier_Fortress",
                "Landmark_V26_Crimson_Pyramid_City",
                "CelestialSea_Realistic_Water"
            };
            foreach (string ln in requiredLandmarks)
            {
                if (GameObject.Find(ln) == null)
                    throw new Exception($"[V26-FAIL] 缺少关键 V26 外圈地标或水体: {ln}");
            }

            float areaKm2 = (sz.x * sz.z) / 1_000_000f;
            Debug.Log($"[V26-AUDIT-PASS] Size={sz.x:F0}m×{sz.z:F0}m ({areaKm2:F2}km², {areaKm2 / 10.4976f:F2}x) | MeshRenderers={mrs.Length} (StaticBatched={staticBatched}) | Colliders={cols.Length} | Enemies={agents.Length} (Bosses={bosses}, Outer=[沧溟:{celCount},青岚:{jadeCount},永冻:{abyssCount},赤渊:{crimCount}]) | Camps={camps.Length} | Waypoints={wps.Length} | CookingPots={pots.Length} | Trees={trees.Length} | Particles={pss.Length} | UnculledAnimators={unculledAnims}");

            VerifySwimmingSystemEndToEnd();
        }

        private static void VerifySwimmingSystemEndToEnd()
        {
            Physics.SyncTransforms();
            var terr = Terrain.activeTerrain;
            if (terr == null) throw new Exception("[V27-SWIM-FAIL] Terrain.activeTerrain 缺失！");
            float baseTy = terr.transform.position.y;

            // S1: 3大海域水体对象全部存在、有有效渲染网且 0 Collider 阻挡
            string[] waterNames = { "Lanxi_Realistic_Lake", "MirrorSea_Realistic_Water", "CelestialSea_Realistic_Water" };
            for (int i = 0; i < waterNames.Length; i++)
            {
                var waterGo = GameObject.Find(waterNames[i]);
                if (waterGo == null)
                    throw new Exception($"[V27-SWIM-FAIL] 缺少水体对象: {waterNames[i]}");
                var mr = waterGo.GetComponent<MeshRenderer>();
                var mf = waterGo.GetComponent<MeshFilter>();
                if (mr == null || mf == null || mf.sharedMesh == null)
                    throw new Exception($"[V27-SWIM-FAIL] 水体网格/渲染器缺失: {waterNames[i]}");
                var cols = waterGo.GetComponents<Collider>();
                if (cols != null && cols.Length > 0)
                    throw new Exception($"[V27-SWIM-FAIL] {waterNames[i]} 仍错误挂载 {cols.Length} 个 Collider ({cols[0].GetType().Name})!");
            }

            // S2: 3海域 9 点深水垂直穿透射线（必须穿过 WaterLevel 命中水下 TerrainCollider 且不触发异常跌落保底）
            Vector2[] deepProbes =
            {
                new Vector2(30f, 118f), new Vector2(18f, 165f), new Vector2(-25f, 225f), new Vector2(-20f, 255f),
                new Vector2(160f, 1080f), new Vector2(-160f, 1120f), new Vector2(40f, 1220f),
                new Vector2(420f, 2480f), new Vector2(-420f, 2480f)
            };
            float swimFloatY = GameCatalog.WaterLevel - 1.12f;
            int probePass = 0;
            for (int i = 0; i < deepProbes.Length; i++)
            {
                Vector2 pt = deepProbes[i];
                if (!Physics.Raycast(new Vector3(pt.x, GameCatalog.WaterLevel + 4.0f, pt.y), Vector3.down, out RaycastHit hit, 16f, ~0, QueryTriggerInteraction.Ignore)
                    || !(hit.collider is TerrainCollider)
                    || hit.point.y >= GameCatalog.WaterLevel - 1.2f)
                {
                    throw new Exception($"[V27-SWIM-FAIL] 深水探测点 ({pt.x:F1},{pt.y:F1}) 未能穿透命中水下地形! hit={(hit.collider != null ? hit.collider.name : "NONE")} @ y={(hit.collider != null ? hit.point.y.ToString("F2") : "N/A")}");
                }
                float ty = terr.SampleHeight(new Vector3(pt.x, 0f, pt.y)) + baseTy;
                if (swimFloatY < ty - 4.2f)
                    throw new Exception($"[V27-SWIM-FAIL] ({pt.x:F1},{pt.y:F1}) 浮水高度 {swimFloatY:F2} 低于地形 {ty:F2}-4.2 会误触发 VoidSafety!");
                if (!AAACombatController.ShouldEnterSwimming(swimFloatY, ty) || AAACombatController.ShouldExitSwimming(swimFloatY, ty, false))
                    throw new Exception($"[V27-SWIM-FAIL] ({pt.x:F1},{pt.y:F1}) ty={ty:F2} 状态机未维持深水游泳态!");
                probePass++;
            }

            // S3: 蓝溪木栈道可站立行走，保持干燥不误入水
            Vector3 pierProbe = new Vector3(34f, GameCatalog.WaterLevel + 6.0f, 102.5f);
            if (!Physics.Raycast(pierProbe, Vector3.down, out RaycastHit pierHit, 12f, ~0, QueryTriggerInteraction.Ignore)
                || pierHit.collider == null || pierHit.collider is TerrainCollider || pierHit.point.y < GameCatalog.WaterLevel - 0.5f)
            {
                throw new Exception($"[V27-SWIM-FAIL] 蓝溪木栈道站立射线失败: hit={(pierHit.collider != null ? pierHit.collider.name : "NONE")} @ y={(pierHit.collider != null ? pierHit.point.y.ToString("F2") : "N/A")}");
            }
            float pierTerrY = terr.SampleHeight(pierHit.point) + baseTy;
            if (AAACombatController.ShouldEnterSwimming(pierHit.point.y, pierTerrY))
                throw new Exception($"[V27-SWIM-FAIL] 站在蓝溪木栈道上 y={pierHit.point.y:F2} 不应触发游泳!");

            // S4: 入水 / 浮泳 / 上岸 / 踏坡状态机滞回单元测试
            if (!AAACombatController.ShouldEnterSwimming(7.55f, 3.8f) || AAACombatController.ShouldExitSwimming(7.55f, 3.8f, false))
                throw new Exception("[V27-SWIM-FAIL] S4.1 深水入水判定失败");
            if (AAACombatController.ShouldExitSwimming(7.28f, 4.2f, false))
                throw new Exception("[V27-SWIM-FAIL] S4.2 浮水巡游判定失败");
            if (AAACombatController.ShouldEnterSwimming(7.80f, 7.80f) || !AAACombatController.ShouldExitSwimming(7.80f, 7.80f, true))
                throw new Exception("[V27-SWIM-FAIL] S4.3 浅滩上岸退出失败");
            if (!AAACombatController.ShouldExitSwimming(7.75f, 5.0f, true))
                throw new Exception("[V27-SWIM-FAIL] S4.4 栈道/礁石登岸退出失败");

            Debug.Log($"✅ [V27-SWIM-PASS] 三海域水面Collider=0/3 | 深水穿透与游泳状态验证={probePass}/{deepProbes.Length} | 木栈道干燥行走 y={pierHit.point.y:F2}m | 入水/浮泳/上岸滞回单测全通！");
        }

        private static void CaptureV26Screenshots()
        {
            Directory.CreateDirectory(OutDir);
            var terr = Terrain.activeTerrain;
            float baseTy = terr != null ? terr.transform.position.y : 0f;
            float SampleY(float x, float z) => (terr != null ? terr.SampleHeight(new Vector3(x, 0f, z)) + baseTy : 30f);

            // 1. Far North Celestial Sea 42m Sky Observatory Citadel
            float y1 = SampleY(0f, 2680f);
            RenderSceneShot("v26_shot1_celestial_sea_spire.png",
                new Vector3(-72f, y1 + 36f, 2578f),
                new Vector3(0f, y1 + 18f, 2680f),
                new Vector3(0f, 0f, 2652f), 2200f);

            // 2. Far East Jade Sword Peaks 38m 4-Tier Citadel
            float y2 = SampleY(2680f, 120f);
            RenderSceneShot("v26_shot2_jade_sword_citadel.png",
                new Vector3(2582f, y2 + 32f, 44f),
                new Vector3(2680f, y2 + 16f, 120f),
                new Vector3(2648f, 0f, 120f), 2200f);

            // 3. Far South Abyssal Glacier 36m Sovereign Fortress
            float y3 = SampleY(-280f, -2660f);
            RenderSceneShot("v26_shot3_abyssal_glacier_fortress.png",
                new Vector3(-206f, y3 + 32f, -2564f),
                new Vector3(-280f, y3 + 16f, -2660f),
                new Vector3(-256f, 0f, -2632f), 2200f);

            // 4. Far West Crimson Caldera 34m 5-Tier Pyramid City
            float y4 = SampleY(-2660f, 140f);
            RenderSceneShot("v26_shot4_crimson_pyramid_city.png",
                new Vector3(-2562f, y4 + 34f, 54f),
                new Vector3(-2660f, y4 + 16f, 140f),
                new Vector3(-2628f, 0f, 140f), 2200f);

            // 5. Panoramic High-Altitude Aerial Sightline Spanning Inner -> Mid -> Outer Horizon
            RenderSceneShot("v26_shot5_mega_continent_aerial.png",
                new Vector3(0f, 445f, -1420f),
                new Vector3(0f, 32f, 1480f),
                new Vector3(0f, 0f, 0f), 4800f);

            // 6. Classic Gate Plaza / Town Hub Regression Check
            float y6 = SampleY(0f, 12f);
            RenderSceneShot("v26_shot6_gate_plaza_regression.png",
                new Vector3(1.8f, y6 + 3.2f, 26.5f),
                new Vector3(0f, y6 + 3.2f, -16f),
                new Vector3(0f, 0f, 10f), 780f);

            // 7. 2D World Map Modal (16 Regions + Scrollable 28 Teleport Anchors)
            float y7 = SampleY(0f, 10f);
            RenderWorldMapShot("v26_shot7_world_map_28_anchors.png",
                new Vector3(1.8f, y7 + 2.7f, 23.2f),
                new Vector3(0f, y7 + 2.8f, -16f),
                new Vector3(0f, 0f, 10f));

            Debug.Log($"📸 [V26-SHOTS] 7 张 1920x1080 HDR+PostFX 实机图已保存于: {OutDir}");
        }

        private static void RenderSceneShot(string filename, Vector3 pos, Vector3 lookTarget, Vector3 grassAnchor, float farClip)
        {
            var camGo = new GameObject("TempV26VerifyCam");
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
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            if (Terrain.activeTerrain != null)
            {
                float g = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
                pos.y = Mathf.Max(pos.y, g + 2.5f);
            }
            camGo.transform.position = pos;
            camGo.transform.LookAt(lookTarget);

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            cam.targetTexture = rt;

            var grass = UnityEngine.Object.FindFirstObjectByType<InteractiveGrassField>();
            cam.Render();
            if (grass != null) grass.DrawForVerificationCamera(cam, grassAnchor);
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, filename), tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        private static void RenderWorldMapShot(string filename, Vector3 pos, Vector3 lookTarget, Vector3 grassAnchor)
        {
            var camGo = new GameObject("TempV26MapCam");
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

            if (Terrain.activeTerrain != null)
            {
                float g = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
                pos.y = Mathf.Max(pos.y, g + 2.2f);
            }
            camGo.transform.position = pos;
            camGo.transform.LookAt(lookTarget);

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            cam.targetTexture = rt;

            var sampleSave = new OpenWorldSaveData
            {
                gold = 820, level = 8, hunger = 90f, gatheredTotal = 14, cookedTotal = 6,
                spiritStones = 120, freeAttrPoints = 9,
                race = RaceId.CatYaoguai, hasDualSpiritSpace = true
            };

            var hudHost = new GameObject("Temp_V26_HUD_Preview");
            var hud = hudHost.AddComponent<AAACanvasHUD>();
            hud.EditorBuildAndShowPreview(cam, 3, sampleSave);
            Canvas.ForceUpdateCanvases();

            var grass = UnityEngine.Object.FindFirstObjectByType<InteractiveGrassField>();
            cam.Render();
            if (grass != null) grass.DrawForVerificationCamera(cam, grassAnchor);
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, filename), tex.EncodeToPNG());

            hud.EditorDestroyPreviewCanvas();
            UnityEngine.Object.DestroyImmediate(hudHost);
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
#endif
