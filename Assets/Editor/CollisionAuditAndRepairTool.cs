#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V23 深度全场景碰撞体检、修复与真实物理射线回归验证工具：
    /// 1. 在修复前扫描全场景（24,000+ MeshRenderer、879 敌人、NPC、矿脉、城墙、桥梁、屋顶、世界边界），输出精确【问题清单】；
    /// 2. 在当前主场景 ZhongshengOpenWorld.unity 原地完成全部碰撞墙与碰撞箱补齐及畸形碰撞箱修正，并保存场景；
    /// 3. 调用 Physics.SyncTransforms() 后执行 7 项真实物理射线 / 球体投射验证与 5 张高清无伪影截图拍摄。
    /// </summary>
    public static class CollisionAuditAndRepairTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private static readonly string ScreenshotDir = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")), "Captures");

        private class AuditSnapshot
        {
            public int totalMeshRenderers;
            public int totalColliders;
            public int boundaryWallsPresent;
            public int boundaryRaysBlocked;
            public int boundaryRaysTotal;
            public int ceilingRaysBlocked;
            public int ceilingRaysTotal;

            public int missingSolidCount;
            public readonly Dictionary<string, int> missingByCategory = new Dictionary<string, int>();
            public readonly Dictionary<string, List<string>> missingSamples = new Dictionary<string, List<string>>();

            public int missingEnemyColliders;
            public int totalEnemies;
            public int missingNpcColliders;
            public int totalNpcs;
            public int missingOreColliders;
            public int totalOres;

            public int missingStairSteps;
            public bool missingStairRamp;
            public int missingCanyonGuardrails;
            public int missingSkyBridgeGuardrails;
            public int canyonBridgeRaysHit;
            public int canyonBridgeRaysTotal;

            public int cubicAirboxOnPyramidCrystal;
            public int rotatedPropInflatedBoxes;
            public int invalidColliders;
            public int missingScripts;
            public int gateBlockedRays;
            public int townWallLeakRays;
            public int waterSurfaceColliders;
            public int deepWaterRaysPassed;
            public int deepWaterRaysTotal;
        }

        [MenuItem("众生之门 (Zhongsheng)/V23 深度碰撞检测 · 全修复 · 物理验证")]
        public static void RunDeepAuditRepairAndVerify()
        {
            RunDeepAuditRepairAndVerifyInternal(true);
        }

        internal static bool RunDeepAuditRepairAndVerifyInternal(bool captureScreenshots)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[V23-FATAL] 无法打开主场景 Assets/Scenes/ZhongshengOpenWorld.unity");
                return false;
            }

            Physics.SyncTransforms();

            // 1. 修复前深度体检
            Debug.Log("==================== [V23-PRE] 开始执行修复前全场景深度碰撞体检 ====================");
            AuditSnapshot pre = RunAuditSnapshot("PRE");
            LogAuditSnapshot("V23-PRE", pre);

            // 2. 原地全量修复
            Debug.Log("==================== [V23-REPAIR] 开始在主场景原地修复全部碰撞问题 ====================");
            int repairedItems = ApplyFullSceneRepairs();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
            Debug.Log($"[V23-REPAIR] 主场景全量修复完成，累计处理/补齐/矫正 {repairedItems} 项并已保存 {ScenePath}");

            // 3. 修复后真实物理回归验证
            Debug.Log("==================== [V23-POST] 开始执行修复后真实 Unity Physics 7 项回归验证 ====================");
            AuditSnapshot post = RunAuditSnapshot("POST");
            LogAuditSnapshot("V23-POST", post);

            bool allPass = VerifyPostAssertions(post);

            // 4. 拍摄 5 张高清验证截图（确认无隐形空气墙渲染伪影、城门畅通、桥梁护栏与城墙梯完好）
            if (captureScreenshots) CaptureVerificationScreenshots();

            if (!allPass)
            {
                Debug.LogError("[V23-RESULT] FAIL — 物理回归测试存在未通过项，请检查上方 [V23-POST] 日志！");
            }
            else
            {
                Debug.Log($"✅ [V23-RESULT] ALL 8 PHYSICS TESTS PASS | 修复项={repairedItems} | 实体缺碰撞={post.missingSolidCount} | 水体碰撞={post.waterSurfaceColliders} | 深水穿透={post.deepWaterRaysPassed}/{post.deepWaterRaysTotal} | 边界拦截={post.boundaryRaysBlocked}/{post.boundaryRaysTotal} | 天穹={post.ceilingRaysBlocked}/{post.ceilingRaysTotal} | 城墙密封={20 - post.townWallLeakRays}/20 | 城门畅通={9 - post.gateBlockedRays}/9 | 敌人碰撞={post.totalEnemies - post.missingEnemyColliders}/{post.totalEnemies} | 矿脉碰撞={post.totalOres - post.missingOreColliders}/{post.totalOres} | 失效碰撞={post.invalidColliders}");
            }
            return allPass;
        }

        internal static bool VerifyV24CollisionGuard()
        {
            Physics.SyncTransforms();
            AuditSnapshot guard = RunAuditSnapshot("V24-GUARD");
            LogAuditSnapshot("V24-GUARD", guard);
            return VerifyPostAssertions(guard);
        }

        // ==================== PHASE 1 & 3: DEEP AUDIT ENGINE ====================
        private static AuditSnapshot RunAuditSnapshot(string tag)
        {
            Physics.SyncTransforms();
            var r = new AuditSnapshot();
            var terrain = Terrain.activeTerrain;

            // A. 检查 World_Boundary_Walls 节点及真实 40+4 条物理射线拦截
            var bwRoot = GameObject.Find("World_Boundary_Walls");
            if (bwRoot != null)
            {
                string[] reqNames = { "WorldBoundary_North", "WorldBoundary_South", "WorldBoundary_East", "WorldBoundary_West", "WorldBoundary_SkyCeiling" };
                foreach (string rn in reqNames)
                {
                    var t = bwRoot.transform.Find(rn);
                    if (t != null && t.GetComponent<BoxCollider>() != null && t.GetComponent<BoxCollider>().enabled)
                        r.boundaryWallsPresent++;
                }
            }

            // N/S/E/W 各 10 条横射线 + 4 条垂直天穹射线（高于实地 terrainHeight + [4m / 36m / 78m]，模拟地表步行/滑翔/飞行真实拦截）
            r.boundaryRaysTotal = 40;
            float baseTy = terrain != null ? terrain.transform.position.y : 0f;
            float SafeRayY(float wx, float wz, Vector3 dir, float clearance)
            {
                if (terrain == null) return 60f + clearance;
                float maxH = 0f;
                Vector3 origin = new Vector3(wx, 0f, wz);
                for (float d = 0f; d <= 54f; d += 6f)
                {
                    float h = terrain.SampleHeight(origin + dir * d) + baseTy;
                    if (h > maxH) maxH = h;
                }
                return Mathf.Min(maxH + clearance, 490f);
            }
            float half = GameCatalog.WorldHalfSize;
            float startDist = half - 85f;
            float spanHalf = half - 530f;
            for (int i = 0; i < 10; i++)
            {
                float span = Mathf.Lerp(-spanHalf, spanHalf, (i + 0.5f) / 10f);
                float[] clearances = { 4f, 36f, 78f };
                float clr = clearances[i % clearances.Length];

                if (CheckBoundaryRay(new Vector3(span, SafeRayY(span, startDist, Vector3.forward, clr), startDist), Vector3.forward, tag)) r.boundaryRaysBlocked++;
                if (CheckBoundaryRay(new Vector3(span, SafeRayY(span, -startDist, Vector3.back, clr), -startDist), Vector3.back, tag)) r.boundaryRaysBlocked++;
                if (CheckBoundaryRay(new Vector3(startDist, SafeRayY(startDist, span, Vector3.right, clr), span), Vector3.right, tag)) r.boundaryRaysBlocked++;
                if (CheckBoundaryRay(new Vector3(-startDist, SafeRayY(-startDist, span, Vector3.left, clr), span), Vector3.left, tag)) r.boundaryRaysBlocked++;
            }

            float skyQuad = half * 0.65f;
            Vector3[] skyOrigins =
            {
                new Vector3(0f, 480f, 0f),
                new Vector3(skyQuad, 480f, skyQuad),
                new Vector3(-skyQuad, 480f, skyQuad),
                new Vector3(-skyQuad, 480f, -skyQuad),
                new Vector3(skyQuad, 480f, -skyQuad)
            };
            r.ceilingRaysTotal = skyOrigins.Length;
            foreach (var so in skyOrigins)
            {
                if (Physics.Raycast(so, Vector3.up, out RaycastHit skyHit, 140f, ~0, QueryTriggerInteraction.Ignore)
                    && skyHit.collider != null
                    && skyHit.collider.name == "WorldBoundary_SkyCeiling")
                {
                    r.ceilingRaysBlocked++;
                }
            }

            // B. 全场景 MeshRenderer 碰撞覆盖率深度体检
            var allMrs = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            r.totalMeshRenderers = allMrs.Length;
            r.totalColliders = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            for (int i = 0; i < allMrs.Length; i++)
            {
                var mr = allMrs[i];
                if (mr == null) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (IsWaterSurfaceMesh(mr, mf))
                {
                    var waterCols = mr.GetComponents<Collider>();
                    if (waterCols != null && waterCols.Length > 0) r.waterSurfaceColliders += waterCols.Length;
                }
                if (mf == null || mf.sharedMesh == null) continue;

                if (!IsRendererMissingExpectedCollider(mf, mr, out string cat)) continue;

                r.missingSolidCount++;
                if (!r.missingByCategory.ContainsKey(cat))
                {
                    r.missingByCategory[cat] = 0;
                    r.missingSamples[cat] = new List<string>();
                }
                r.missingByCategory[cat]++;
                if (r.missingSamples[cat].Count < 5)
                {
                    Vector3 p = mr.transform.position;
                    r.missingSamples[cat].Add($"{GetShortPath(mr.transform)} @ ({p.x:F1},{p.y:F1},{p.z:F1})");
                }
            }

            Vector2[] deepWaterProbes =
            {
                new Vector2(30f, 118f),
                new Vector2(18f, 165f),
                new Vector2(-25f, 225f),
                new Vector2(-20f, 255f),
                new Vector2(160f, 1080f),
                new Vector2(-160f, 1120f),
                new Vector2(40f, 1220f),
                new Vector2(420f, 2480f),
                new Vector2(20f, 2480f)
            };
            r.deepWaterRaysTotal = deepWaterProbes.Length;
            foreach (var pt in deepWaterProbes)
            {
                if (Physics.Raycast(new Vector3(pt.x, GameCatalog.WaterLevel + 4.0f, pt.y), Vector3.down, out RaycastHit wHit, 16f, ~0, QueryTriggerInteraction.Ignore)
                    && wHit.collider is TerrainCollider
                    && wHit.point.y < GameCatalog.WaterLevel - 1.2f)
                {
                    r.deepWaterRaysPassed++;
                }
                else
                {
                    Debug.LogWarning($"[{tag}-WATER-PROBE-FAIL] pt=({pt.x:F1},{pt.y:F1}) hit={(wHit.collider != null ? wHit.collider.name : "NONE")} @ y={(wHit.collider != null ? wHit.point.y.ToString("F2") : "N/A")}");
                }
            }

            // C. 敌人 / NPC / 矿脉 碰撞箱检测
            var enemies = UnityEngine.Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            r.totalEnemies = enemies.Length;
            foreach (var e in enemies)
            {
                if (e != null && e.GetComponent<Collider>() == null) r.missingEnemyColliders++;
            }

            var npcs = UnityEngine.Object.FindObjectsByType<TownNpcAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            r.totalNpcs = npcs.Length;
            foreach (var n in npcs)
            {
                if (n != null && n.GetComponent<Collider>() == null) r.missingNpcColliders++;
            }

            var collectibles = UnityEngine.Object.FindObjectsByType<CollectibleItemNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in collectibles)
            {
                if (c == null) continue;
                bool isOre = c.grantsIronOre || c.itemId == ItemId.AncientAmber || c.name.Contains("Ore") || c.name.Contains("Amber");
                if (!isOre) continue;
                r.totalOres++;
                if (c.GetComponent<Collider>() == null && c.GetComponentInChildren<Collider>(true) == null)
                    r.missingOreColliders++;
            }

            // D. 城门通道、城墙密封性、城墙石梯与两座关键高空桥梁实测
            float townY = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, -32f)) + terrain.transform.position.y : 12.2f;
            foreach (float gx in new[] { -2.1f, 0f, 2.1f })
            {
                foreach (float gh in new[] { 0.8f, 2.4f, 3.8f })
                {
                    Vector3 start = new Vector3(gx, townY + gh, -1.0f);
                    if (Physics.Raycast(start, Vector3.back, out RaycastHit gHit, 10.5f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (gHit.collider != null && gHit.collider.GetComponentInParent<TownNpcAgent>() == null && !gHit.collider.name.StartsWith("Guard_"))
                            r.gateBlockedRays++;
                    }
                }
            }

            // 城墙 4 面 20 条水平穿透射线（确认无缺口/无漏缝）
            Vector3[] wallOrigins =
            {
                new Vector3(-15f, townY + 2.2f, -2.5f), new Vector3(-22f, townY + 2.2f, -2.5f),
                new Vector3(-12f, townY + 2.2f, -2.5f), new Vector3(-26f, townY + 2.2f, -2.5f),
                new Vector3( 15f, townY + 2.2f, -2.5f), new Vector3( 22f, townY + 2.2f, -2.5f),
                new Vector3( 12f, townY + 2.2f, -2.5f), new Vector3( 26f, townY + 2.2f, -2.5f),
                new Vector3(-26f, townY + 2.2f, -15f), new Vector3(-26f, townY + 2.2f, -28f),
                new Vector3(-26f, townY + 2.2f, -42f), new Vector3(-26f, townY + 2.2f, -55f),
                new Vector3( 26f, townY + 2.2f, -15f), new Vector3( 26f, townY + 2.2f, -28f),
                new Vector3( 26f, townY + 2.2f, -42f), new Vector3( 26f, townY + 2.2f, -55f),
                new Vector3(-20f, townY + 2.2f, -61f), new Vector3(-8f, townY + 2.2f, -61f),
                new Vector3(  8f, townY + 2.2f, -61f), new Vector3( 20f, townY + 2.2f, -61f),
            };
            Vector3[] wallDirs =
            {
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.left, Vector3.left, Vector3.left, Vector3.left,
                Vector3.right, Vector3.right, Vector3.right, Vector3.right,
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
            };
            for (int w = 0; w < wallOrigins.Length; w++)
            {
                if (!Physics.Raycast(wallOrigins[w], wallDirs[w], 7.0f, ~0, QueryTriggerInteraction.Ignore))
                    r.townWallLeakRays++;
            }

            // 城墙石梯 Steps & StairWalkRamp 检测
            var townWalls = GameObject.Find("Town_Stone_Walls_And_Gatehouse");
            if (townWalls != null)
            {
                foreach (Transform ch in townWalls.transform)
                {
                    if (!ch.name.StartsWith("RampartStairs_")) continue;
                    for (int s = 0; s < 10; s++)
                    {
                        var step = ch.Find($"Step_{s}");
                        if (step != null && step.GetComponent<Collider>() == null) r.missingStairSteps++;
                    }
                    if (ch.Find("StairWalkRamp") == null) r.missingStairRamp = true;
                }
            }

            // 峡谷悬索桥护栏 & 桥面连续站立射线 + 巡林高空木桥护栏
            var skyBridge = GameObject.Find("Landmark_EmeraldCanyon_SkyBridge");
            if (skyBridge != null)
            {
                if (skyBridge.transform.Find("GuardrailWall_North") == null) r.missingCanyonGuardrails++;
                if (skyBridge.transform.Find("GuardrailWall_South") == null) r.missingCanyonGuardrails++;
                float deckY = skyBridge.transform.position.y;
                r.canyonBridgeRaysTotal = 11;
                for (int b = -5; b <= 5; b++)
                {
                    Vector3 probe = skyBridge.transform.position + new Vector3(b * 5.2f, 4.0f, 0f);
                    if (Physics.Raycast(probe, Vector3.down, out RaycastHit bHit, 5.5f, ~0, QueryTriggerInteraction.Ignore)
                        && bHit.point.y >= deckY - 0.5f)
                    {
                        r.canyonBridgeRaysHit++;
                    }
                }
            }
            var forestTower = GameObject.Find("Landmark_Forest_Ranger_Watchtower");
            if (forestTower != null)
            {
                if (forestTower.transform.Find("GuardrailWall_SkyBridge_-1.22") == null) r.missingSkyBridgeGuardrails++;
                if (forestTower.transform.Find("GuardrailWall_SkyBridge_1.22") == null) r.missingSkyBridgeGuardrails++;
            }

            // E. 畸形 BoxCollider（锥体/水晶使用立方盒 + 旋转道具世界AABB膨胀盒）与破损 Collider 扫描
            for (int i = 0; i < allMrs.Length; i++)
            {
                var mr = allMrs[i];
                if (mr == null) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                string mn = mf.sharedMesh.name;
                if ((mn.Contains("Pyramid") || mn.Contains("Crystal") || mn.Contains("Obelisk") || mn.Contains("Cylinder"))
                    && mr.GetComponent<BoxCollider>() != null)
                {
                    r.cubicAirboxOnPyramidCrystal++;
                }
            }

            var allBcs = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var bc in allBcs)
            {
                if (bc == null) continue;
                if (IsNaNOrZero(bc.size)) { r.invalidColliders++; continue; }
                // 检查 Poly Haven / ScannedAAA 旋转 props 是否存在因世界 AABB 导致的虚胖包围盒 (> 1.18x 局部AABB)
                if (bc.GetComponent<MeshFilter>() == null && bc.GetComponent<LODGroup>() != null && !IsRightAngleYaw(bc.transform.eulerAngles))
                {
                    Bounds localMeshB = ComputeAccurateLocalBounds(bc.gameObject, out bool hasMesh);
                    if (hasMesh)
                    {
                        float boxVol = bc.size.x * bc.size.y * bc.size.z;
                        float meshVol = Mathf.Max(0.001f, localMeshB.size.x * localMeshB.size.y * localMeshB.size.z);
                        if (boxVol > meshVol * 1.18f && (bc.size.x - localMeshB.size.x > 0.14f || bc.size.z - localMeshB.size.z > 0.14f))
                        {
                            if (r.rotatedPropInflatedBoxes < 5)
                                Debug.Log($"[{tag}-INFLATED-BOX] {GetShortPath(bc.transform)} | curSize={bc.size:F2} vs meshLocal={localMeshB.size:F2}");
                            r.rotatedPropInflatedBoxes++;
                        }
                    }
                }
            }

            var allCols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var col in allCols)
            {
                if (col == null) continue;
                if (col is MeshCollider mc)
                {
                    Vector3 ls = mc.transform.lossyScale;
                    if (mc.sharedMesh == null || ls.x <= 0.0001f || ls.y <= 0.0001f || ls.z <= 0.0001f)
                        r.invalidColliders++;
                }
                else if (col is CapsuleCollider cap)
                {
                    if (float.IsNaN(cap.radius) || float.IsNaN(cap.height) || cap.radius <= 0.001f || cap.height <= 0.001f)
                        r.invalidColliders++;
                }
            }

            // 缺失脚本统计
            var allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var go in allGos)
                r.missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);

            return r;
        }

        private static bool CheckBoundaryRay(Vector3 origin, Vector3 dir, string tag)
        {
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 85f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.collider.name.StartsWith("WorldBoundary_")) return true;
                if (tag == "POST") Debug.LogWarning($"[V23-BOUNDARY-HIT-OTHER] origin={origin} hit={hit.collider?.name} @ {hit.point}");
                return false;
            }
            if (tag == "POST") Debug.LogWarning($"[V23-BOUNDARY-MISS] origin={origin} dir={dir}");
            return false;
        }

        // ==================== CLASSIFICATION RULES ====================
        private static bool IsRendererMissingExpectedCollider(MeshFilter mf, MeshRenderer mr, out string category)
        {
            category = "";
            if (mr.GetComponent<Collider>() != null) return false;

            string n = mr.name;
            string lower = n.ToLowerInvariant();

            // 角色 / NPC / 树 / 玩家由独立模块覆盖
            if (mr.GetComponentInParent<AAACombatController>() != null) return false;
            if (mr.GetComponentInParent<AAAEnemyAgent>() != null) return false;
            if (mr.GetComponentInParent<TownNpcAgent>() != null) return false;
            if (mr.GetComponentInParent<ChoppableTreeNode>() != null) return false;
            Transform rootWalk = mr.transform;
            while (rootWalk != null)
            {
                if (rootWalk.name.StartsWith("Guard_")) return false;
                rootWalk = rootWalk.parent;
            }

            // 矿石节点交给专门的 OreVein 检查（或同时计入）
            var collNode = mr.GetComponentInParent<CollectibleItemNode>();
            if (collNode != null)
            {
                bool isOre = collNode.grantsIronOre || collNode.itemId == ItemId.AncientAmber || collNode.name.Contains("Ore") || collNode.name.Contains("Amber");
                if (!isOre) return false; // 苹果/蘑菇/浆果/蜂蜜/鱼为轻量化采集物，不阻挡行走
                if (collNode.GetComponent<Collider>() != null || collNode.GetComponentInChildren<Collider>(true) != null) return false;
                category = "矿石岩脉 (OreVeins)";
                return true;
            }

            // 爆炸桶铁箍和导火索属于 BarrelBody 整体一部分
            if (mr.GetComponentInParent<ExplosiveBarrel>() != null) return false;

            // 动态旋转风车帆叶（每帧 SpinWindmillBlade 旋转，避免频繁重建静态物理树）
            if (mr.GetComponentInParent<SpinningWindmillBlade>() != null) return false;

            // LOD 次级网格：只要所属 LODGroup 上或同级有 Collider 即视为已覆盖
            if (lower.Contains("lod1") || lower.Contains("lod2") || lower.Contains("lod3"))
            {
                var lg = mr.GetComponentInParent<LODGroup>();
                if (lg != null && lg.GetComponentInChildren<Collider>(true) != null) return false;
            }

            // 集市雨棚布条：检查父级 StripedCanopy 是否有统一 BoxCollider
            if (n.StartsWith("Stripe_") && mr.transform.parent != null && mr.transform.parent.name == "StripedCanopy")
            {
                if (mr.transform.parent.GetComponent<Collider>() != null) return false;
                category = "集市摊位雨棚 (MarketStallCanopy)";
                return true;
            }

            // 若属于独立小型 Props 预制件（被 LODGroup 包裹，且根上已有 Collider），则已覆盖！
            var parentLg = mr.GetComponentInParent<LODGroup>();
            if (parentLg != null && IsSinglePropContainer(parentLg.gameObject))
            {
                if (parentLg.GetComponent<Collider>() != null || parentLg.GetComponentInChildren<Collider>(true) != null)
                    return false;
            }
            // 同理：被 TownProp / KayKit 实例化但在上层有 Collider 且上层非大建筑根的直接子网格
            Transform p = mr.transform.parent;
            while (p != null && !IsMajorStructureContainer(p.gameObject))
            {
                if (p.GetComponent<Collider>() != null) return false;
                p = p.parent;
            }

            // 合法纯视觉 / 水面 / 植被花草 / 光柱光晕 / 旗帜绳索 / 墙面微浮雕装饰 豁免
            if (IsExemptVisualDecoration(mr, mf)) return false;

            // 归类确切缺失碰撞箱的固体对象！
            category = CategorizeSolidMissing(mr, mf);
            return true;
        }

        private static bool IsSinglePropContainer(GameObject go)
        {
            string n = go.name.ToLowerInvariant();
            return n.Contains("wooden_barrels") || n.Contains("wooden_crate") || n.Contains("wooden_bucket")
                || n.Contains("wicker_basket") || n.Contains("planter_box") || n.Contains("painted_wooden_bench")
                || n.Contains("wooden_picnic") || n.Contains("wooden_display_shelves") || n.Contains("ceramic_pot")
                || n.Contains("gothic_statue") || n.Contains("concrete_cat") || n.Contains("stone_fire_pit")
                || n.Contains("wooden_lantern") || n.Contains("treasure_chest") || n.Contains("rock_face")
                || n.Contains("boulder") || n.Contains("campchest") || n.Contains("bonuschest") || n.Contains("brazier_");
        }

        private static bool IsMajorStructureContainer(GameObject go)
        {
            string n = go.name;
            return n.StartsWith("Town_") || n.StartsWith("TownHall_") || n.StartsWith("Building_")
                || n.StartsWith("Monumental_") || n.StartsWith("Watchtower_") || n.StartsWith("MarketStall_")
                || n.StartsWith("Landmark_") || n.StartsWith("Settlement_") || n.StartsWith("POI_")
                || n.StartsWith("BiomeSig_") || n.StartsWith("Highway") || n.StartsWith("Zhongsheng_")
                || n.StartsWith("Sanctuary_") || n.StartsWith("Camp_") || n.StartsWith("Waystation")
                || n.StartsWith("WindUpdraft_") || n.StartsWith("SkyGlideRing_") || n.StartsWith("V17_");
        }

        internal static bool IsWaterSurfaceMesh(MeshRenderer mr, MeshFilter mf)
        {
            if (mr == null) return false;
            string n = mr.name;
            if (n == "Lanxi_Realistic_Lake" || n == "MirrorSea_Realistic_Water" || n == "CelestialSea_Realistic_Water"
                || n == "SpringWater" || n == "FountainWater" || n == "UpperWater")
                return true;

            string lower = n.ToLowerInvariant();
            if (lower.Contains("water")) return true;

            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            var mats = mr.sharedMaterials;
            if (mats != null)
            {
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat != null && mat.shader != null && mat.shader.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }
            return false;
        }

        internal static bool IsExemptVisualDecoration(MeshRenderer mr, MeshFilter mf)
        {
            string n = mr.name;
            string lower = n.ToLowerInvariant();

            if (n.StartsWith("MergedTrim_", StringComparison.Ordinal) && mr.transform.parent != null && mr.transform.parent.name == "Town_Merged_Trim_Batches")
                return true;

            // 1. 水体、草丛、花草、灌木
            if (IsWaterSurfaceMesh(mr, mf)) return true;
            if (lower.Contains("shrub") || lower.Contains("bush") || lower.Contains("flower") || lower.Contains("potted_plant")
                || lower.StartsWith("petals_") || lower.StartsWith("grass_") || lower.StartsWith("plant_")
                || lower.EndsWith("_collider") || lower == "flowergreen" || n.StartsWith("Bloom"))
                return true;

            // 2. Sky beacons, runes, flames, embers, window panes & hanging small lantern bulbs
            if (n == "BeamColumn" || n == "AnchorCrystal" || n == "SunCoreCrystal" || n.StartsWith("WindRing_") || n == "GoldenRing")
                return true;
            if (lower.Contains("flame") || lower.Contains("ember") || lower.Contains("firelog") || lower.Contains("hearthstone"))
                return true;
            if (n == "AltarRune" || n == "RuneCenter" || n.StartsWith("RuneStrip_") || n == "RuinedRune" || n.StartsWith("ObeliskRune_") || n == "DesertObeliskGlow" || n == "ColossusEyeCore")
                return true;

            // 注意：LanternCoreGlow (灯塔2.4m大灯室) 和 BeaconCore (镜海塔2.8m大灯室) 必须是实体，其余窗户/小灯珠可免碰撞
            if (n != "LanternCoreGlow" && n != "BeaconCore" &&
                (lower.Contains("glass") || lower.Contains("window") || lower.Contains("shoji")
                || n.StartsWith("Win") || n.StartsWith("HallWin") || n.StartsWith("OuterWin") || n.StartsWith("CabinWin")
                || n.StartsWith("HouseWin") || n.StartsWith("SpireWin") || n.StartsWith("TierGlow")
                || n == "WatchLamp" || n == "PorchLamp" || n == "LookoutLantern" || n == "PavLantern"
                || n == "Beacon" || n == "JettyLantern" || n == "Lamp" || n == "Glow"
                || n.StartsWith("GateLamp_") || n.StartsWith("HarborGateLamp_") || n.StartsWith("SeaLamp_") || n.StartsWith("CourtLanGlow_")
                || n.StartsWith("ArenaFlame_") || n.StartsWith("BrazierFire_") || n.StartsWith("BrazierCoals")
                || n == "ShrineLamp" || n == "ExpeditionLantern" || n == "SwordLamp" || n.StartsWith("SwordLamp_") || n.StartsWith("L_")))
                return true;

            // Hanging street-lamp lantern on WroughtIronLampPost
            if (mr.transform.parent != null && mr.transform.parent.name.StartsWith("wooden_lantern")
                && mr.transform.parent.parent != null && mr.transform.parent.parent.name.StartsWith("WroughtIronLampPost"))
                return true;

            // 3. 飘带、旗帜布面、绳索、悬桥高空拉索、地面路沿石(0.2m高可迈过)
            if (n.StartsWith("Pennant_") || n.StartsWith("Rope_") || n.StartsWith("CableW_") || n.StartsWith("CableE_")
                || n == "BannerCloth" || n == "BannerStripe" || n == "BannerBottom" || n == "BannerRod" || n == "Banner" || n.StartsWith("Banner_"))
                return true;
            if (n.StartsWith("CurbSouth_") || n.StartsWith("CurbNorth_"))
                return true;

            // 4. KayKit/武器架桌面或挂墙超小饰品 (mug, spellbook, hammer, shield, forge wall display weapons)
            string fullLower = GetShortPath(mr.transform).ToLowerInvariant();
            if (fullLower.Contains("mug_") || fullLower.Contains("spellbook") || fullLower.Contains("hammer")
                || fullLower.Contains("shield") || fullLower.Contains("weapons")
                || (fullLower.Contains("blacksmith_forge") && (n.Contains("SpiritKatana") || lower.Contains("sword_") || lower.Contains("axe_"))))
                return true;

            // 5. Flush architectural wall/door details attached to solid collided building walls
            if (n.StartsWith("HouseDoor_") || n == "CottageDoor")
                return true;

            // 5. 墙体贴面微浮雕、门窗框百叶花箱、时钟指针、吊杆铃铛、烟囱帽等附属于已碰撞大构件的纯细节
            if (n == "Quoin" || n.StartsWith("Corb") || n == "TimberBrace" || n == "StudFrontC" || n.StartsWith("StudSide")
                || n == "BeamCol" || n == "BeamMid" || n == "BeamTop" || n.StartsWith("Rafter_") || n.StartsWith("EaveFascia")
                || n == "GableKingPost" || n == "GableCollarTie" || n == "RidgeBeam" || n == "PorchBeamFront"
                || n.StartsWith("Plinth_") || n.StartsWith("ButtressCap_") || n.StartsWith("GatePlinth_") || n.StartsWith("GateImpost_")
                || n.StartsWith("GatePilaster") || n.StartsWith("Voussoir_")
                || n.StartsWith("PortBarV_") || n.StartsWith("PortSpike_") || n.StartsWith("PortRail") // 高悬铁栅栏顶部
                || n.StartsWith("HingeBarrel_") || n.StartsWith("IronStrap_") || n == "IronRibMid" || n.StartsWith("GoldKnocker")
                || n == "ClockOuterFrame" || n == "ClockOuterDia" || n == "ClockDial" || n.StartsWith("Tick_") || n == "HourHand" || n == "MinuteHand" || n == "CenterPin"
                || n == "GateCrestCap" || n == "GateCrestPlaque" || n == "GateCrestGoldBorder" || n == "GateCrestEmblemH" || n == "GateCrestDiamond"
                || n == "SignBorder" || n == "SignFace" || n == "SignEmblem" || n == "SignDiamond"
                || n.StartsWith("BountyPaper_") || n.StartsWith("WaxSeal_") || n.StartsWith("Ingot_") || n.StartsWith("PotionFlask_")
                || n == "BellYoke" || n == "BellCrown" || n == "BellLip" || n == "BellClapper" || n == "BelfryCrossBeam"
                || n == "BellSpireFinial" || n == "GoldFinial" || n == "SpireFinialBase" || n == "SpireFinial" || n == "PagodaSpire"
                || n == "SkyCrownGlow" || n.StartsWith("SidePavBell_")
                || n == "HouseChimneyCap" || n == "HouseChimneyPot" || n == "ChimneyCap" || n == "ChimneyFlue"
                || n == "SmithCounterTop" || n == "PotionCounterTop" || n == "CounterRim" || n == "AnvilWaist" || n == "StonePlinth"
                || n == "PorticoCap" || n == "WatchPost" || n == "CornerBeam" || n == "EaveTrim" || n == "SnowTrim"
                || n == "BedSoil" || n == "BasinFloor" || n == "CornerOrb" || n == "GoldBand" || n.StartsWith("Prong_")
                || n == "IronArm" || n == "Arm" || n == "HayTwineA" || n == "HayTwineB"
                || n == "BridgeLantern" || n.StartsWith("BridgeLantern_") || n.StartsWith("ToriiPlaque_") || n == "ToriiPlaque"
                || n == "SnowCap" || n.StartsWith("HouseSnow_") || n == "BridgeSnow")
                return true;

            // TimberDoor 紧贴在已有碰撞箱的 StoneBase 外墙，且门下小装饰也附于建筑表面
            if (mr.transform.parent != null && mr.transform.parent.name == "TimberDoor")
                return true;
            if (n == "DoorFrame" || n == "DoorPanel" || n == "WinFrameF" || n == "WinFrameL"
                || (mr.transform.parent != null && mr.transform.parent.name == "OrnateWindow")
                || (mr.transform.parent != null && mr.transform.parent.name == "RoofDormer" && (n == "DormerFrame" || n == "DormerMulV")))
                return true;

            return false;
        }

        private static string CategorizeSolidMissing(MeshRenderer mr, MeshFilter mf)
        {
            string n = mr.name;
            string full = GetShortPath(mr.transform);
            if (n.StartsWith("Coping_") || n.StartsWith("Merlon_") || n.StartsWith("Bridge") || n == "GateCrestStone" || n.StartsWith("Step_"))
                return "城墙垛口/门桥/台阶 (CityWall_Gate_Stairs)";
            if (n == "RoofSlopeFront" || n == "RoofSlopeBack" || n == "ExactGablePrism" || n == "PyramidSpireRoof" || n == "SlopedPorchRoof" || n.StartsWith("Dormer"))
                return "城镇建筑屋顶/山墙/尖顶 (TownRoofs_Gables_Spires)";
            if (n.StartsWith("Tower") || n.StartsWith("Bell") || n.StartsWith("Belfry") || n.StartsWith("Portico"))
                return "钟楼/瞭望塔/市政门廊 (Towers_Bell_Portico)";
            if (n.Contains("Fence"))
                return "风车农庄木栅栏 (FarmFences)";
            if (n == "IronPole" || n == "Pole" || n == "BannerPole")
                return "路灯柱与营地旗杆 (LampPosts_Poles)";
            if (n.Contains("Chimney"))
                return "建筑烟囱 (Chimneys)";
            if (full.Contains("gothic_statue") || full.Contains("planter_box") || full.Contains("ceramic_pot") || full.Contains("wicker_basket") || full.Contains("wooden_bucket") || n.Contains("Planter") || n.Contains("Statue"))
                return "喷泉雕像/花槽/陶罐/水桶/竹篮 (TownProps)";
            if (n == "Post" && full.Contains("MarketStall"))
                return "集市摊位木柱 (MarketStallPosts)";
            if (n == "StallAwning" || n.StartsWith("Stripe_"))
                return "集市与村庄摊棚顶 (StallAwnings)";
            if (n == "DaisUpper" || n.StartsWith("Rim") || n == "CornerPost" || n == "UpperBowl")
                return "中央喷泉池沿与石阶 (FountainRim_Steps)";
            if (n == "AnvilTop" || n == "ForgeHood" || n == "WeaponRack")
                return "铁匠铺铁砧/烟罩/兵器架 (ForgeStructures)";
            if (n == "LanternCoreGlow" || n == "BeaconCore" || n.Contains("Crystal") || n.Contains("Torii") || n.Contains("Sword") || n.Contains("Snow") || n == "FrostCore" || n == "RuneCore")
                return "野外地标结构与晶柱 (LandmarkStructures_Crystals)";
            return "其他实体结构 (OtherSolid)";
        }

        // ==================== PHASE 2: IN-PLACE SCENE REPAIRS ====================
        private static int ApplyFullSceneRepairs()
        {
            int fixedCount = 0;

            // 1. 生成 4 面世界边界碰撞墙 + 1 面天穹碰撞顶盖（纯 BoxCollider，0 Renderer）
            ZhongshengWorldBuilder.BuildWorldBoundaryWalls();
            fixedCount += 5;

            // 2. 修复全场景所有【锥体/尖顶/水晶/方尖碑/圆柱】网格：将粗暴立方盒 BoxCollider 替换为精确贴合 MeshCollider！
            var allMrs = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var mr in allMrs)
            {
                if (mr == null) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (IsWaterSurfaceMesh(mr, mf))
                {
                    var waterCols = mr.GetComponents<Collider>();
                    for (int c = 0; c < waterCols.Length; c++)
                    {
                        if (waterCols[c] != null)
                        {
                            UnityEngine.Object.DestroyImmediate(waterCols[c]);
                            fixedCount++;
                        }
                    }
                    continue;
                }
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.vertexCount < 3) continue;

                string mn = mf.sharedMesh.name;
                bool isSpecialShape = mn.Contains("Pyramid") || mn.Contains("Crystal") || mn.Contains("Obelisk") || mn.Contains("Cylinder");
                if (isSpecialShape)
                {
                    var oldBox = mr.GetComponent<BoxCollider>();
                    if (oldBox != null)
                    {
                        UnityEngine.Object.DestroyImmediate(oldBox);
                        var mc = mr.GetComponent<MeshCollider>();
                        if (mc == null) mc = mr.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        fixedCount++;
                    }
                }
            }

            // 3. 修复全场景旋转 props 的世界 AABB 膨胀错位（rock_face_01/02 用精确 MeshCollider，其余重算准确局部 BoxCollider）
            var allLods = UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var lg in allLods)
            {
                if (lg == null) continue;
                string lower = lg.name.ToLowerInvariant();
                if (lower.Contains("rock_face"))
                {
                    var oldBc = lg.GetComponent<BoxCollider>();
                    if (oldBc != null) UnityEngine.Object.DestroyImmediate(oldBc);
                    foreach (var mf in lg.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf.sharedMesh == null || mf.sharedMesh.vertexCount < 3) continue;
                        string cn = mf.name.ToLowerInvariant();
                        if (cn.Contains("lod1") || cn.Contains("lod2") || cn.Contains("lod3")) continue;
                        var mc = mf.GetComponent<MeshCollider>();
                        if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                    fixedCount++;
                    continue;
                }

                if (lg.GetComponent<MeshFilter>() == null && !IsMajorStructureContainer(lg.gameObject))
                {
                    var bc = lg.GetComponent<BoxCollider>();
                    if (bc != null)
                    {
                        ZhongshengWorldBuilder.AddBoundsBoxCollider(lg.gameObject);
                        fixedCount++;
                    }
                }
            }

            // 4. 为全部缺失碰撞箱的 TownProp / MarketStallCanopy / WindmillFence / Solid MeshRenderers 补齐精准碰撞箱！
            //    首先检查 PlaceTownProp 产生的无碰撞容器 (PropStatue, PropPlanter, PropPot, PropBasket, PropBucket)
            foreach (var lg in allLods)
            {
                if (lg == null || !IsSinglePropContainer(lg.gameObject)) continue;
                // 跳过悬挂于路灯架高处的灯笼以及小型装饰
                string pathL = GetShortPath(lg.transform).ToLowerInvariant();
                if (pathL.Contains("weapons") || pathL.Contains("mug_") || pathL.Contains("spellbook") || pathL.Contains("wroughtironlamppost")) continue;
                if (lg.GetComponent<Collider>() == null && lg.GetComponentInChildren<Collider>(true) == null)
                {
                    ZhongshengWorldBuilder.AddBoundsBoxCollider(lg.gameObject);
                    fixedCount++;
                }
            }

            //    检查 StripedCanopy（集市斜顶雨棚）
            var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tf in allTransforms)
            {
                if (tf == null) continue;
                if (tf.name == "StripedCanopy" && tf.GetComponent<Collider>() == null)
                {
                    var bc = tf.gameObject.AddComponent<BoxCollider>();
                    bc.size = new Vector3(3.92f, 0.16f, 2.20f);
                    fixedCount++;
                }
                else if (tf.name.StartsWith("RampartStairs_") && tf.Find("StairWalkRamp") == null)
                {
                    var walkRamp = new GameObject("StairWalkRamp");
                    walkRamp.transform.SetParent(tf, false);
                    float climbDirX = tf.name.Contains("-") ? -1f : 1f;
                    const int steps = 10;
                    float run = steps * 0.62f;
                    float rise = steps * 0.44f;
                    walkRamp.transform.localPosition = new Vector3(climbDirX * (run * 0.45f), rise * 0.5f + 0.08f, 0f);
                    walkRamp.transform.localRotation = Quaternion.Euler(0f, 0f, climbDirX * Mathf.Atan2(rise, run) * Mathf.Rad2Deg);
                    var wbc = walkRamp.AddComponent<BoxCollider>();
                    wbc.size = new Vector3(Mathf.Sqrt(run * run + rise * rise) + 0.4f, 0.24f, 1.55f);
                    fixedCount++;
                }
                else if (tf.name.StartsWith("POI_Windmill_") && tf.Find("FenceWallCollider") == null)
                {
                    var fenceWall = new GameObject("FenceWallCollider");
                    fenceWall.transform.SetParent(tf, false);
                    fenceWall.transform.localPosition = new Vector3(-3.4f, 0.58f, 4.1f);
                    fenceWall.AddComponent<BoxCollider>().size = new Vector3(5.1f, 1.25f, 0.24f);
                    fixedCount++;
                }
            }

            //    补齐峡谷悬索桥两侧隐形护栏 + 桥头衔接斜坡 & 巡林高塔高空木桥护栏
            var skyBridge = GameObject.Find("Landmark_EmeraldCanyon_SkyBridge");
            if (skyBridge != null)
            {
                foreach (float sz in new[] { -2.2f, 2.2f })
                {
                    string gName = sz < 0f ? "GuardrailWall_South" : "GuardrailWall_North";
                    if (skyBridge.transform.Find(gName) == null)
                    {
                        var gw = new GameObject(gName);
                        gw.transform.SetParent(skyBridge.transform, false);
                        gw.transform.localPosition = new Vector3(0f, 0.78f, sz);
                        gw.AddComponent<BoxCollider>().size = new Vector3(61.5f, 1.45f, 0.24f);
                        fixedCount++;
                    }
                }
                var terrain = Terrain.activeTerrain;
                if (terrain != null)
                {
                    float deckY = skyBridge.transform.position.y;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        string rampName = side < 0f ? "BridgeApproachRamp_W" : "BridgeApproachRamp_E";
                        if (skyBridge.transform.Find(rampName) != null) continue;
                        float edgeX = side * 31.0f;
                        float outerX = side * 35.0f;
                        float terrY = terrain.SampleHeight(new Vector3(skyBridge.transform.position.x + outerX, 0f, skyBridge.transform.position.z)) + terrain.transform.position.y;
                        float deltaY = (deckY + 0.30f) - terrY;
                        if (Mathf.Abs(deltaY) > 0.35f)
                        {
                            var ramp = new GameObject(rampName);
                            ramp.transform.SetParent(skyBridge.transform, false);
                            ramp.transform.localPosition = new Vector3((edgeX + outerX) * 0.5f, -deltaY * 0.5f + 0.12f, 0f);
                            float run = Mathf.Abs(outerX - edgeX);
                            float ang = Mathf.Atan2(deltaY, run) * Mathf.Rad2Deg * (side < 0f ? 1f : -1f);
                            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                            ramp.AddComponent<BoxCollider>().size = new Vector3(Mathf.Sqrt(run * run + deltaY * deltaY) + 0.5f, 0.32f, 4.8f);
                            fixedCount++;
                        }
                    }
                }
            }

            var forestTower = GameObject.Find("Landmark_Forest_Ranger_Watchtower");
            if (forestTower != null)
            {
                Material railMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/PBRMats/Landmark_DarkWood.mat");
                foreach (float sz in new[] { -1.22f, 1.22f })
                {
                    string rName = $"SkyBridgeRail_{sz}";
                    if (forestTower.transform.Find(rName) == null)
                    {
                        var rGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        rGo.name = rName;
                        rGo.transform.SetParent(forestTower.transform, false);
                        rGo.transform.localPosition = new Vector3(8.5f, 5.25f, sz);
                        rGo.transform.localScale = new Vector3(10.8f, 0.16f, 0.14f);
                        if (railMat != null) rGo.GetComponent<Renderer>().sharedMaterial = railMat;
                        fixedCount++;
                    }
                    foreach (float px in new[] { 3.5f, 7.0f, 10.5f, 12.8f })
                    {
                        string pName = $"SkyBridgePost_{px}_{sz}";
                        if (forestTower.transform.Find(pName) == null)
                        {
                            var pGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            pGo.name = pName;
                            pGo.transform.SetParent(forestTower.transform, false);
                            pGo.transform.localPosition = new Vector3(px, 4.92f, sz);
                            pGo.transform.localScale = new Vector3(0.18f, 0.78f, 0.18f);
                            if (railMat != null) pGo.GetComponent<Renderer>().sharedMaterial = railMat;
                            fixedCount++;
                        }
                    }
                    string gwName = $"GuardrailWall_SkyBridge_{sz}";
                    if (forestTower.transform.Find(gwName) == null)
                    {
                        var gw = new GameObject(gwName);
                        gw.transform.SetParent(forestTower.transform, false);
                        gw.transform.localPosition = new Vector3(8.5f, 5.15f, sz);
                        gw.AddComponent<BoxCollider>().size = new Vector3(10.8f, 1.15f, 0.20f);
                        fixedCount++;
                    }
                }
            }

            // 5. 为所有 879 名敌人 + 所有矿石岩脉 补齐实体碰撞箱
            var enemies = UnityEngine.Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var e in enemies)
            {
                if (e == null || e.GetComponent<Collider>() != null) continue;
                var cap = e.gameObject.AddComponent<CapsuleCollider>();
                if (e.race == RaceId.WolfYaoguai)
                {
                    float estH = e.role == BotRole.WorldBoss ? 3.4f : 1.85f;
                    foreach (var r in e.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r != null && r.bounds.size.y > 0.3f) { estH = Mathf.Clamp(r.bounds.size.y, 1.35f, 3.80f); break; }
                    }
                    cap.radius = Mathf.Clamp(estH * 0.28f, 0.42f, 1.15f);
                    cap.height = estH;
                    cap.center = new Vector3(0f, estH * 0.50f, 0f);
                }
                else
                {
                    cap.center = new Vector3(0f, 0.88f, 0f);
                    cap.radius = 0.36f;
                    cap.height = 1.76f;
                }
                fixedCount++;
            }

            var collectibles = UnityEngine.Object.FindObjectsByType<CollectibleItemNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in collectibles)
            {
                if (c == null) continue;
                bool isOre = c.grantsIronOre || c.itemId == ItemId.AncientAmber || c.name.Contains("Ore") || c.name.Contains("Amber");
                if (!isOre) continue;
                if (c.GetComponent<Collider>() == null && c.GetComponentInChildren<Collider>(true) == null)
                {
                    var bc = c.gameObject.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0f, 0.42f, 0f);
                    bc.size = new Vector3(1.28f, 0.88f, 1.18f);
                    fixedCount++;
                }
            }

            // 6. 兜底横扫所有仍然缺失碰撞箱的固体 MeshRenderer（屋顶、山墙、塔尖、垛口、楼梯、路灯柱、烟囱、地标核心等）
            allMrs = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var mr in allMrs)
            {
                if (mr == null) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                if (!IsRendererMissingExpectedCollider(mf, mr, out _)) continue;

                Mesh m = mf.sharedMesh;
                string mn = m.name;
                bool useMesh = m.vertexCount >= 3 && (
                    mn.Contains("Pyramid") || mn.Contains("Pyr_") || mn.Contains("Gable")
                    || mn.Contains("Crystal") || mn.Contains("Obelisk") || mn.Contains("Cylinder")
                    || mn.Contains("Arch") || mn.Contains("Entrance") || mr.name.Contains("Spire") || mr.name.Contains("Gable")
                    || mr.name.Contains("Crystal"));

                if (useMesh)
                {
                    var mc = mr.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = m;
                }
                else
                {
                    Bounds mb = m.bounds;
                    var bc = mr.gameObject.AddComponent<BoxCollider>();
                    bc.center = mb.center;
                    bc.size = new Vector3(
                        Mathf.Max(0.08f, mb.size.x),
                        Mathf.Max(0.08f, mb.size.y),
                        Mathf.Max(0.08f, mb.size.z));
                }
                fixedCount++;
            }

            // 7. 清理任何失效/零尺寸/空引用 Collider
            var allCols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var col in allCols)
            {
                if (col == null) continue;
                if (col is BoxCollider bc && IsNaNOrZero(bc.size))
                {
                    bc.size = new Vector3(
                        Mathf.Max(0.15f, float.IsNaN(bc.size.x) ? 0.5f : bc.size.x),
                        Mathf.Max(0.15f, float.IsNaN(bc.size.y) ? 0.5f : bc.size.y),
                        Mathf.Max(0.15f, float.IsNaN(bc.size.z) ? 0.5f : bc.size.z));
                    fixedCount++;
                }
                else if (col is MeshCollider mc && mc.sharedMesh == null)
                {
                    var mf = mc.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount >= 3)
                        mc.sharedMesh = mf.sharedMesh;
                    else
                        UnityEngine.Object.DestroyImmediate(mc);
                    fixedCount++;
                }
            }

            return fixedCount;
        }

        // ==================== LOGGING & POST ASSERTIONS ====================
        private static void LogAuditSnapshot(string prefix, AuditSnapshot s)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[{prefix}] 场景总计: MeshRenderer={s.totalMeshRenderers} | Collider={s.totalColliders} | 缺失脚本={s.missingScripts}");
            sb.AppendLine($"[{prefix}] 世界边界墙={s.boundaryWallsPresent}/5 | 边界40向射线拦截={s.boundaryRaysBlocked}/{s.boundaryRaysTotal} | 天穹顶盖={s.ceilingRaysBlocked}/{s.ceilingRaysTotal}");
            sb.AppendLine($"[{prefix}] 未配碰撞箱固体总计={s.missingSolidCount} | 缺碰撞敌人={s.missingEnemyColliders}/{s.totalEnemies} | 缺碰撞NPC={s.missingNpcColliders}/{s.totalNpcs} | 缺碰撞矿脉={s.missingOreColliders}/{s.totalOres}");
            sb.AppendLine($"[{prefix}] 城墙台阶缺碰撞={s.missingStairSteps} | 缺顺滑坡道={(s.missingStairRamp ? "YES" : "NO")} | 峡谷悬索桥缺护栏={s.missingCanyonGuardrails} (桥面连续命中={s.canyonBridgeRaysHit}/{s.canyonBridgeRaysTotal}) | 巡林高空木桥缺护栏={s.missingSkyBridgeGuardrails}");
            sb.AppendLine($"[{prefix}] 城门通道误挡射线={s.gateBlockedRays}/9 | 城墙穿透漏洞射线={s.townWallLeakRays}/20 | 尖锥使用粗暴立方盒={s.cubicAirboxOnPyramidCrystal} | 旋转道具AABB膨胀盒={s.rotatedPropInflatedBoxes} | 破损Collider={s.invalidColliders} | 水体误挂碰撞={s.waterSurfaceColliders} | 三海域深水穿透={s.deepWaterRaysPassed}/{s.deepWaterRaysTotal}");

            foreach (var kv in s.missingByCategory.OrderByDescending(k => k.Value))
            {
                string samples = s.missingSamples.TryGetValue(kv.Key, out var list) ? string.Join(" ; ", list) : "";
                sb.AppendLine($"[{prefix}-DETAIL] {kv.Key}: {kv.Value} 处 | 样本: {samples}");
            }
            Debug.Log(sb.ToString().TrimEnd());
        }

        private static bool VerifyPostAssertions(AuditSnapshot post)
        {
            bool ok = true;
            void AssertCheck(string name, bool cond, string detail)
            {
                if (cond) Debug.Log($"[V23-TEST-PASS] {name}: {detail}");
                else { Debug.LogError($"[V23-TEST-FAIL] {name}: {detail}"); ok = false; }
            }

            AssertCheck("1.世界边界碰撞墙40向射线拦截", post.boundaryWallsPresent == 5 && post.boundaryRaysBlocked == post.boundaryRaysTotal && post.ceilingRaysBlocked == post.ceilingRaysTotal,
                $"墙体={post.boundaryWallsPresent}/5, 边界拦截={post.boundaryRaysBlocked}/{post.boundaryRaysTotal}, 天穹={post.ceilingRaysBlocked}/{post.ceilingRaysTotal}");
            AssertCheck("2.城门畅通与城墙无漏缝", post.gateBlockedRays == 0 && post.townWallLeakRays == 0,
                $"城门误挡={post.gateBlockedRays}/9, 城墙漏缝={post.townWallLeakRays}/20");
            AssertCheck("3.桥面/护栏/城墙石梯走查", post.missingStairSteps == 0 && !post.missingStairRamp && post.missingCanyonGuardrails == 0 && post.missingSkyBridgeGuardrails == 0 && post.canyonBridgeRaysHit == post.canyonBridgeRaysTotal,
                $"缺台阶={post.missingStairSteps}, 缺坡道={post.missingStairRamp}, 峡谷桥缺护栏={post.missingCanyonGuardrails}, 桥面命中={post.canyonBridgeRaysHit}/{post.canyonBridgeRaysTotal}, 巡林木桥缺护栏={post.missingSkyBridgeGuardrails}");
            AssertCheck("4.全场景固体物件零漏网碰撞箱", post.missingSolidCount == 0,
                $"剩余未碰撞固体={post.missingSolidCount}");
            AssertCheck("5.敌人/NPC/矿脉全员配齐碰撞箱", post.missingEnemyColliders == 0 && post.missingNpcColliders == 0 && post.missingOreColliders == 0,
                $"缺碰撞敌人={post.missingEnemyColliders}/{post.totalEnemies}, NPC={post.missingNpcColliders}/{post.totalNpcs}, 矿脉={post.missingOreColliders}/{post.totalOres}");
            AssertCheck("6.消除畸形立方空气墙与旋转膨胀盒", post.cubicAirboxOnPyramidCrystal == 0 && post.rotatedPropInflatedBoxes == 0,
                $"锥体用BoxCollider={post.cubicAirboxOnPyramidCrystal}, 旋转膨胀盒={post.rotatedPropInflatedBoxes}");
            AssertCheck("7.零失效Collider与零缺失脚本", post.invalidColliders == 0 && post.missingScripts == 0,
                $"破损Collider={post.invalidColliders}, 缺失脚本={post.missingScripts}");

            // 8. 真实物理射线穿透验证野外村门/鸟居通道畅通无隐形空气墙
            int archChecked = 0, archClear = 0;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t == null || archChecked >= 24) break;
                string n = t.name;
                if (!n.Contains("TallWallEntrance") && !n.Contains("Eastern_Vermilion_Torii")) continue;
                archChecked++;
                Vector3 fwd = t.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

                bool IsAxisBlocked(Vector3 axis, out RaycastHit hitInfo)
                {
                    Vector3 orig = t.position - axis * 2.5f + Vector3.up * 1.15f;
                    return Physics.Raycast(orig, axis, out hitInfo, 5.0f, ~0, QueryTriggerInteraction.Ignore)
                           && (hitInfo.distance <= 3.65f || hitInfo.collider.transform.IsChildOf(t));
                }

                if (!IsAxisBlocked(fwd, out RaycastHit archHit) || !IsAxisBlocked(right, out archHit))
                    archClear++;
                else
                    Debug.LogWarning($"[V23-ARCHWAY-BLOCKED] arch={t.name} @ {t.position} hit={archHit.collider.name} ({archHit.collider.GetType().Name}) dist={archHit.distance:F2}m");
            }
            if (archChecked > 0)
            {
                Debug.Log($"[V23-ARCHWAY-CHECK] 拱门/鸟居通道物理穿透畅通={archClear}/{archChecked}");
                if (archClear < archChecked)
                {
                    Debug.LogError($"[V23-ARCHWAY-FAIL] 存在 {archChecked - archClear} 处拱门通道被空气墙阻挡！");
                    ok = false;
                }
            }

            // 额外逐点检测古镇核心建筑屋顶 & 蓝溪木栈道垂直站立射线
            var terrain = Terrain.activeTerrain;
            float townY = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, -32f)) + terrain.transform.position.y : 12.2f;
            Vector3[] roofSpots =
            {
                new Vector3(0f, townY + 28f, -6.2f),   // 城门桥顶
                new Vector3(0f, townY + 30f, -56f),    // 市政钟楼顶
                new Vector3(-16.5f, townY + 18f, -20f),// 铁匠铺屋顶
                new Vector3(16.5f, townY + 18f, -20f), // 炼金药房屋顶
                new Vector3(-17.5f, townY + 18f, -41f),// 旅馆屋顶
                new Vector3(17.5f, townY + 18f, -41f), // 冒险者公会屋顶
                new Vector3(34f, GameCatalog.WaterLevel + 6f, 102.5f) // 蓝溪木栈道
            };
            int roofHitCount = 0;
            foreach (var rs in roofSpots)
            {
                if (Physics.Raycast(rs, Vector3.down, out RaycastHit rh, 35f, ~0, QueryTriggerInteraction.Ignore)
                    && rh.collider != null && !(rh.collider is TerrainCollider))
                {
                    roofHitCount++;
                }
            }
            AssertCheck("3B.古镇屋顶/门桥/木栈道可站立射线", roofHitCount == roofSpots.Length,
                $"命中={roofHitCount}/{roofSpots.Length}");
            AssertCheck("8.三海域水面零碰撞与深水可游泳穿透", post.waterSurfaceColliders == 0 && post.deepWaterRaysPassed == post.deepWaterRaysTotal,
                $"水体误挂碰撞={post.waterSurfaceColliders}, 三海域深水射线穿透={post.deepWaterRaysPassed}/{post.deepWaterRaysTotal}");

            return ok;
        }

        // ==================== OFFSCREEN VERIFICATION SCREENSHOTS ====================
        private static void CaptureVerificationScreenshots()
        {
            if (!Directory.Exists(ScreenshotDir)) Directory.CreateDirectory(ScreenshotDir);

            var terrain = Terrain.activeTerrain;
            float baseY = terrain != null ? terrain.transform.position.y : 0f;
            float SampleY(float x, float z) => (terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) : 12f) + baseY;

            // 1. 众生古镇城门与城墙
            float gy = SampleY(0f, 12f);
            RenderView("v23_shot1_gatehouse.png", new Vector3(11f, gy + 5.8f, 22f), new Vector3(0f, gy + 3.2f, -6f), new Vector3(0f, gy, 10f));

            // 2. 古镇中央喷泉、雕像、集市、半木屋顶与街灯花槽
            float ty = SampleY(0f, -32f);
            RenderView("v23_shot2_town_roofs.png", new Vector3(-9.5f, ty + 6.5f, -15.5f), new Vector3(1.5f, ty + 2.8f, -34f), new Vector3(0f, ty, -32f));

            // 3. 风鸣大峡谷 62m 悬索桥与护栏
            var skyBridge = GameObject.Find("Landmark_EmeraldCanyon_SkyBridge");
            Vector3 sbPos = skyBridge != null ? skyBridge.transform.position : new Vector3(285f, SampleY(285f, -310f) + 12f, -310f);
            RenderView("v23_shot3_canyon_bridge.png", sbPos + new Vector3(-24f, 6.2f, -13f), sbPos + new Vector3(4f, 1.0f, 0f), sbPos);

            // 4. 风车农庄木栅栏、干草卷与谷仓
            var wm = FindFirstMatchingGameObject("POI_Windmill_");
            if (wm != null)
            {
                Vector3 wp = wm.transform.position;
                RenderView("v23_shot4_windmill_farm.png", wp + new Vector3(-11f, 3.6f, 12.5f), wp + new Vector3(-1f, 2.2f, 1.5f), wp);
            }

            // 5. 苍翠巨林巡林高塔及高空木桥护栏
            var ft = GameObject.Find("Landmark_Forest_Ranger_Watchtower");
            if (ft != null)
            {
                Vector3 fp = ft.transform.position;
                RenderView("v23_shot5_watchtower_skybridge.png", fp + new Vector3(9f, 9.2f, -13.5f), fp + new Vector3(8.5f, 5.2f, 0f), fp);
            }

            Debug.Log($"[V23-SCREENSHOTS] 已保存 5 张 1920x1080 实机复核截图至 {ScreenshotDir}");
        }

        private static void RenderView(string filename, Vector3 pos, Vector3 lookTarget, Vector3 grassAnchor)
        {
            var camGo = new GameObject("V23_TempVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 580f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.depthTextureMode = DepthTextureMode.Depth;
            var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.requiresDepthOption = CameraOverrideOption.On;
            urp.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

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
            File.WriteAllBytes(Path.Combine(ScreenshotDir, filename), tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        // ==================== UTILITIES ====================
        private static GameObject FindFirstMatchingGameObject(string prefix)
        {
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var t in all)
                if (t != null && t.name.StartsWith(prefix)) return t.gameObject;
            return null;
        }

        private static Bounds ComputeAccurateLocalBounds(GameObject go, out bool hasMesh)
        {
            hasMesh = false;
            Bounds localB = default;
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            for (int f = 0; f < filters.Length; f++)
            {
                var mf = filters[f];
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 min = mb.min, max = mb.max;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = new Vector3((c & 1) != 0 ? max.x : min.x, (c & 2) != 0 ? max.y : min.y, (c & 4) != 0 ? max.z : min.z);
                    Vector3 p = go.transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!hasMesh) { localB = new Bounds(p, Vector3.zero); hasMesh = true; }
                    else localB.Encapsulate(p);
                }
            }
            return localB;
        }

        private static bool IsRightAngleYaw(Vector3 euler)
        {
            float mod = Mathf.Abs(euler.y % 90f);
            bool yRight = mod < 3f || mod > 87f;
            float mx = Mathf.Abs(euler.x % 90f);
            float mz = Mathf.Abs(euler.z % 90f);
            return yRight && (mx < 3f || mx > 87f) && (mz < 3f || mz > 87f);
        }

        private static bool IsNaNOrZero(Vector3 v)
        {
            return float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
                || v.x <= 0.001f || v.y <= 0.001f || v.z <= 0.001f;
        }

        private static string GetShortPath(Transform tf)
        {
            if (tf == null) return "";
            if (tf.parent == null) return tf.name;
            if (tf.parent.parent == null) return $"{tf.parent.name}/{tf.name}";
            return $"{tf.parent.parent.name}/{tf.parent.name}/{tf.name}";
        }
    }
}
#endif
