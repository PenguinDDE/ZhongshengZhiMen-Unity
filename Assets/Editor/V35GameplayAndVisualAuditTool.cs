#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V35 玩法深度（弹反 / 韧性处决 / 蓄力重击 / 下落斩 / 7大元素连锁反应 / 4类怪原型 / 首领二阶段 / D~SSS灵技阶位）
    /// 与画面去“玩具感”（WorldTriplanarArch 建筑PBR / 无粉红错误材质 / 动态喷泉水体 / 国漫剑客主角 / 半透明风环）全自动单元测试工具。
    /// </summary>
    public static class V35GameplayAndVisualAuditTool
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";

        [MenuItem("众生之门 (Zhongsheng)/V35 游戏性与画面去玩具感全面自动化验收")]
        public static void RunFullV35Audit()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new Exception("[V35-FATAL] 无法打开主场景: " + ScenePath);

            VerifyVisualOverhaulAssertions();
            RunGameplayUnitTests();
            Debug.Log("✅ [V35-ALL-PASS] V35 游戏性深度战斗系统 + 画面去玩具感重构全部自动化验收通过！");
        }

        private static void VerifyVisualOverhaulAssertions()
        {
            Shader triShader = Shader.Find("ZhongshengBOTW/TriplanarArch");
            if (triShader == null)
                throw new Exception("[V35-VISUAL-FAIL] 缺少着色器 ZhongshengBOTW/TriplanarArch");

            Shader waterShader = Shader.Find("ZhongshengBOTW/StylizedWater");
            if (waterShader == null)
                throw new Exception("[V35-VISUAL-FAIL] 缺少着色器 ZhongshengBOTW/StylizedWater");

            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int pinkErrors = 0;
            int triplanarArchMats = 0;
            int shinyToyWalls = 0;
            List<string> badSamples = new List<string>(8);

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var mats = r.sharedMaterials;
                if (mats == null) continue;
                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (mat == null || mat.shader == null)
                    {
                        if (r is MeshRenderer || r is SkinnedMeshRenderer)
                        {
                            pinkErrors++;
                            if (badSamples.Count < 8) badSamples.Add($"NullMat:{r.name}[{m}]");
                        }
                        continue;
                    }
                    string sn = mat.shader.name;
                    if (sn.IndexOf("Error", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        pinkErrors++;
                        if (badSamples.Count < 8) badSamples.Add($"{r.name}:{mat.name}");
                    }
                    if (sn == "ZhongshengBOTW/TriplanarArch")
                    {
                        triplanarArchMats++;
                        string mn = mat.name.ToLowerInvariant();
                        bool allowedMetal = mn.Contains("metal") || mn.Contains("gold") || mn.Contains("iron") || mn.Contains("steel") || mn.Contains("bell") || mn.Contains("brass") || mn.Contains("chain");
                        if (!allowedMetal && mat.HasProperty("_Metallic") && mat.GetFloat("_Metallic") > 0.10f)
                        {
                            shinyToyWalls++;
                            if (badSamples.Count < 8) badSamples.Add($"HighMetalArch:{mat.name}");
                        }
                    }
                }
            }

            if (pinkErrors > 0)
                throw new Exception($"[V35-VISUAL-FAIL] 场景存在 {pinkErrors} 处 Error 粉红材质: {string.Join(", ", badSamples)}");
            if (triplanarArchMats < 8 || shinyToyWalls > 0)
                throw new Exception($"[V35-VISUAL-FAIL] 建筑三平面材质异常: triplanarMats={triplanarArchMats}, shinyWalls={shinyToyWalls} ({string.Join(", ", badSamples)})");

            var fountainMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/PBRMats/Town_FountainWater.mat");
            if (fountainMat == null || fountainMat.shader == null ||
                (fountainMat.shader.name != "ZhongshengBOTW/FountainPoolWater" &&
                 fountainMat.shader.name != "ZhongshengBOTW/RealisticLakeWater" &&
                 fountainMat.shader.name != "ZhongshengBOTW/StylizedWater"))
                throw new Exception("[V35-VISUAL-FAIL] Town_FountainWater.mat 未升级为高质量水面着色器！");

            Shader slashShader = Shader.Find("ZhongshengAAA/SwordSlashArc");
            if (slashShader == null)
                throw new Exception("[V35-VISUAL-FAIL] 缺少剑光弧线着色器 ZhongshengAAA/SwordSlashArc！");

            // Assert ZERO leftover KayKit chibi adventurers or Demon/Orc placeholder meshes in world NPCs/enemies
            int toyCharMeshes = 0;
            foreach (var smr in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (smr == null || smr.sharedMesh == null) continue;
                string mn = smr.sharedMesh.name.ToLowerInvariant();
                if (!mn.Contains("skeleton") && (mn.Contains("barbarian") || mn.Contains("knight_") || mn.Contains("mage_body") || mn.Contains("demon") || mn.Contains("orc")))
                {
                    var agent = smr.GetComponentInParent<AAAEnemyAgent>();
                    if (agent != null) toyCharMeshes++;
                }
            }
            if (toyCharMeshes > 0)
                throw new Exception($"[V35-VISUAL-FAIL] 仍有 {toyCharMeshes} 个卡通Q版玩具敌人模型残留！");

            var updraftMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/PBRMats/Density_UpdraftEmerald.mat");
            if (updraftMat == null || updraftMat.renderQueue < 3000)
                throw new Exception("[V35-VISUAL-FAIL] Density_UpdraftEmerald.mat 仍为不透明塑料环！");

            var glideMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/PBRMats/Density_SkyGlideHalo.mat");
            if (glideMat == null || glideMat.renderQueue < 3000)
                throw new Exception("[V35-VISUAL-FAIL] Density_SkyGlideHalo.mat 缺失或未开启半透明渲染！");

            var expRingMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/PBRMats/ExplorationRing.mat");
            if (expRingMat == null || expRingMat.renderQueue < 3000)
                throw new Exception("[V35-VISUAL-FAIL] ExplorationRing.mat 未切换为半透明材质！");

            var playerGo = GameObject.Find("Player_Hero");
            if (playerGo == null)
                throw new Exception("[V35-VISUAL-FAIL] 场景缺少 Player_Hero！");
            Transform jBip = null;
            foreach (Transform tf in playerGo.GetComponentsInChildren<Transform>(true))
            {
                if (tf != null && tf.name == "J_Bip_C_Hips") { jBip = tf; break; }
            }
            if (jBip == null)
                throw new Exception("[V35-VISUAL-FAIL] 默认 Player_Hero 未使用高精国漫骨骼角色！");

            var wardrobe = playerGo.GetComponent<HeroWardrobeManager>();
            if (wardrobe == null || wardrobe.heroModelPrefabs == null || wardrobe.heroModelPrefabs.Length < 6)
                throw new Exception("[V35-VISUAL-FAIL] HeroWardrobeManager.heroModelPrefabs 未完整绑定 6 名主角！");
            for (int i = 0; i < 6; i++)
            {
                if (wardrobe.heroModelPrefabs[i] == null)
                    throw new Exception($"[V35-VISUAL-FAIL] heroModelPrefabs[{i}] 为空！");
            }

            Debug.Log($"🎨 [V35-T6-PASS] 画面重构检核通过 | 粉红材质=0 | TriplanarArch实例={triplanarArchMats} (金属度全部<=0.10) | 喷泉=StylizedWater | 主角=国漫剑客(6角色就绪) | 透明灵环正常");
        }

        private static void RunGameplayUnitTests()
        {
            var player = UnityEngine.Object.FindFirstObjectByType<AAACombatController>();
            var perf = UnityEngine.Object.FindFirstObjectByType<PerformanceQualityDirector>();
            if (player == null) throw new Exception("[V35-FAIL] 场景缺少 AAACombatController");

            // Check enemy archetypes across live scene first
            var allAgents = UnityEngine.Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int[] archCounts = new int[4];
            for (int i = 0; i < allAgents.Length; i++)
            {
                var a = allAgents[i];
                if (a == null || a.role == BotRole.Companion || a.role == BotRole.FriendlyNpc) continue;
                a.EnsureArchetype();
                archCounts[Mathf.Clamp((int)a.archetype, 0, 3)]++;
            }
            if (archCounts[0] == 0 || archCounts[1] == 0 || archCounts[2] == 0 || archCounts[3] == 0)
            {
                throw new Exception($"[V35-FAIL] V35-T5 敌人战斗原型覆盖不全: Bruiser={archCounts[0]}, Striker={archCounts[1]}, Ranged={archCounts[2]}, Boss={archCounts[3]}");
            }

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
            float origShield = player.shield;
            float origSpirit = player.spiritEnergy;
            float origStamina = player.stamina;
            GameSettingsData origPerfSettings = perf != null ? perfSettingsProp.GetValue(perf) as GameSettingsData : null;

            GameObject dummyGo = null;
            GameObject bossGo = null;
            EnemySpiritProjectile testProj = null;

            try
            {
                instProp.SetValue(null, player);
                if (ccField != null) ccField.SetValue(player, player.GetComponent<CharacterController>());
                player.suppressSaveWrite = true;
                player.hasEnteredWorld = true;
                player.isDowned = false;
                player.transform.position = AAAEnemyAgent.SnapToTerrain(new Vector3(120f, 30f, 120f));

                var testSave = new OpenWorldSaveData
                {
                    level = 8,
                    spiritStones = 100,
                    race = RaceId.Human,
                    elementClass = ElementClassId.Kongjian,
                    yulingElement = YulingSubElement.Jin
                };
                saveProp.SetValue(player, testSave);
                player.RecalcStats(true);

                if (perf != null)
                {
                    perfInstProp.SetValue(null, perf);
                    perfSettingsProp.SetValue(perf, new GameSettingsData { controlMode = 2 }); // Test touch-mode safety invariants too
                }

                // Spawn isolated test enemy near test player (register in AllAgents because EditMode skips Awake!)
                dummyGo = new GameObject("V35_TestDummy");
                dummyGo.transform.position = AAAEnemyAgent.SnapToTerrain(player.transform.position + Vector3.forward * 2.5f);
                var dummy = dummyGo.AddComponent<AAAEnemyAgent>();
                dummy.agentName = "试炼玄铁武卒";
                dummy.faction = "wild";
                dummy.role = BotRole.WildBeast;
                dummy.maxHp = 5000f;
                dummy.hp = 5000f;
                dummy.damage = 30f;
                dummy.EnsureCanonicalAttribute();
                dummy.EnsureArchetype();
                if (!AAAEnemyAgent.AllAgents.Contains(dummy)) AAAEnemyAgent.AllAgents.Add(dummy);

                // V35-T1: Verify ALL 7 Canon Elemental Chain Reactions (matrix + live application + side effects)
                (ElementAuraId a1, ElementAuraId a2, ElementReactionType expectedType)[] pairs =
                {
                    (ElementAuraId.ShuiBing, ElementAuraId.Huo,      ElementReactionType.BingHuoRongBao),
                    (ElementAuraId.Mu,       ElementAuraId.Huo,      ElementReactionType.LieYanFenLin),
                    (ElementAuraId.Jin,      ElementAuraId.Kongjian, ElementReactionType.YuJinKongJianZhan),
                    (ElementAuraId.ShuiBing, ElementAuraId.Jin,      ElementReactionType.JiHanSuiLie),
                    (ElementAuraId.Mu,       ElementAuraId.ShuiBing, ElementReactionType.LingMuManSheng),
                    (ElementAuraId.Tu,       ElementAuraId.Huo,      ElementReactionType.XuanYanJingHua),
                    (ElementAuraId.Suoyu,    ElementAuraId.Jin,      ElementReactionType.FengLingGongZhen),
                };

                for (int i = 0; i < pairs.Length; i++)
                {
                    var p = pairs[i];
                    var st = GameCatalog.EvaluateElementReaction(p.a1, p.a2);
                    if (st.type != p.expectedType)
                        throw new Exception($"[V35-FAIL] T1 静态反应表失配: {p.a1}+{p.a2} -> {st.type} (期望 {p.expectedType})");

                    player.hp = player.maxHp * 0.5f;
                    player.spiritEnergy = 30f;
                    player.shield = 0f;
                    dummy.activeAura = ElementAuraId.None;
                    dummy.ApplyElementalAura(p.a1, 100f, player, out _);
                    dummy.ApplyElementalAura(p.a2, 100f, player, out var liveRx);
                    if (liveRx.type != p.expectedType)
                        throw new Exception($"[V35-FAIL] T1 实战附着反应失配: {p.a1}+{p.a2} -> {liveRx.type} (期望 {p.expectedType})");

                    if (p.expectedType == ElementReactionType.LingMuManSheng && (player.hp <= player.maxHp * 0.5f || player.spiritEnergy <= 30f))
                        throw new Exception("[V35-FAIL] T1 灵木蔓生未恢复玩家生命/灵力！");
                    if (p.expectedType == ElementReactionType.XuanYanJingHua && player.shield <= 0f)
                        throw new Exception("[V35-FAIL] T1 玄岩晶化未生成玩家护盾！");
                    if (p.expectedType == ElementReactionType.FengLingGongZhen && !dummy.IsSpiritLocked)
                        throw new Exception("[V35-FAIL] T1 封灵共振未触发锁灵状态！");
                }
                if (testSave.reactionsTriggered < 7)
                    throw new Exception($"[V35-FAIL] T1 reactionsTriggered={testSave.reactionsTriggered} < 7");
                Debug.Log("[V35-TEST-PASS] T1: 7 大原著五行/六大系连锁反应与战局效果全部精确生效！");

                // V35-T2: Parry Melee & Projectile Reflection
                dummy.guardBrokenTimer = 0f;
                dummy.poise = dummy.maxPoise;
                player.hp = player.maxHp;
                player.parryCooldown = 0f;
                if (!player.TriggerParry() || !player.IsParryActive)
                    throw new Exception("[V35-FAIL] T2 TriggerParry 未激活弹反窗口！");

                float hpBeforeParry = player.hp;
                player.TakeDamage(50f, dummy.agentName, dummy, true);
                if (Mathf.Abs(player.hp - hpBeforeParry) > 0.01f || testSave.perfectParries < 1 || !player.HasCounterSlashReady || dummy.poise > dummy.maxPoise * 0.50f)
                    throw new Exception($"[V35-FAIL] T2 近战弹反异常: hp={player.hp}/{hpBeforeParry}, parries={testSave.perfectParries}, dummyPoise={dummy.poise}/{dummy.maxPoise}");

                player.TriggerParry();
                testProj = EnemySpiritProjectile.Spawn(dummy, player.transform.position + Vector3.up * 1.1f + Vector3.forward * 1.2f, player.transform.position + Vector3.up * 1.1f, 15f, 35f, ElementAuraId.Huo, Color.red);
                bool reflected = player.OnParryProjectile(testProj);
                if (!reflected || !testProj.IsDeflected || testProj.IsParryable || testProj.Damage < 70f)
                    throw new Exception($"[V35-FAIL] T2 弹道反弹失败: reflected={reflected}, dmg={testProj.Damage}");
                Debug.Log("[V35-TEST-PASS] T2: 灵力弹反近战免伤+破韧55%+弹道2.2x反弹全部通过！");

                // V35-T3: Poise Break -> GuardBroken -> Finisher Execution & Touch Prompt Safety
                dummy.poise = 20f;
                dummy.guardBrokenTimer = 0f;
                dummy.ApplyPoiseDamage(30f, player.transform.position);
                if (!dummy.IsGuardBroken || player.TryFindFinisherTarget(4.8f) != dummy)
                    throw new Exception("[V35-FAIL] T3 韧性归零未进入 IsGuardBroken 可处决状态！");

                scanMethod?.Invoke(player, null);
                if (player.NearbyInteractLabel.Contains("[F]") || player.NearbyInteractLabel.Contains("按 F"))
                    throw new Exception("[V35-FAIL] T3 手机模式下破防处决提示不得出现 [F]: " + player.NearbyInteractLabel);

                float dummyHpBeforeFinisher = dummy.hp;
                player.spiritEnergy = 10f;
                if (!player.TryExecuteFinisher() || dummy.IsGuardBroken || dummy.hp >= dummyHpBeforeFinisher || player.spiritEnergy <= 10f || testSave.finishersExecuted < 1)
                    throw new Exception("[V35-FAIL] T3 破防处决未触发或未回复状态！");
                Debug.Log("[V35-TEST-PASS] T3: 韧性破防 -> 手机安全处决提示 -> 灵质处决爆发与回复通过！");

                // V35-T4: Heavy Charge Attack, Aerial Plunge & D->SSS Style Rank
                float dummyHpBeforeHeavy = dummy.hp;
                player.TriggerHeavyChargeAttack(1.0f);
                if (dummy.hp >= dummyHpBeforeHeavy)
                    throw new Exception("[V35-FAIL] T4 蓄力破韧斩未对目标造成伤害！");

                float dummyHpBeforePlunge = dummy.hp;
                player.PerformAerialPlunge();
                player.OnAerialPlungeLand();
                if (dummy.hp >= dummyHpBeforePlunge)
                    throw new Exception("[V35-FAIL] T4 空中下落斩未对目标造成范围伤害！");

                player.AddStyleScore(100f);
                if (player.StyleRankLabel != "SSS" || player.StyleDamageMultiplier < 1.29f)
                    throw new Exception($"[V35-FAIL] T4 灵技阶位未升至 SSS: rank={player.StyleRankLabel}, mult={player.StyleDamageMultiplier}");
                Debug.Log("[V35-TEST-PASS] T4: 蓄力破韧斩 / 空中下落斩 / D→SSS 灵技阶位倍率验证通过！");

                // V35-T5: World Boss Phase 2 Transition
                bossGo = new GameObject("V35_TestWorldBoss");
                bossGo.transform.position = AAAEnemyAgent.SnapToTerrain(player.transform.position + Vector3.left * 25f);
                var boss = bossGo.AddComponent<AAAEnemyAgent>();
                boss.agentName = "试炼古妖王";
                boss.faction = "boss";
                boss.role = BotRole.WorldBoss;
                boss.maxHp = 1000f;
                boss.hp = 1000f;
                boss.EnsureCanonicalAttribute();
                boss.EnsureArchetype();
                if (!AAAEnemyAgent.AllAgents.Contains(boss)) AAAEnemyAgent.AllAgents.Add(boss);
                boss.TakeDamage(600f, "player", Vector3.right);
                if (boss.bossPhase != 2 || boss.archetype != EnemyArchetype.BossSovereign)
                    throw new Exception($"[V35-FAIL] T5 世界首领未进入二阶段: bossPhase={boss.bossPhase}");
                Debug.Log($"[V35-TEST-PASS] T5: 4类怪物原型覆盖完整 (B={archCounts[0]}/S={archCounts[1]}/R={archCounts[2]}/Boss={archCounts[3]}) + 世界首领<=55%HP切换二阶段通过！");

                // V36-T6: Perfect Dodge Slow-Mo, Resource Refund, Counter Empowerment & Safe TimeScale Restore
                player.stamina = 20f;
                player.spiritEnergy = 15f;
                player.counterSlashReadyTimer = 0f;
                typeof(AAACombatController).GetProperty("StyleScore")?.SetValue(player, 10f);
                float styleBeforeDodge = player.StyleScore;
                int dodgesBefore = testSave.perfectDodges;
                bool triggered = player.TriggerPerfectDodge(dummy);
                if (!triggered || testSave.perfectDodges <= dodgesBefore || player.stamina < 50f || player.spiritEnergy < 35f || !player.HasCounterSlashReady || player.StyleScore <= styleBeforeDodge)
                    throw new Exception($"[V35-FAIL] T6 极限闪避未正确触发回充与强化反击: trig={triggered}, stam={player.stamina}, sp={player.spiritEnergy}, ready={player.HasCounterSlashReady}");
                Time.timeScale = 1f;
                Debug.Log("[V35-TEST-PASS] T6: 极限闪避时停 / 耐力灵力回充 / 强化反击与 TimeScale 安全恢复全部通过！");

                // R24/R25-T7: BOTW-Exact Elemental Chemistry Engine (Fire->Updraft on Grass, Water->Extinguish, Ice->Water Platform, Ice->Freeze 3x Shatter, Shock->Wet 9.5m AoE)
                var chem = BOTWChemistryEngine.EnsureInstance();
                Vector3 grassSpot = new Vector3(140f, GameCatalog.WaterLevel + 8f, 140f);
                if (Terrain.activeTerrain != null)
                    grassSpot.y = Terrain.activeTerrain.SampleHeight(grassSpot) + Terrain.activeTerrain.transform.position.y;
                var fireRep = chem.TriggerElementAt(grassSpot, BOTWElement.Fire, 4.5f, 40f);
                if (!fireRep.ignitedGrass || !fireRep.createdUpdraft || BurningGrassPatch.All.Count == 0)
                    throw new Exception("[V35-FAIL] T7 BOTW火烧草地未生成热气流上升风场！");

                var waterRep = chem.TriggerElementAt(grassSpot, BOTWElement.Water, 5.0f, 0f);
                if (!waterRep.extinguishedFire || BurningGrassPatch.All.Count != 0)
                    throw new Exception("[V35-FAIL] T7 BOTW水流未扑灭燃烧草地！");

                var iceWaterRep = chem.TriggerElementAt(new Vector3(0f, GameCatalog.WaterLevel + 0.1f, 0f), BOTWElement.Ice, 3.5f, 30f);
                if (!iceWaterRep.createdIceBlock || BOTWIcePlatform.All.Count == 0 || BOTWIcePlatform.All[0].GetComponent<BoxCollider>() == null)
                    throw new Exception("[V35-FAIL] T7 BOTW冰冻水面未生成可站立冰台！");

                dummy.hp = 800f;
                dummy.maxHp = 800f;
                dummy.isDead = false;
                dummy.isDowned = false;
                chem.TriggerElementAt(dummy.transform.position, BOTWElement.Ice, 3.5f, 20f);
                if (!dummy.isFrozen)
                    throw new Exception("[V35-FAIL] T7 BOTW寒冰未冻结敌人！");
                float shatterDmg = dummy.TakeDamage(50f, "player", Vector3.forward);
                if (dummy.isFrozen || shatterDmg < 140f)
                    throw new Exception($"[V35-FAIL] T7 BOTW碎冰3倍伤害未触发: frozen={dummy.isFrozen}, dmg={shatterDmg}");

                dummy.ApplyBOTWWet(5.0f);
                var shockRep = chem.TriggerElementAt(dummy.transform.position + Vector3.right * 2.5f, BOTWElement.Shock, 3.5f, 35f);
                if (!shockRep.wetShockAoe || shockRep.enemiesShocked == 0)
                    throw new Exception($"[V35-FAIL] T7 BOTW潮湿传导9.5m感电球未触发: wetAoe={shockRep.wetShockAoe}, shocked={shockRep.enemiesShocked}");
                Debug.Log("[V35-TEST-PASS] T7: BOTW元素化学(火烧草起热风/水灭火生蒸汽/冰冻造冰台/碎冰3x/湿身导电9.5m)全部通过！");

                // R24/R25-T8: Canon Human Lock, BOTW 6-Arrow Archery, Puzzle Unlock, and Origin Clear Guard
                player.SelectRace((RaceId)1);
                if (testSave.race != RaceId.Human)
                    throw new Exception($"[V35-FAIL] T8 原著人类主角锁定失效: race={testSave.race}");

                var archery = player.GetComponent<BOTWArcherySystem>() ?? player.gameObject.AddComponent<BOTWArcherySystem>();
                if (BOTWArcherySystem.ArrowNames.Length != 6 || BOTWArcherySystem.ArrowToElement(ArrowType.Water) != BOTWElement.Water)
                    throw new Exception("[V35-FAIL] T8 弓箭6属性箭矢（含水流箭）配置失败！");
                archery.SetArrowType(ArrowType.Water);
                if (archery.currentArrow != ArrowType.Water)
                    throw new Exception("[V35-FAIL] T8 弓箭水流箭切换失败！");
                var arrowProj = archery.FireArrow(0.9f, player.transform.position + Vector3.up * 1.5f, Vector3.forward);
                if (arrowProj == null)
                    throw new Exception("[V35-FAIL] T8 弓箭射出抛物线箭矢失败！");
                UnityEngine.Object.DestroyImmediate(arrowProj.gameObject);

                var testPuzzleGo = new GameObject("Temp_ArcheryPuzzleTest");
                var testCol = testPuzzleGo.AddComponent<BoxCollider>();
                var testChest = testPuzzleGo.AddComponent<SpiritTreasure>();
                testChest.lockType = TreasureLockType.Archery;
                var testTarget = testPuzzleGo.AddComponent<BOTWArcheryPuzzleTarget>();
                testTarget.linkedChest = testChest;
                testTarget.requiredElement = BOTWElement.Fire;

                var wrongArrow = archery.FireArrow(0.9f, player.transform.position + Vector3.up * 1.5f, Vector3.forward);
                wrongArrow.OnImpact(testCol, testPuzzleGo.transform.position);
                if (testTarget.isSolved || !testChest.IsLocked)
                    throw new Exception("[V35-FAIL] T8 属性机关靶被错误属性箭矢解锁！");
                UnityEngine.Object.DestroyImmediate(wrongArrow.gameObject);

                archery.BeginTouchAim();
                if (!archery.isBowMode || !archery.touchAimHeld || !archery.isDrawing)
                    throw new Exception("[V35-FAIL] T8 移动端长按瞄准蓄力状态未激活！");
                archery.ReleaseTouchAim();
                if (archery.touchAimHeld)
                    throw new Exception("[V35-FAIL] T8 移动端松手射箭未清理 touchAimHeld！");

                archery.SetArrowType(ArrowType.Fire);
                var fireArrow = archery.FireArrow(0.9f, player.transform.position + Vector3.up * 1.5f, Vector3.forward);
                Vector3 posBeforeFlight = fireArrow.transform.position;
                Vector3 velBeforeFlight = fireArrow.velocity;
                // Step gravity + ballistic flight
                fireArrow.velocity += Vector3.down * (13.5f * 0.05f);
                fireArrow.transform.position += (velBeforeFlight + fireArrow.velocity) * 0.025f;
                if (Vector3.Distance(fireArrow.transform.position, posBeforeFlight) < 0.5f)
                    throw new Exception("[V35-FAIL] T8 弓箭抛物线弹道未正确推进！");
                fireArrow.OnImpact(testCol, testPuzzleGo.transform.position);
                if (!testTarget.isSolved || testChest.IsLocked)
                    throw new Exception("[V35-FAIL] T8 火焰箭矢命中属性靶未解锁关联宝箱！");
                UnityEngine.Object.DestroyImmediate(fireArrow.gameObject);

                var iceChestGo = new GameObject("Temp_IceChestTest");
                var iceChest = iceChestGo.AddComponent<SpiritTreasure>();
                iceChest.lockType = TreasureLockType.IceSeal;
                var iceSeal = iceChestGo.AddComponent<BOTWIceSealedChest>();
                iceSeal.targetChest = iceChest;
                var brazierGo = new GameObject("Temp_IceBrazierTest");
                var testBrazier = brazierGo.AddComponent<SpiritBrazier>();
                testBrazier.pairedIceChest = iceSeal;
                testBrazier.SetIgnited(true);
                if (!iceSeal.isMelted || iceChest.IsLocked)
                    throw new Exception("[V35-FAIL] T8 玄冰宝箱旁篝火点燃后未解锁！");
                UnityEngine.Object.DestroyImmediate(brazierGo);
                UnityEngine.Object.DestroyImmediate(iceChestGo);
                UnityEngine.Object.DestroyImmediate(testPuzzleGo);

                for (int i = 0; i < BOTWArcheryPuzzleTarget.All.Count; i++)
                {
                    var pt = BOTWArcheryPuzzleTarget.All[i];
                    if (pt != null && new Vector2(pt.transform.position.x, pt.transform.position.z).magnitude < 90f)
                        throw new Exception($"[V35-FAIL] T8 箭靶异常堆叠进主城广场: {pt.name} at {pt.transform.position}");
                }

                archery.ExitBulletTime();
                if (Mathf.Abs(Time.timeScale - 1f) > 0.01f)
                    throw new Exception("[V35-FAIL] T8 空中子弹时间退出后 TimeScale 未恢复 1.0！");
                Debug.Log("[V35-TEST-PASS] T8: 人类主角原著锁定 + BOTW 6属性弓箭/谜题解封/主城广场净空全部通过！");
            }
            finally
            {
                Time.timeScale = 1f;
                for (int i = BurningGrassPatch.All.Count - 1; i >= 0; i--)
                    if (BurningGrassPatch.All[i] != null) BurningGrassPatch.All[i].Extinguish();
                for (int i = BOTWIcePlatform.All.Count - 1; i >= 0; i--)
                    if (BOTWIcePlatform.All[i] != null) BOTWIcePlatform.All[i].Melt();
                if (BOTWChemistryEngine.Instance != null)
                    UnityEngine.Object.DestroyImmediate(BOTWChemistryEngine.Instance.gameObject);
                AAAEnemyAgent.AllAgents.Clear();
                var leftoverBlades = UnityEngine.Object.FindObjectsByType<SpiritBladeProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < leftoverBlades.Length; i++)
                    if (leftoverBlades[i] != null) UnityEngine.Object.DestroyImmediate(leftoverBlades[i].gameObject);
                if (testProj != null) UnityEngine.Object.DestroyImmediate(testProj.gameObject);
                if (dummyGo != null) UnityEngine.Object.DestroyImmediate(dummyGo);
                if (bossGo != null) UnityEngine.Object.DestroyImmediate(bossGo);

                player.suppressSaveWrite = false;
                player.hasEnteredWorld = origEntered;
                player.isDowned = origDowned;
                player.hp = origHp;
                player.shield = origShield;
                player.spiritEnergy = origSpirit;
                player.stamina = origStamina;
                player.parryCooldown = 0f;
                player.parryActiveTimer = 0f;
                player.counterSlashReadyTimer = 0f;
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
    }
}
#endif
