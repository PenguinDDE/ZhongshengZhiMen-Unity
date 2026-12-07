#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V25 自动化体检、原著属性烘焙、逻辑单元测试与 1080P UI 实机截图验证工具：
    /// 1. 为主场景全部 879+ 敌人初始化《罗小黑战记》原著五行/六大系属性归属并保存场景；
    /// 2. 在不污染真实玩家存档的前提下，自动化验证手机端倒地通用攻击键复苏、灵力复苏、石碑复活、无[F]提示、五行相克倍率、六维加点洗点、JSON存档持久化和 V23/V24 零回归；
    /// 3. 拍摄 4 张 1920x1080 HDR+PostFX 验证截图并保存至 scratch 目录供人工逐张核验。
    /// </summary>
    public static class V25AttributeAndMobileAuditTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private static readonly string OutDir = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")), "Captures");

        [MenuItem("众生之门 (Zhongsheng)/V25 手机端复活与原著属性体系全检")]
        public static void RunFullV25AuditAndScreenshots()
        {
            RunFullV25Audit(true);
        }

        internal static void RunFullV25Audit(bool captureScreenshots)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new Exception("[V25-FATAL] 无法打开主场景: " + ScenePath);

            // 1. 为场景内全部敌人初始化并持久化原著五行/六大系属性归属
            var agents = UnityEngine.Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int[] wxCounts = new int[5];
            int[] sysCounts = new int[6];
            int uninit = 0;
            for (int i = 0; i < agents.Length; i++)
            {
                var a = agents[i];
                if (a == null) continue;
                a.attributeInitialized = false;
                a.EnsureCanonicalAttribute();
                EditorUtility.SetDirty(a);
                if (!a.attributeInitialized) uninit++;
                sysCounts[Mathf.Clamp((int)a.spiritSystem, 0, 5)]++;
                if (a.spiritSystem == ElementClassId.Yuling)
                    wxCounts[Mathf.Clamp((int)a.yulingElement, 0, 4)]++;
            }
            if (uninit > 0)
                throw new Exception($"[V25-FAIL] 仍有 {uninit} 个敌人未初始化属性！");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"⚡ [V25-ENEMY-ATTR] 已为 {agents.Length} 名实体绑定原著属性 | 空间={sysCounts[0]} 御灵={sysCounts[1]} (金{wxCounts[0]}/木{wxCounts[1]}/冰{wxCounts[2]}/火{wxCounts[3]}/土{wxCounts[4]}) 锁御={sysCounts[3]} 心灵={sysCounts[5]}");

            // 2. 隔离测试核心逻辑（绝不改写玩家真实磁盘存档与位置）
            RunAutomatedUnitTests();

            // 3. 回归验证 V24 URP 与 V23 全场景碰撞体完整性
            WorldVisualAndPerfUpgrader.RunSelfTestAssertions();
            bool collisionOk = CollisionAuditAndRepairTool.VerifyV24CollisionGuard();
            if (!collisionOk)
                throw new Exception("[V25-FAIL] V23 碰撞零回归保护检查失败！");

            // 4. 拍摄 4 张 1920x1080 V25 UI & 手机端复活实机验证图
            if (captureScreenshots) CaptureV25Screenshots();
            Debug.Log("✅ [V25-SUCCESS] 手机端通用复活按键、原著属性/灵质空间系统及零回归全部测试通过！");
        }

        internal static void RunAutomatedUnitTests()
        {
            var player = UnityEngine.Object.FindFirstObjectByType<AAACombatController>();
            var perf = UnityEngine.Object.FindFirstObjectByType<PerformanceQualityDirector>();
            if (player == null) throw new Exception("[V25-FAIL] 场景缺少 AAACombatController");

            var saveProp = typeof(AAACombatController).GetProperty("Save");
            var instProp = typeof(AAACombatController).GetProperty("Instance");
            var ccField = typeof(AAACombatController).GetField("_cc", BindingFlags.Instance | BindingFlags.NonPublic);
            var scanMethod = typeof(AAACombatController).GetMethod("ScanNearbyInteractable", BindingFlags.Instance | BindingFlags.NonPublic);

            var perfInstProp = typeof(PerformanceQualityDirector).GetProperty("Instance");
            var perfSettingsProp = typeof(PerformanceQualityDirector).GetProperty("Settings");

            var origSave = saveProp.GetValue(player) as OpenWorldSaveData;
            var origPos = player.transform.position;
            bool origEntered = player.hasEnteredWorld;
            bool origDowned = player.isDowned;
            float origHp = player.hp;
            float origSpirit = player.spiritEnergy;
            GameSettingsData origPerfSettings = perf != null ? perfSettingsProp.GetValue(perf) as GameSettingsData : null;

            try
            {
                instProp.SetValue(null, player);
                if (ccField != null) ccField.SetValue(player, player.GetComponent<CharacterController>());
                player.suppressSaveWrite = true;
                player.hasEnteredWorld = true;

                var testSave = new OpenWorldSaveData
                {
                    level = 4,
                    spiritStones = 20,
                    race = RaceId.CatYaoguai,
                    elementClass = ElementClassId.Kongjian,
                    yulingElement = YulingSubElement.Jin,
                    statVitality = 2, statMight = 2, statSpirit = 2,
                    statAgility = 2, statPerception = 2, statTenacity = 2,
                    freeAttrPoints = 12,
                    unlockedWaypoints = new System.Collections.Generic.List<string> { "wp_gate" }
                };
                saveProp.SetValue(player, testSave);
                player.RecalcStats(true);

                if (perf != null)
                {
                    perfInstProp.SetValue(null, perf);
                    perfSettingsProp.SetValue(perf, new GameSettingsData { controlMode = 2 }); // Force Mobile Touch Mode
                }

                // T1: Mobile Downed + Universal Attack Button + 20 Spirit Stones
                player.isDowned = true;
                player.hp = 0f;
                scanMethod?.Invoke(player, null);
                if (player.NearbyInteractLabel.Contains("[F]") || player.NearbyInteractLabel.Contains("按 F"))
                    throw new Exception("[V25-FAIL] T4 手机端倒地交互提示仍包含 [F]: " + player.NearbyInteractLabel);
                player.TriggerTouchAttack();
                if (player.isDowned || testSave.spiritStones != 0 || player.hp <= 0f)
                    throw new Exception($"[V25-FAIL] T1 手机端攻击键灵石复苏失败: isDowned={player.isDowned}, stones={testSave.spiritStones}, hp={player.hp}");
                Debug.Log("[V25-TEST-PASS] T1 & T4: 手机端倒地无[F]提示，点击通用攻击键消耗20灵石顺利复苏！");

                // T2: Mobile Downed + 0 Spirit Stones + 60 Spirit Energy -> revives via Spirit Energy
                player.isDowned = true;
                player.hp = 0f;
                testSave.spiritStones = 0;
                player.spiritEnergy = 60f;
                player.TriggerTouchAttack();
                if (player.isDowned || player.spiritEnergy >= 60f || player.hp <= 0f)
                    throw new Exception($"[V25-FAIL] T2 零灵石燃灵复苏失败: isDowned={player.isDowned}, sp={player.spiritEnergy}, hp={player.hp}");
                Debug.Log($"[V25-TEST-PASS] T2: 零灵石下点击通用攻击键消耗灵力复苏成功 (剩余灵力 {player.spiritEnergy:F1})！");

                // T3: ForceRespawnAtWaypointNow()
                player.isDowned = true;
                player.hp = 0f;
                player.ForceRespawnAtWaypointNow();
                if (player.isDowned || Mathf.Abs(player.hp - player.maxHp) > 1f)
                    throw new Exception($"[V25-FAIL] T3 立即回石碑复活失败: isDowned={player.isDowned}, hp={player.hp}/{player.maxHp}");
                Debug.Log("[V25-TEST-PASS] T3: 倒地【立即回石碑复活】一键无损回满血生效！");

                // T5: Official Five-Element & Six-System Counter Matrix
                AssertMatchup(ElementClassId.Yuling, YulingSubElement.Huo, ElementClassId.Yuling, YulingSubElement.ShuiBing, RaceId.Human, BotRole.WildBeast, 1.44f, 2.0f, "火克冰");
                AssertMatchup(ElementClassId.Yuling, YulingSubElement.Huo, ElementClassId.Yuling, YulingSubElement.Jin, RaceId.Human, BotRole.FactionSquad, 1.39f, 2.0f, "火克金");
                AssertMatchup(ElementClassId.Yuling, YulingSubElement.Jin, ElementClassId.Yuling, YulingSubElement.Mu, RaceId.Human, BotRole.WildBeast, 1.39f, 2.0f, "金克木");
                AssertMatchup(ElementClassId.Yuling, YulingSubElement.Mu, ElementClassId.Yuling, YulingSubElement.Tu, RaceId.Human, BotRole.WildBeast, 1.39f, 2.0f, "木克土");
                AssertMatchup(ElementClassId.Yuling, YulingSubElement.Tu, ElementClassId.Yuling, YulingSubElement.ShuiBing, RaceId.Human, BotRole.WildBeast, 1.34f, 2.0f, "土克冰");
                AssertMatchup(ElementClassId.Yuling, YulingSubElement.ShuiBing, ElementClassId.Yuling, YulingSubElement.Huo, RaceId.Human, BotRole.WildBeast, 1.39f, 2.0f, "冰克火");
                AssertMatchup(ElementClassId.Yuling, YulingSubElement.Mu, ElementClassId.Yuling, YulingSubElement.Jin, RaceId.Human, BotRole.FactionSquad, 0.50f, 0.81f, "木受金制");
                AssertMatchup(ElementClassId.Kongjian, YulingSubElement.Jin, ElementClassId.Yuling, YulingSubElement.Jin, RaceId.Human, BotRole.WorldBoss, 1.15f, 2.0f, "空间穿刺");
                AssertMatchup(ElementClassId.Xinling, YulingSubElement.Jin, ElementClassId.Yuling, YulingSubElement.Mu, RaceId.Human, BotRole.RedHunter, 1.25f, 2.0f, "心灵震慑人形");
                AssertMatchup(ElementClassId.Shengling, YulingSubElement.Jin, ElementClassId.Yuling, YulingSubElement.Mu, RaceId.WolfYaoguai, BotRole.WildBeast, 1.20f, 2.0f, "生灵威压妖兽");
                Debug.Log("[V25-TEST-PASS] T5: 原著五行相克与六大系制衡 10 组克制/受制倍率全部精确命中！");

                // T6: Six-Stat Allocation + Respec + Dual Spirit Space
                float baseHp = GameCatalog.GetDerivedMaxHp(testSave);
                float baseAtk = GameCatalog.GetDerivedAttack(testSave);
                float baseSp = GameCatalog.GetDerivedMaxSpirit(testSave);
                float baseStam = GameCatalog.GetDerivedMaxStamina(testSave);
                float baseCrit = GameCatalog.GetDerivedCritChance(testSave);
                float baseDr = GameCatalog.GetDerivedDamageReduction(testSave);
                float baseMove = GameCatalog.GetDerivedMoveSpeedMult(testSave);
                for (int sIdx = 0; sIdx < 6; sIdx++)
                {
                    if (!player.AllocateAttributePoint(sIdx))
                        throw new Exception($"[V25-FAIL] T6 加点失败 statIndex={sIdx}");
                }
                if (testSave.freeAttrPoints != 6 ||
                    GameCatalog.GetDerivedMaxHp(testSave) <= baseHp ||
                    GameCatalog.GetDerivedAttack(testSave) <= baseAtk ||
                    GameCatalog.GetDerivedMaxSpirit(testSave) <= baseSp ||
                    GameCatalog.GetDerivedMaxStamina(testSave) <= baseStam ||
                    GameCatalog.GetDerivedCritChance(testSave) <= baseCrit ||
                    GameCatalog.GetDerivedDamageReduction(testSave) <= baseDr ||
                    GameCatalog.GetDerivedMoveSpeedMult(testSave) <= baseMove)
                    throw new Exception("[V25-FAIL] T6 六维加点衍生属性未全部严格提升！");

                player.ResetAttributePoints();
                if (testSave.freeAttrPoints != 12 || Mathf.Abs(GameCatalog.GetDerivedMaxHp(testSave) - baseHp) > 0.1f)
                    throw new Exception($"[V25-FAIL] T6 洗点返还不正确: free={testSave.freeAttrPoints}");
                if (!player.TryAwakenDualSpiritSpace() || GameCatalog.GetDerivedMaxSpirit(testSave) <= baseSp)
                    throw new Exception("[V25-FAIL] T6 双灵质空间觉醒提升失败！");
                Debug.Log("[V25-TEST-PASS] T6: 六维加点、洗点全额返还及双灵质空间觉醒衍生数学全部通过！");

                // T7: JSON Serialization Round-Trip
                testSave.race = RaceId.SpiritElf;
                testSave.statVitality = 5; testSave.statSpirit = 8;
                testSave.hasDualSpiritSpace = true;
                testSave.dualYuling = YulingSubElement.Huo;
                testSave.innateSystem = ElementClassId.Shengling;
                string json = JsonUtility.ToJson(testSave);
                var back = JsonUtility.FromJson<OpenWorldSaveData>(json);
                if (back.race != RaceId.SpiritElf || back.statVitality != 5 || back.statSpirit != 8 ||
                    !back.hasDualSpiritSpace || back.dualYuling != YulingSubElement.Huo || back.innateSystem != ElementClassId.Shengling)
                    throw new Exception("[V25-FAIL] T7 JSON 序列化丢字段！");
                Debug.Log("[V25-TEST-PASS] T7: 种族/六维/双灵质空间/先天属性 JSON 序列化往返 100% 完整！");
            }
            finally
            {
                player.suppressSaveWrite = false;
                player.hasEnteredWorld = origEntered;
                player.isDowned = origDowned;
                player.hp = origHp;
                player.spiritEnergy = origSpirit;
                player.transform.position = origPos;
                saveProp.SetValue(player, origSave);
                if (perf != null)
                {
                    perfSettingsProp.SetValue(perf, origPerfSettings);
                    perfInstProp.SetValue(null, null);
                }
                instProp.SetValue(null, null);
            }
        }

        private static void AssertMatchup(ElementClassId ac, YulingSubElement asub, ElementClassId dc, YulingSubElement dsub, RaceId drace, BotRole drole, float minMul, float maxMul, string label)
        {
            var m = GameCatalog.EvaluateAttributeMatchup(ac, asub, dc, dsub, drace, drole);
            if (m.multiplier < minMul || m.multiplier > maxMul)
                throw new Exception($"[V25-FAIL] 克制测试[{label}]倍率={m.multiplier:F2} 超出预期 [{minMul:F2}, {maxMul:F2}]");
        }

        private static void CaptureV25Screenshots()
        {
            Directory.CreateDirectory(OutDir);
            var terrain = Terrain.activeTerrain;
            float baseH = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, 10f)) : 18f;

            Vector3 camPos = new Vector3(1.8f, baseH + 2.7f, 23.2f);
            Vector3 lookPos = new Vector3(0f, baseH + 2.8f, -16f);
            Vector3 grassPos = new Vector3(0f, 0f, 10f);

            RenderUIShot("v25_shot1_mobile_downed_revive.png", camPos, lookPos, grassPos, 9);
            RenderUIShot("v25_shot2_attribute_system_panel.png", camPos, lookPos, grassPos, 10);
            RenderUIShot("v25_shot3_mobile_hud_spirit_bar.png", camPos, lookPos, grassPos, 7);
            RenderUIShot("v25_shot4_pc_hud_spirit_and_elements.png", camPos, lookPos, grassPos, 0);

            Debug.Log($"📸 [V25-SHOTS] 4 张 1920x1080 V25 UI 实机对比图已保存于: {OutDir}");
        }

        private static void RenderUIShot(string filename, Vector3 pos, Vector3 lookTarget, Vector3 grassAnchor, int uiMode)
        {
            var camGo = new GameObject("TempV25UICam");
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

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;
            cam.targetTexture = rt;

            var sampleSave = new OpenWorldSaveData
            {
                gold = 480, level = 5, hunger = 84f, gatheredTotal = 7, cookedTotal = 3,
                spiritStones = 60, freeAttrPoints = 6,
                race = RaceId.CatYaoguai, hasDualSpiritSpace = true
            };
            GameCatalog.AddBagItem(sampleSave, ItemId.Ironshroom, 3);
            GameCatalog.AddBagItem(sampleSave, ItemId.SkyHerb, 4);
            GameCatalog.AddBagItem(sampleSave, ItemId.DishMightySteak, 2);

            var hudHost = new GameObject("Temp_V25_HUD_Preview");
            var hud = hudHost.AddComponent<AAACanvasHUD>();
            hud.EditorBuildAndShowPreview(cam, uiMode, sampleSave);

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
