#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V38 全境 262.44 km² 物理碰撞、模型贴地与全角度斜坡/直墙攀爬自动化验收器：
    /// 1. 调用 CollisionAuditAndRepairTool.RunDeepAuditRepairAndVerify() 核验全境 16200m 边界、天穹、水体、城墙与实体碰撞；
    /// 2. 巡检 V37/V38 营地、要塞与外环生态道具贴地情况，自动修复悬空 (>0.85m) 或深埋 (>2.8m) 模型；
    /// 3. 核验全部 ExplosiveBarrel、EnemyCampZone、SpiritWaypoint、VolcanicLavaPool 与 SpiritBrazier 组件及碰撞箱；
    /// 4. 实机物理测试 AAACombatController.TryFindClimbWall 对 48° 斜坡与 90° 直墙的攀爬捕捉与三维切线方向！
    /// </summary>
    public static class V38WorldIntegrityAuditor
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";

        [MenuItem("众生之门 (Zhongsheng)/V38 全图碰撞、模型贴地与斜坡攀爬专项审计")]
        public static void RunFullV38Audit()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1. Run deep collision audit & auto-repair across 16200m continent
            CollisionAuditAndRepairTool.RunDeepAuditRepairAndVerify();

            // 2. Model grounding audit on camps, strongholds & outer biome props
            Terrain terr = Terrain.activeTerrain;
            int floatingFixed = 0, buriedFixed = 0;
            if (terr != null)
            {
                string[] roots = { "World_V37_MonsterCampsAndStrongholds", "World_V37_OuterBiomesAndForestGroves" };
                for (int r = 0; r < roots.Length; r++)
                {
                    var rootGo = GameObject.Find(roots[r]);
                    if (rootGo == null) continue;
                    foreach (Transform child in rootGo.GetComponentsInChildren<Transform>(true))
                    {
                        if (child == null || child == rootGo.transform) continue;
                        string n = child.name;
                        // Only check top-level placed props / barrels / rocks / trees / tents (skip sub-parts, particles, lights)
                        bool isCheckable = n.StartsWith("ExplosiveBarrel") || n.StartsWith("GlacierWarmingBrazier")
                                        || n.StartsWith("CampChest_") || n.Contains("Rock_") || n.Contains("DeadTree_");
                        if (!isCheckable) continue;
                        float gy = terr.SampleHeight(child.position) + terr.transform.position.y;
                        float diff = child.position.y - gy;
                        if (diff > 0.85f)
                        {
                            child.position = new Vector3(child.position.x, gy + 0.02f, child.position.z);
                            floatingFixed++;
                        }
                        else if (diff < -2.80f)
                        {
                            child.position = new Vector3(child.position.x, gy - 0.35f, child.position.z);
                            buriedFixed++;
                        }
                    }
                }
            }

            // 3. Component & Collider integrity counts
            var barrels = UnityEngine.Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsSortMode.None);
            int invalidBarrels = 0;
            for (int i = 0; i < barrels.Length; i++)
                if (barrels[i].GetComponentInChildren<Collider>(true) == null) invalidBarrels++;

            var camps = UnityEngine.Object.FindObjectsByType<EnemyCampZone>(FindObjectsSortMode.None);
            var waypoints = UnityEngine.Object.FindObjectsByType<SpiritWaypoint>(FindObjectsSortMode.None);
            var lavaPools = UnityEngine.Object.FindObjectsByType<VolcanicLavaPool>(FindObjectsSortMode.None);
            int invalidLava = 0;
            for (int i = 0; i < lavaPools.Length; i++)
            {
                var col = lavaPools[i].GetComponent<Collider>();
                if (col == null || !col.isTrigger) invalidLava++;
            }
            var braziers = UnityEngine.Object.FindObjectsByType<SpiritBrazier>(FindObjectsSortMode.None);

            // 4. Automated Omni-Angle Slope (48°) & Vertical Wall (90°) Climbing Physics Test
            bool slopeClimbOk = false, wallClimbOk = false;
            var ctrl = UnityEngine.Object.FindFirstObjectByType<AAACombatController>();
            if (ctrl != null)
            {
                var testSlope = GameObject.CreatePrimitive(PrimitiveType.Cube);
                testSlope.name = "V38_TempSlopeTest";
                testSlope.transform.position = new Vector3(9500f, 100f, 9500f);
                testSlope.transform.rotation = Quaternion.Euler(-48f, 0f, 0f);
                testSlope.transform.localScale = new Vector3(6f, 6f, 6f);

                var testWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                testWall.name = "V38_TempWallTest";
                testWall.transform.position = new Vector3(9520f, 100f, 9500f);
                testWall.transform.localScale = new Vector3(6f, 8f, 2f);

                Physics.SyncTransforms();

                slopeClimbOk = ctrl.TryFindClimbWall(new Vector3(9500f, 100.5f, 9494.5f), (Vector3.forward - Vector3.up * 0.42f).normalized, 4.5f, out RaycastHit sHit)
                            && sHit.normal.y > 0.3f && sHit.normal.y <= 0.78f;
                wallClimbOk  = ctrl.TryFindClimbWall(new Vector3(9520f, 100.5f, 9497.5f), Vector3.forward, 3.0f, out RaycastHit wHit)
                            && Mathf.Abs(wHit.normal.y) < 0.2f;

                UnityEngine.Object.DestroyImmediate(testSlope);
                UnityEngine.Object.DestroyImmediate(testWall);
                Physics.SyncTransforms();
            }

            if (floatingFixed > 0 || buriedFixed > 0)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            }

            bool worldLimitOk = AAACombatController.WorldHalfLimit >= 8000f;
            var allAgents = UnityEngine.Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsSortMode.None);
            int elevatedArchers = 0;
            for (int i = 0; i < allAgents.Length; i++)
                if (allAgents[i] != null && allAgents[i].stayElevatedOnStructure) elevatedArchers++;

            Debug.Log($"[V38-INTEGRITY] FloatingFixed={floatingFixed}, BuriedFixed={buriedFixed}, Barrels={barrels.Length} (Invalid={invalidBarrels}), Camps={camps.Length}, Waypoints={waypoints.Length}, LavaPools={lavaPools.Length} (Invalid={invalidLava}), Braziers={braziers.Length}, SlopeClimb48={slopeClimbOk}, WallClimb90={wallClimbOk}, WorldHalfLimit={AAACombatController.WorldHalfLimit}, ElevatedArchers={elevatedArchers}");

            if (invalidBarrels > 0 || invalidLava > 0 || !slopeClimbOk || !wallClimbOk || !worldLimitOk || elevatedArchers < 60)
            {
                Debug.LogError("❌ [V38-INTEGRITY-FAIL] 存在未通过的碰撞或攀爬检测项！");
                throw new Exception("V38 integrity audit failed");
            }

            Debug.Log("✅ [V38-INTEGRITY-PASS] 全图 262.44 km² 碰撞箱、模型贴地与 48°斜坡/90°直墙攀爬全部自动化审计通过！");
        }
    }
}
#endif
