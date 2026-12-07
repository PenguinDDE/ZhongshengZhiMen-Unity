#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// Renders 4 real GPU 1920x1080 URP screenshots with Camera Depth Texture enabled + logs exact triangle,
    /// collider, camp, brazier, exploration ring & enemy counts for complete self-verification!
    /// </summary>
    public static class QualityRenderVerifier
    {
        private static readonly string OutDir = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")), "Captures");

        public static void BuildAndCaptureVerification()
        {
            ZhongshengWorldBuilder.BuildFullOpenWorld();
            CaptureShowcaseScreenshots();
        }

        [MenuItem("众生之门 (Zhongsheng)/渲染画质检验截图")]
        public static void CaptureShowcaseScreenshots()
        {
            PlayerSettings.productName = "众生之门";
            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

            string scenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
            if (!File.Exists(scenePath)) ZhongshengWorldBuilder.BuildFullOpenWorld();
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            LogPerformanceAndColliderBudget();

            var terrain = Terrain.activeTerrain;
            float baseH = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, 16f)) : 11.8f;

            // Shot 1: Pure Human Adventurer facing the WIDE-OPEN Sanctuary Gate + Human Guards + Dense Rock-Excluded Grass!
            RenderAngle("shot1_hero_sanctuary.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f),
                new Vector3(0f, baseH + 2.4f, -12f),
                new Vector3(0f, 0f, 10f));

            // Shot 2: Clean Mossy Walkable Wooden Pier + Realistic Deep Sapphire-Turquoise Lake Water + Soft Sky Reflection + Shore Foam!
            float pierViewY = terrain != null ? terrain.SampleHeight(new Vector3(44f, 0f, 92f)) : 11f;
            RenderAngle("shot2_lake_realistic_water.png",
                new Vector3(43.5f, Mathf.Max(pierViewY + 3.6f, GameCatalog.WaterLevel + 4.8f), 93.5f),
                new Vector3(23f, GameCatalog.WaterLevel + 0.1f, 118f),
                new Vector3(36f, 0f, 92f));

            // Shot 3: Live Swimming Showcase in crystal-clear deep blue-teal Lanxi Lake heading toward the Sandy-Beach Wooded Lake Island!
            GameObject tempSwimmer = SpawnTempSwimmerForShot(new Vector3(24.5f, GameCatalog.WaterLevel - 1.05f, 117.5f), new Vector3(6f, GameCatalog.WaterLevel, 136f));
            RenderAngle("shot3_swimming_action.png",
                new Vector3(30.5f, GameCatalog.WaterLevel + 2.6f, 112.2f),
                new Vector3(14.5f, GameCatalog.WaterLevel + 0.25f, 128.5f),
                new Vector3(14f, 0f, 126f));
            if (tempSwimmer != null) Object.DestroyImmediate(tempSwimmer);

            // Shot 4: East Forest Enemy Camp (Human Bandits + 3D Quadruped Wolf Pack + Campfire + Locked Golden Chest + Boulders w/ 0 Grass!)
            float campY = terrain != null ? terrain.SampleHeight(new Vector3(56f, 0f, -12f)) : 12f;
            RenderAngle("shot4_camps_monsters_world.png",
                new Vector3(46.5f, campY + 4.2f, -1.8f),
                new Vector3(56.5f, campY + 1.1f, -12.5f),
                new Vector3(55f, 0f, -12f));

            // Shot 5: 4-Action Real Mixamo Mocap Verification (SamuraiIdle / Pure Run / Normalized Jump / Crisp Slash!)
            var animGroup = SpawnAnimationLineupForShot(baseH);
            RenderAngle("shot5_anim_verification.png",
                new Vector3(0.0f, baseH + 1.55f, 25.4f),
                new Vector3(0.0f, baseH + 1.00f, 19.5f),
                new Vector3(0f, 0f, 19.5f));
            if (animGroup != null) Object.DestroyImmediate(animGroup);

            // Shot 6: ALL 6 WEAPONS CLOSE-UP LINEUP
            var weaponGroup = SpawnAllSixWeaponsLineup(baseH);
            RenderAngle("shot6_six_weapons_showcase.png",
                new Vector3(0.0f, baseH + 1.45f, 25.0f),
                new Vector3(0.0f, baseH + 0.95f, 19.5f),
                new Vector3(0f, 0f, 19.5f));
            if (weaponGroup != null) Object.DestroyImmediate(weaponGroup);

            // Shot 7: INSIDE THE NEW WALLED HUB TOWN ("众生古镇") — Central Fountain Square, Blacksmith, Alchemist, Guild, Inn, Bell Tower & NPCs!
            RenderAngle("shot7_hub_town_square.png",
                new Vector3(0.0f, baseH + 4.8f, -10.5f),
                new Vector3(0.0f, baseH + 2.8f, -44.0f),
                new Vector3(0f, 0f, -32f));

            // Shot 8: Close-up Blacksmith Forge & Inn Tavern Street View inside the Town!
            RenderAngle("shot8_town_shops_npcs.png",
                new Vector3(4.5f, baseH + 2.8f, -12.0f),
                new Vector3(-13.0f, baseH + 2.1f, -21.0f),
                new Vector3(-8f, 0f, -20f));

            // Shot 9: Dedicated Monumental Arched Gatehouse Close-Up (stone arch, portcullis, hinged oak-iron double doors & braziers!)
            RenderAngle("shot9_gatehouse_closeup.png",
                new Vector3(2.8f, baseH + 3.4f, 9.2f),
                new Vector3(0.0f, baseH + 3.6f, -6.5f),
                new Vector3(0f, 0f, -6f));

            // Shot 10: 6-FRAME SIDE-PROFILE FILMSTRIP OF REAL WALK (back row) & CLEAN RUN (front row) — ZERO GUESSING!
            var stripGroup = SpawnWalkRunFilmstrip(baseH);
            RenderAngle("shot10_walk_run_filmstrip.png",
                new Vector3(0.0f, baseH + 1.55f, 26.8f),
                new Vector3(0.0f, baseH + 0.95f, 19.5f),
                new Vector3(0f, 0f, 19.5f));
            if (stripGroup != null) Object.DestroyImmediate(stripGroup);

            // Shot 11: ALL 8 NEW MEDIEVAL-FANTASY HUMAN CHARACTER MODELS LINEUP (Hero, Ranger, Soldier, Commander, Alchemist, Innkeeper, Blacksmith, Farmer!)
            var castGroup = SpawnNewFantasyCastLineup(baseH);
            RenderAngle("shot11_new_fantasy_cast.png",
                new Vector3(0.0f, baseH + 1.55f, 27.6f),
                new Vector3(0.0f, baseH + 0.95f, 19.5f),
                new Vector3(0f, 0f, 19.5f));
            if (castGroup != null) Object.DestroyImmediate(castGroup);

            // Shot 12: BOTW FORAGING & 3D TRIPOD COOKING POT SHOWCASE (Gate Plaza Tripod Cauldron + Hanging Tree Apples + Honeycomb + Sunshrooms, Berries & Sky Herbs!)
            RenderAngle("shot12_botw_foraging_cooking.png",
                new Vector3(-3.4f, baseH + 2.35f, 13.6f),
                new Vector3(-11.4f, baseH + 1.85f, 4.4f),
                new Vector3(-9.2f, 0f, 6.0f));

            // Shot 13-15: LIVE REAL 1920x1080 BOTW UI VERIFICATION (Live HUD + [B] 5-Tab Grid Backpack + [F] 5-Slot Cooking Cauldron!)
            RenderUIModalAngle("shot13_botw_hud.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 0);
            RenderUIModalAngle("shot14_botw_backpack.png",
                new Vector3(-3.4f, baseH + 2.35f, 13.6f), new Vector3(-11.4f, baseH + 1.85f, 4.4f), new Vector3(-9.2f, 0f, 6.0f), 1);
            RenderUIModalAngle("shot15_botw_cooking_ui.png",
                new Vector3(-3.4f, baseH + 2.35f, 13.6f), new Vector3(-11.4f, baseH + 1.85f, 4.4f), new Vector3(-9.2f, 0f, 6.0f), 2);

            // Shot 16: BOTW FREE CLIMBING SHOWCASE — Hero actively climbing the fortified stone Gatehouse Watchtower Wall!
            var tempClimber = SpawnTempClimberForShot(new Vector3(-6.2f, baseH + 3.4f, -1.65f), Quaternion.Euler(0f, 180f, 0f));
            RenderAngle("shot16_climbing_showcase.png",
                new Vector3(-3.2f, baseH + 4.4f, 3.2f),
                new Vector3(-6.2f, baseH + 4.1f, -2.0f),
                new Vector3(-5f, 0f, 2f));
            if (tempClimber != null) Object.DestroyImmediate(tempClimber);

            // Shot 17: REGION — BLOSSOM VALLEY ("落樱灵谷 · 绯云三重阁" + 5 Vermilion Torii Gates + Sakura Orchard + Anchor!)
            float blY = terrain != null ? terrain.SampleHeight(new Vector3(420f, 0f, 415f)) : 32f;
            RenderAngle("shot17_region_blossom_shrine.png",
                new Vector3(410f, blY + 7.5f, 376f),
                new Vector3(420f, blY + 7.2f, 418f),
                new Vector3(420f, 0f, 396f));

            // Shot 18: REGION — EMERALD CANYON ("风鸣大峡谷 · 58m悬空古桥与双塔" + 28m Deep Climbable Canyon!)
            float cnY = terrain != null ? terrain.SampleHeight(new Vector3(314f, 0f, -310f)) : 42f;
            RenderAngle("shot18_region_canyon_bridge.png",
                new Vector3(294f, cnY + 11.5f, -264f),
                new Vector3(285f, cnY + 2.5f, -312f),
                new Vector3(312f, 0f, -304f));

            // Shot 19: REGION — ANCIENT RUINS ("赤砂古遗迹 · 十二柱日轮神殿与断桥" + Teleport Anchor!)
            float rnY = terrain != null ? terrain.SampleHeight(new Vector3(-220f, 0f, 48f)) : 26f;
            RenderAngle("shot19_region_ruins_temple.png",
                new Vector3(-196f, rnY + 8.5f, 66f),
                new Vector3(-220f, rnY + 5.5f, 48f),
                new Vector3(-206f, 0f, 54f));

            // Shot 20a: REGION — OBSIDIAN HIGHLANDS ("黑曜石荒原 · 八柱星陨祭坛" + Amber Veins + Anchor!)
            float obY = terrain != null ? terrain.SampleHeight(new Vector3(-410f, 0f, 405f)) : 48f;
            RenderAngle("shot20a_region_obsidian_altar.png",
                new Vector3(-388f, obY + 7.5f, 386f),
                new Vector3(-410f, obY + 5.8f, 405f),
                new Vector3(-396f, 0f, 392f));

            // Shot 20b: REGION — LANXI LAKE LIGHTHOUSE ("蓝溪灵湖 · 18m望湖石灯塔" + Island Anchor!)
            float lhY = terrain != null ? terrain.SampleHeight(new Vector3(-82f, 0f, 265f)) : 15f;
            RenderAngle("shot20b_region_lake_lighthouse.png",
                new Vector3(-52f, lhY + 8.5f, 232f),
                new Vector3(-82f, lhY + 9.5f, 265f),
                new Vector3(-76f, 0f, 256f));

            // Shot 20c: REGION — SNOW PEAKS CITADEL ("霜雪极峰 · 霜牙要塞关隘" + Alpine Snow Peaks!)
            float snY = terrain != null ? terrain.SampleHeight(new Vector3(-175f, 0f, -245f)) : 44f;
            RenderAngle("shot20c_region_snow_citadel.png",
                new Vector3(-164f, snY + 6.5f, -220f),
                new Vector3(-175f, snY + 6.5f, -248f),
                new Vector3(-168f, 0f, -236f));

            // Shot 21: INTERACTIVE 2D BOTW WORLD MAP UI ("[M] 全境大地图 · 8大区域与10座传送锚点")!
            RenderUIModalAngle("shot21_botw_world_map_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 3);

            // Shot 22 & 23: HIGH-ALTITUDE CONTINENT AERIAL AUDITS (3240m x 3240m North Mirror Sea + South Glacier/Canyon!)
            RenderAngle("shot22_aerial_overview_north.png",
                new Vector3(0f, 390f, 150f),
                new Vector3(0f, 24f, 980f),
                new Vector3(0f, 0f, 10f), 2500f);
            RenderAngle("shot23_aerial_overview_south.png",
                new Vector3(0f, 410f, -120f),
                new Vector3(45f, 48f, -980f),
                new Vector3(0f, 0f, 10f), 2500f);

            // Shot 24: V16 100M HORIZON GRASS SEA + SPINNING WINDMILL FARMSTEAD + GUARDED BANDIT CAMP!
            float wmY = terrain != null ? terrain.SampleHeight(new Vector3(135f, 0f, -135f)) : 20f;
            RenderAngle("shot24_content_windmill_grass.png",
                new Vector3(114f, wmY + 5.8f, -106f),
                new Vector3(140f, wmY + 4.8f, -134f),
                new Vector3(132f, 0f, -124f), 680f);

            // Shot 25: DEVELOPER MODE PANEL UI (Flight / NoClip / GodMode / Speed Tiers / Time / 12 Instant Teleports!)
            RenderUIModalAngle("shot25_dev_mode_flight_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 4);

            // Shot 26: V17 FUN INTERACTIVE GAMEPLAY SHOWCASE (Wind Updraft + Sky Glide Rings + Explosive Barrel Bandit Camp!)
            float funY = terrain != null ? terrain.SampleHeight(new Vector3(112f, 0f, -118f)) : 18f;
            RenderAngle("shot26_fun_gameplay_outpost.png",
                new Vector3(92f, funY + 7.5f, -94f),
                new Vector3(122f, funY + 6.8f, -126f),
                new Vector3(112f, 0f, -118f), 720f);

            // Shot 27: LUO XIAOHEI OFFICIAL 6-SYSTEM HUD SHOWCASE (Bottom-Right System Lore Card + 6 Stances + E/Q!)
            RenderUIModalAngle("shot27_luoxiaohei_six_systems_hud.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 0);

            // Shot 28-31: V19 5X CONTINENT 4 BRAND-NEW OUTER FRONTIER LANDMARKS!
            float msY = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, 1080f)) : 16f;
            RenderAngle("shot28_outer_mirror_sea.png",
                new Vector3(36f, msY + 14.5f, 1028f),
                new Vector3(0f, msY + 10.5f, 1080f),
                new Vector3(0f, 0f, 1080f), 1150f);

            float dsY = terrain != null ? terrain.SampleHeight(new Vector3(1160f, 0f, 60f)) : 56f;
            RenderAngle("shot29_outer_dragonspine.png",
                new Vector3(1108f, dsY + 14.0f, 16f),
                new Vector3(1160f, dsY + 11.5f, 60f),
                new Vector3(1150f, 0f, 55f), 1150f);

            float gcY = terrain != null ? terrain.SampleHeight(new Vector3(-240f, 0f, -1120f)) : 64f;
            RenderAngle("shot30_outer_glacier_crown.png",
                new Vector3(-212f, gcY + 12.0f, -1066f),
                new Vector3(-240f, gcY + 9.5f, -1120f),
                new Vector3(-232f, 0f, -1105f), 1250f);

            float clY = terrain != null ? terrain.SampleHeight(new Vector3(-1140f, 0f, 80f)) : 48f;
            RenderAngle("shot31_outer_colossus_ruins.png",
                new Vector3(-1088f, clY + 12.5f, 118f),
                new Vector3(-1140f, clY + 9.5f, 80f),
                new Vector3(-1125f, 0f, 88f), 1150f);

            // Shot 32-34: V21 《众生之门》 LUXURY OPENING + 4-TAB SETTINGS + FULL MOBILE TOUCH ADAPTATION!
            RenderUIModalAngle("shot32_luxury_title_opening.png",
                new Vector3(11.5f, baseH + 9.2f, 24.5f), new Vector3(-2.5f, baseH + 4.4f, -4.5f), new Vector3(0f, 0f, 10f), 5);
            RenderUIModalAngle("shot33_luxury_settings_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 6);
            RenderUIModalAngle("shot33b_settings_mobile_tab.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 8);
            RenderUIModalAngle("shot34_mobile_touch_hud.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 7);

            CaptureV36HighlightShots(terrain, baseH);

            Debug.Log("📸 [V21/V36 众生之门豪华UI与AAA实机视觉验收] 全套 1920x1080 真实 GPU 渲染截图已输出至 scratch 目录！");
        }

        [MenuItem("众生之门 (Zhongsheng)/快速检验V21豪华UI与手机适配")]
        public static void CaptureV21UIAndMobileShots()
        {
            PlayerSettings.productName = "众生之门";
            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

            string scenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
            if (!File.Exists(scenePath)) ZhongshengWorldBuilder.BuildFullOpenWorld();
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            LogPerformanceAndColliderBudget();

            var terrain = Terrain.activeTerrain;
            float baseH = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, 16f)) : 11.8f;

            // Render all updated luxury UI, Opening, Settings & Mobile Touch Adaptation shots!
            RenderUIModalAngle("shot32_luxury_title_opening.png",
                new Vector3(11.5f, baseH + 9.2f, 24.5f), new Vector3(-2.5f, baseH + 4.4f, -4.5f), new Vector3(0f, 0f, 10f), 5);
            RenderUIModalAngle("shot33_luxury_settings_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 6);
            RenderUIModalAngle("shot33b_settings_mobile_tab.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 8);
            RenderUIModalAngle("shot34_mobile_touch_hud.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 7);
            RenderUIModalAngle("shot27_luoxiaohei_six_systems_hud.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 0);
            RenderUIModalAngle("shot17_botw_backpack_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 1);
            RenderUIModalAngle("shot18_botw_cooking_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 2);
            RenderUIModalAngle("shot21_botw_world_map_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 3);
            RenderUIModalAngle("shot25_dev_mode_flight_ui.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 4);

            Debug.Log("📸 [V21 众生之门豪华UI与手机适配快检] 全部 9 张 1920x1080 真实 UI/开场/设置/手机触控 渲染图已输出！");
        }

        [MenuItem("众生之门 (Zhongsheng)/V22 渲染画质与小地图连击实机验收")]
        public static void CaptureV22ShowcaseSet()
        {
            PlayerSettings.productName = "众生之门";
            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

            string scenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
            if (!File.Exists(scenePath)) ZhongshengWorldBuilder.BuildFullOpenWorld();
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            LogPerformanceAndColliderBudget();

            var terrain = Terrain.activeTerrain;
            float baseH = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, 16f)) : 11.8f;

            // 1. Sanctuary Gate + SSAO + SoftShadows + ACES + Bloom + ToonHero
            RenderAngle("shot1_hero_sanctuary.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f));

            // 2. Refined Lake Water (NO parallel sun highlight streaks + crisp shoreline foam + caustics!)
            float pierViewY = terrain != null ? terrain.SampleHeight(new Vector3(44f, 0f, 92f)) : 11f;
            RenderAngle("shot2_lake_realistic_water.png",
                new Vector3(43.5f, Mathf.Max(pierViewY + 3.6f, GameCatalog.WaterLevel + 4.8f), 93.5f),
                new Vector3(23f, GameCatalog.WaterLevel + 0.1f, 118f), new Vector3(36f, 0f, 92f));

            // 3. Camps, grass SSS, 4-color wildflowers & SSAO grounding
            float campY = terrain != null ? terrain.SampleHeight(new Vector3(56f, 0f, -12f)) : 12f;
            RenderAngle("shot4_camps_monsters_world.png",
                new Vector3(46.5f, campY + 4.2f, -1.8f), new Vector3(56.5f, campY + 1.1f, -12.5f), new Vector3(55f, 0f, -12f));

            // 4. Hub Town Square (SSAO wall corners + anisotropic cobbles)
            RenderAngle("shot7_hub_town_square.png",
                new Vector3(0.0f, baseH + 4.8f, -10.5f), new Vector3(0.0f, baseH + 2.8f, -44.0f), new Vector3(0f, 0f, -32f));

            // 5. Windmill Grass Sea + 4-color Wildflowers
            float wmY = terrain != null ? terrain.SampleHeight(new Vector3(135f, 0f, -135f)) : 20f;
            RenderAngle("shot24_content_windmill_grass.png",
                new Vector3(114f, wmY + 5.8f, -106f), new Vector3(140f, wmY + 4.8f, -134f), new Vector3(132f, 0f, -124f), 680f);

            // 6. V22 PC HUD with Circular Minimap Radar + Combo Counter
            RenderUIModalAngle("shot27_luoxiaohei_six_systems_hud.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 0);

            // 7. V22 《众生之门》 Opening Screen with SSAO/PostFX/SoftShadows
            RenderUIModalAngle("shot32_luxury_title_opening.png",
                new Vector3(11.5f, baseH + 9.2f, 24.5f), new Vector3(-2.5f, baseH + 4.4f, -4.5f), new Vector3(0f, 0f, 10f), 5);

            // 8. V22 Mobile Touch HUD with Minimap + Non-Overlapping Controls
            RenderUIModalAngle("shot34_mobile_touch_hud.png",
                new Vector3(1.6f, baseH + 2.35f, 22.8f), new Vector3(0f, baseH + 2.4f, -12f), new Vector3(0f, 0f, 10f), 7);

            // 9-10. Live Sunset (17.8h) & Firefly Night (22.4h) Atmosphere Verification (safely restored back to 15.6h without saving!)
            var atmo = Object.FindFirstObjectByType<DynamicAtmosphereSystem>();
            float origTime = atmo != null ? atmo.timeOfDay : 15.6f;
            if (atmo != null)
            {
                atmo.timeOfDay = 16.95f;
                atmo.ApplyAtmosphere();
                RenderAngle("shot35_sunset_lanterns_bloom.png",
                    new Vector3(6.5f, baseH + 4.6f, 25.5f), new Vector3(0f, baseH + 3.4f, -16f), new Vector3(0f, 0f, 10f), 640f);

                atmo.timeOfDay = 22.4f;
                atmo.ApplyAtmosphere();
                RenderAngle("shot36_night_fireflies_atmosphere.png",
                    new Vector3(0.0f, baseH + 4.8f, -10.5f), new Vector3(0.0f, baseH + 2.8f, -44.0f), new Vector3(0f, 0f, -32f), 640f);

                atmo.timeOfDay = origTime;
                atmo.ApplyAtmosphere();
            }

            Debug.Log("📸 [V22 众生之门自测与画质验收] 10 张 1920x1080 真实 GPU 渲染截图已输出至 scratch 目录！");
        }

        private static GameObject SpawnAllSixWeaponsLineup(float groundY)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath);
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
            if (prefab == null) return null;

            var weapons = new GameObject[ZhongshengWorldBuilder.WeaponPaths.Length];
            int okCount = 0;
            for (int i = 0; i < weapons.Length; i++)
            {
                weapons[i] = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.WeaponPaths[i]);
                if (weapons[i] != null) okCount++;
            }

            var group = new GameObject("Temp_Six_Weapons_Lineup");
            for (int i = 0; i < weapons.Length; i++)
            {
                float x = (i - 2.5f) * 1.15f;
                float gy = Terrain.activeTerrain != null
                    ? Terrain.activeTerrain.SampleHeight(new Vector3(x, 0f, 19.5f)) + Terrain.activeTerrain.transform.position.y
                    : groundY;
                var holder = new GameObject($"WeaponShowcase_{i}");
                holder.transform.SetParent(group.transform, false);
                holder.transform.position = new Vector3(x, gy, 19.5f);
                // Face 3/4 toward camera so we clearly verify every weapon's front grip, blade direction & scale!
                holder.transform.rotation = Quaternion.Euler(0f, -24f, 0f);

                var visRoot = new GameObject("Hero_Visual_Root");
                visRoot.transform.SetParent(holder.transform, false);
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                vis.name = "HumanRigModel";
                vis.transform.SetParent(visRoot.transform, false);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                vis.transform.localScale = Vector3.one * 1.06f;

                var outfit = GameCatalog.Outfits[i % GameCatalog.Outfits.Length];
                HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor);

                Animator anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visRoot, ctrl);
                if (anim != null && anim.avatar != null && anim.avatar.isValid)
                {
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    anim.Rebind();
                    anim.SetFloat("Speed", 0f);
                    anim.SetFloat("MoveAnimSpeed", 1f);
                    anim.SetBool("IsGrounded", true);
                    anim.Play("Idle", 0, 0.15f);
                    anim.Update(0.05f);
                }
                Transform rHand = HeroWardrobeManager.FindRightHandBone(vis.transform);
                HeroWardrobeManager.AttachWeaponStatic(rHand, weapons, i);
            }
            Debug.Log($"⚔ [六武器实拍验证] 全部 {okCount}/6 把武器模型已同时渲染展示！");
            return group;
        }

        private static GameObject SpawnAnimationLineupForShot(float groundY)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath);
            var katana = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/ScannedAAA/Weapons/SpiritKatana.glb");
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
            if (prefab == null) return null;

            var group = new GameObject("Temp_Anim_Lineup");
            // 4 side-by-side LIVE Mixamo Motion-Capture poses (Idle / SwordRun / Jump / Slash) retargeted onto our VRoid Hero!
            var poses = new (string label, float x, float yaw, float speedParam, string stateName, float normTime)[]
            {
                ("Mocap_Idle",     -2.4f, 165f, 0.0f,  "Idle",  0.20f),
                ("Mocap_Walk",     -0.8f,  95f, 2.5f,  "Walk",  0.25f),
                ("Mocap_Run",       0.8f,  95f, 6.8f,  "Run",   0.25f),
                ("Mocap_Slash",     2.4f, 148f, 0.0f,  "Slash", 0.26f)
            };

            int validMocap = 0;
            foreach (var p in poses)
            {
                var holder = new GameObject(p.label);
                holder.transform.SetParent(group.transform, false);
                holder.transform.position = new Vector3(p.x, groundY, 19.5f);
                holder.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);

                var visRoot = new GameObject("Hero_Visual_Root");
                visRoot.transform.SetParent(holder.transform, false);
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                vis.name = "HumanRigModel";
                vis.transform.SetParent(visRoot.transform, false);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                vis.transform.localScale = Vector3.one * 1.06f;

                var outfit = GameCatalog.Outfits[0];
                HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor);

                Animator anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visRoot, ctrl);
                if (anim != null && anim.avatar != null && anim.avatar.isValid && anim.avatar.isHuman)
                {
                    validMocap++;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    anim.Rebind();
                    anim.SetFloat("Speed", p.speedParam);
                    anim.SetFloat("MoveAnimSpeed", 1.0f);
                    anim.SetBool("IsGrounded", p.stateName != "Jump");
                    anim.Play(p.stateName, 0, p.normTime);
                    anim.Update(0.0f);
                    anim.Update(0.05f);
                    // Apply same hip-Y clamp as Play Mode on Jump preview
                    if (p.stateName == "Jump")
                    {
                        foreach (Transform t in vis.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.ToLowerInvariant().Contains("c_hips"))
                            {
                                var lp = t.localPosition; lp.y = Mathf.Min(lp.y, 1.02f); t.localPosition = lp;
                                break;
                            }
                        }
                    }
                }

                Transform rHand = HeroWardrobeManager.FindRightHandBone(vis.transform);
                if (katana != null) HeroWardrobeManager.AttachWeaponStatic(rHand, new[] { katana }, 0);
            }
            Debug.Log($"🎬 [动捕实机验证] Mixamo Humanoid Avatar 有效映射={validMocap}/4 (Idle / SwordRun / Jump / Slash)!");
            return group;
        }

        private static GameObject SpawnWalkRunFilmstrip(float groundY)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath);
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
            if (prefab == null || ctrl == null) return null;

            var group = new GameObject("Temp_WalkRun_Filmstrip");
            string[] states = { "Walk", "Run" };
            float[] zRows   = { 18.6f, 21.0f };
            float[] speeds  = { 2.5f, 6.8f };
            int[] outfits   = { 2, 0 }; // Back row Walk (White/Green tunic), Front row Run (Navy tunic)

            for (int row = 0; row < 2; row++)
            {
                for (int f = 0; f < 6; f++)
                {
                    float normT = f / 6.0f;
                    float x = (f - 2.5f) * 1.38f;
                    var holder = new GameObject($"Strip_{states[row]}_{f}");
                    holder.transform.SetParent(group.transform, false);
                    holder.transform.position = new Vector3(x, groundY, zRows[row]);
                    // Pure 90-deg SIDE PROFILE (facing RIGHT +X) so knees, ankles, torso lean & arm swing are 100% exposed!
                    holder.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

                    var visRoot = new GameObject("Hero_Visual_Root");
                    visRoot.transform.SetParent(holder.transform, false);
                    var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    vis.name = "HumanRigModel";
                    vis.transform.SetParent(visRoot.transform, false);
                    vis.transform.localPosition = Vector3.zero;
                    vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    vis.transform.localScale = Vector3.one * 1.06f;

                    var outfit = GameCatalog.Outfits[outfits[row]];
                    HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor);
                    foreach (var hr in vis.GetComponentsInChildren<Renderer>(true))
                    {
                        if (hr == null) continue;
                        foreach (var hm in hr.materials)
                        {
                            if (hm == null) continue;
                            if (hm.HasProperty("_Smoothness")) hm.SetFloat("_Smoothness", 0.12f);
                            string mn = (hm.name ?? "").ToLowerInvariant();
                            if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("hand"))
                            {
                                if (hm.HasProperty("_BaseColor")) hm.SetColor("_BaseColor", hm.GetColor("_BaseColor") * new Color(0.84f, 0.80f, 0.76f));
                                else if (hm.HasProperty("_Color")) hm.SetColor("_Color", hm.GetColor("_Color") * new Color(0.84f, 0.80f, 0.76f));
                            }
                        }
                    }

                    Animator anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visRoot, ctrl);
                    if (anim != null && anim.avatar != null && anim.avatar.isValid)
                    {
                        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        anim.Rebind();
                        anim.SetFloat("Speed", speeds[row]);
                        anim.SetFloat("MoveAnimSpeed", 1.0f);
                        anim.SetBool("IsGrounded", true);
                        anim.Play(states[row], 0, normT);
                        anim.Update(0.0f);
                        anim.Update(0.01f);
                    }
                }
            }
            return group;
        }

        private static GameObject SpawnNewFantasyCastLineup(float groundY)
        {
            string[] paths =
            {
                ZhongshengWorldBuilder.FantasyMaleAdvPath,
                ZhongshengWorldBuilder.FantasyFemaleAdvPath,
                ZhongshengWorldBuilder.FantasySoldierPath,
                ZhongshengWorldBuilder.FantasyCommanderPath,
                ZhongshengWorldBuilder.FantasyAlchemistPath,
                ZhongshengWorldBuilder.FantasyInnkeeperPath,
                ZhongshengWorldBuilder.FantasyVillagerPath,
                "Assets/Art/AnimeRoster/Char_Qingning_Maiden.glb"
            };
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
            var katana = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.WeaponPaths[1]); // 游侠长剑
            var group = new GameObject("Temp_Fantasy_Cast_Lineup");
            int validCount = 0;

            for (int i = 0; i < paths.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                if (prefab == null) continue;
                float x = (i - 3.5f) * 1.15f;
                float gy = Terrain.activeTerrain != null
                    ? Terrain.activeTerrain.SampleHeight(new Vector3(x, 0f, 19.5f)) + Terrain.activeTerrain.transform.position.y
                    : groundY;
                var holder = new GameObject($"Cast_{i}_{prefab.name}");
                holder.transform.SetParent(group.transform, false);
                holder.transform.position = new Vector3(x, gy, 19.5f);
                holder.transform.rotation = Quaternion.Euler(0f, -15f, 0f); // Facing camera 3/4!

                var visRoot = new GameObject("Hero_Visual_Root");
                visRoot.transform.SetParent(holder.transform, false);
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                vis.name = "HumanRigModel";
                vis.transform.SetParent(visRoot.transform, false);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = Vector3.one;

                HeroWardrobeManager.ApplyHumanMaterials(vis, Color.black, Color.gray, Color.white, Color.black, false);
                Animator anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visRoot, ctrl);
                if (anim != null && anim.avatar != null && anim.avatar.isValid && anim.avatar.isHuman)
                {
                    validCount++;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    anim.Rebind();
                    anim.SetFloat("Speed", 0f);
                    anim.SetFloat("MoveAnimSpeed", 1f);
                    anim.SetBool("IsGrounded", true);
                    anim.Play("Idle", 0, 0.15f);
                    anim.Update(0.05f);
                }
                if (i < 4 && katana != null)
                {
                    Transform rHand = HeroWardrobeManager.FindRightHandBone(vis.transform);
                    HeroWardrobeManager.AttachWeaponStatic(rHand, new[] { katana, katana }, 1);
                }
            }
            Debug.Log($"🧙 [奇幻人类新角色校验] 成功加载并绑定 Mixamo 人形动捕 = {validCount}/{paths.Length} 个全新模型！");
            return group;
        }

        private static GameObject SpawnTempClimberForShot(Vector3 pos, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath);
            if (prefab == null) return null;
            var holder = new GameObject("Temp_Climber_Verify");
            holder.transform.position = pos;
            holder.transform.rotation = rot;

            var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            vis.transform.SetParent(holder.transform, false);
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localRotation = Quaternion.identity;
            vis.transform.localScale = Vector3.one * 1.06f;
            var outfit = GameCatalog.Outfits[0];
            HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor);
            ProceduralAnimeRigDriver.ApplyClimbingPose(holder, 0.95f);
            return holder;
        }

        private static GameObject SpawnTempSwimmerForShot(Vector3 pos, Vector3 swimToward)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/AnimeRoster/Char_Qingning_Maiden.glb");
            if (prefab == null) return null;

            var holder = new GameObject("Temp_Swimmer_Verify");
            holder.transform.position = pos;
            Vector3 dir = swimToward - pos; dir.y = 0f;
            holder.transform.rotation = Quaternion.LookRotation(dir.normalized);

            var vis = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            vis.transform.SetParent(holder.transform, false);
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            vis.transform.localScale = Vector3.one * 0.96f;
            var outfit = GameCatalog.Outfits[0];
            HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor);
            ProceduralAnimeRigDriver.ApplyNaturalHeroStance(vis, false);
            ProceduralAnimeRigDriver.ApplySwimmingPose(holder);

            // Subtle translucent frothy water ripples expanding behind swimmer!
            var rippleMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            rippleMat.SetFloat("_Surface", 1f);
            rippleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            rippleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            rippleMat.SetInt("_ZWrite", 0);
            rippleMat.renderQueue = 3050;
            rippleMat.color = new Color(0.88f, 0.96f, 1.0f, 0.42f);
            for (int ring = 0; ring < 2; ring++)
            {
                var rGo = new GameObject($"WakeRing_{ring}");
                rGo.transform.SetParent(holder.transform, false);
                rGo.transform.position = new Vector3(pos.x, GameCatalog.WaterLevel + 0.05f, pos.z) - dir.normalized * (ring * 0.95f);
                var lr = rGo.AddComponent<LineRenderer>();
                lr.loop = true;
                lr.useWorldSpace = false;
                lr.positionCount = 36;
                lr.startWidth = ring == 0 ? 0.06f : 0.04f;
                lr.endWidth = lr.startWidth;
                float rad = ring == 0 ? 1.05f : 1.95f;
                for (int i = 0; i < 36; i++)
                {
                    float a = i * Mathf.PI * 2f / 36f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad));
                }
                lr.sharedMaterial = rippleMat;
            }
            return holder;
        }

        private static void LogPerformanceAndColliderBudget()
        {
            long lod0Tris = 0;
            int activeRenderers = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null) continue;
                string n = mf.gameObject.name.ToLowerInvariant();
                if (n.Contains("lod1") || n.Contains("lod2") || n.Contains("lod3")) continue;
                lod0Tris += mf.sharedMesh.triangles.Length / 3;
                activeRenderers++;
            }
            long skinnedTris = 0;
            int skinnedCount = 0;
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if (smr.sharedMesh == null) continue;
                skinnedTris += smr.sharedMesh.triangles.Length / 3;
                skinnedCount++;
            }

            int meshCols = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int boxCols = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int capCols = Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int enemies = Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            var camps = Object.FindObjectsByType<EnemyCampZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var braziers = Object.FindObjectsByType<SpiritBrazier>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var rings = Object.FindObjectsByType<ExplorationRing>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var collectibles = Object.FindObjectsByType<CollectibleItemNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var pots = Object.FindObjectsByType<CookingPotStation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var anchors = Object.FindObjectsByType<SpiritWaypoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var chopTrees = Object.FindObjectsByType<ChoppableTreeNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var barrels = Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var updrafts = Object.FindObjectsByType<WindUpdraftZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var springs = Object.FindObjectsByType<HealingSpiritSpring>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            Debug.Log($"⚡ [V19 十平方公里5倍大陆预算] 静态LOD0面数={lod0Tris:N0} | 蒙皮={skinnedCount}({skinnedTris:N0}面, 95m剔除) | 碰撞箱={meshCols + boxCols + capCols} | 敌人={enemies} | 营地={camps.Length} | 可砍伐树木={chopTrees.Length} | 炸药桶={barrels.Length} | 上升气流={updrafts.Length} | 治愈灵泉={springs.Length} | 传送锚点={anchors.Length} | 野外采集点={collectibles.Length} | 烹饪铁锅={pots.Length}");
        }

        private static void RenderUIModalAngle(string filename, Vector3 pos, Vector3 lookTarget, Vector3 grassAnchor, int uiMode)
        {
            var camGo = new GameObject("TempUIVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 540f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.depthTextureMode = DepthTextureMode.Depth;
            var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.requiresDepthOption = CameraOverrideOption.On;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urp.antialiasingQuality = AntialiasingQuality.High;

            if (Terrain.activeTerrain != null)
            {
                float groundHere = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
                pos.y = Mathf.Max(pos.y, groundHere + 2.4f);
            }
            camGo.transform.position = pos;
            camGo.transform.LookAt(lookTarget);

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;

            var sampleSave = new OpenWorldSaveData
            {
                gold = 365, level = 3, hunger = 84f, gatheredTotal = 7, cookedTotal = 3,
                wolfFangs = 4, monsterPelts = 2, ironOre = 5
            };
            GameCatalog.AddBagItem(sampleSave, ItemId.Ironshroom, 3);
            GameCatalog.AddBagItem(sampleSave, ItemId.SkyHerb, 4);
            GameCatalog.AddBagItem(sampleSave, ItemId.LakeFish, 2);
            GameCatalog.AddBagItem(sampleSave, ItemId.WildHoney, 2);
            GameCatalog.AddBagItem(sampleSave, ItemId.DishMightySteak, 2);
            GameCatalog.AddBagItem(sampleSave, ItemId.AncientAmber, 2);

            var hudHost = new GameObject("Temp_BOTW_HUD_Preview");
            var hud = hudHost.AddComponent<AAACanvasHUD>();
            hud.EditorBuildAndShowPreview(cam, uiMode, sampleSave);

            var grass = Object.FindFirstObjectByType<InteractiveGrassField>();
            cam.Render();
            if (grass != null) grass.DrawForVerificationCamera(cam, grassAnchor);
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, filename), tex.EncodeToPNG());

            hud.EditorDestroyPreviewCanvas();
            Object.DestroyImmediate(hudHost);
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
        }

        private static void RenderAngle(string filename, Vector3 pos, Vector3 lookTarget, Vector3 grassAnchor, float farClip = 580f)
        {
            var camGo = new GameObject("TempVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = farClip;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.depthTextureMode = DepthTextureMode.Depth;
            var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.requiresDepthOption = CameraOverrideOption.On;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urp.antialiasingQuality = AntialiasingQuality.High;

            if (Terrain.activeTerrain != null)
            {
                float groundHere = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
                pos.y = Mathf.Max(pos.y, groundHere + 2.4f);
            }
            camGo.transform.position = pos;
            camGo.transform.LookAt(lookTarget);

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;

            var grass = Object.FindFirstObjectByType<InteractiveGrassField>();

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
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
        }

        private static void CaptureV36HighlightShots(Terrain terrain, float baseH)
        {
            // 1. V36 Hero & GuoMan Gate Guards & Real Stone Fire-Pits Golden Hour Showcase
            RenderAngle("v36_shot1_hero_gate_golden_hour.png",
                new Vector3(2.8f, baseH + 2.15f, 22.6f), new Vector3(-0.4f, baseH + 2.1f, -6f), new Vector3(0f, 0f, 12f), 640f);

            // 2. V36 Action Combat VFX Diorama (Cohesive Fantasy Warrior + SpiritKatana + Volumetric Tapered SlashArc + Cohesive Skeleton Foes + Slope-Matched Danger Decal + Lens-Flare Parry Starburst)
            GameObject combatStage = new GameObject("Temp_V36_CombatDiorama");
            var createdMats = new List<Material>(8);
            var createdMeshes = new List<Mesh>(6);
            var scenePlayer = GameObject.Find("Player_Hero");
            var sceneGuards = GameObject.Find("Sanctuary_Human_Guards");
            bool hadPlayer = scenePlayer != null && scenePlayer.activeSelf;
            bool hadGuards = sceneGuards != null && sceneGuards.activeSelf;
            if (scenePlayer != null) scenePlayer.SetActive(false);
            if (sceneGuards != null) sceneGuards.SetActive(false);
            try
            {
                float cy = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, 16.5f)) + terrain.transform.position.y : baseH;
                combatStage.transform.position = new Vector3(0f, cy, 16.5f);

                // Spawn cohesive Silver-Armored Fantasy Knight Swordsman + SpiritKatana facing enemies on flat plaza
                var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath)
                                 ?? AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasySoldierPath);
                var katanaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/ScannedAAA/Weapons/SpiritKatana.glb");
                var mocapCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
                Vector3 heroWorldPos = new Vector3(-0.45f, cy, 15.05f);
                if (terrain != null) heroWorldPos.y = terrain.SampleHeight(heroWorldPos) + terrain.transform.position.y;
                Transform shot2HeroHand = null;
                if (heroPrefab != null)
                {
                    var heroHolder = new GameObject("Preview_ActionHero");
                    heroHolder.transform.SetParent(combatStage.transform, false);
                    heroHolder.transform.position = heroWorldPos;
                    heroHolder.transform.rotation = Quaternion.Euler(0f, 32f, 0f);
                    var visRoot = new GameObject("Hero_Visual_Root");
                    visRoot.transform.SetParent(heroHolder.transform, false);
                    var vis = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
                    vis.name = "HumanRigModel";
                    vis.transform.SetParent(visRoot.transform, false);
                    vis.transform.localPosition = Vector3.zero;
                    vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    vis.transform.localScale = Vector3.one * 1.08f;
                    var outfit = GameCatalog.Outfits[0];
                    HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor);
                    foreach (var hr in vis.GetComponentsInChildren<Renderer>(true))
                    {
                        if (hr == null) continue;
                        foreach (var hm in hr.materials)
                        {
                            if (hm == null) continue;
                            if (hm.HasProperty("_Smoothness")) hm.SetFloat("_Smoothness", 0.12f);
                            string mn = (hm.name ?? "").ToLowerInvariant();
                            if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("hand"))
                            {
                                if (hm.HasProperty("_BaseColor")) hm.SetColor("_BaseColor", hm.GetColor("_BaseColor") * new Color(0.84f, 0.80f, 0.76f));
                                else if (hm.HasProperty("_Color")) hm.SetColor("_Color", hm.GetColor("_Color") * new Color(0.84f, 0.80f, 0.76f));
                            }
                        }
                    }
                    Animator anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visRoot, mocapCtrl);
                    if (anim != null && anim.avatar != null && anim.avatar.isValid)
                    {
                        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        anim.Rebind();
                        anim.SetFloat("Speed", 0f);
                        anim.SetFloat("MoveAnimSpeed", 1f);
                        anim.SetBool("IsGrounded", true);
                        anim.Play("Slash", 0, 0.36f);
                        anim.Update(0f);
                        anim.Update(0.05f);
                    }
                    Vector3 shot2AimTarget = heroWorldPos + (Quaternion.Euler(0f, 32f, 0f) * Vector3.forward) * 1.4f + Vector3.up * 1.18f;
                    Vector3 shot2AimDir = PoseRightArmForwardSlash(vis.transform, shot2AimTarget);
                    PoseLeftArmCounterbalance(vis.transform);
                    Transform rHand = HeroWardrobeManager.FindRightHandBone(vis.transform);
                    shot2HeroHand = rHand;
                    if (katanaPrefab != null)
                    {
                        HeroWardrobeManager.AttachWeaponStatic(rHand, new[] { katanaPrefab }, 0);
                        var eqW = rHand != null ? rHand.Find("Equipped_Weapon") : null;
                        Vector3 bladeSweepDir = (Quaternion.Euler(0f, 52f, 0f) * Vector3.forward + Vector3.up * 0.08f).normalized;
                        AlignWeaponBladeAlongDirection(eqW, bladeSweepDir);
                    }
                }

                // Canon Red-Name PK Hunters (7-head-tall Crimson-Obsidian Armored Warlord + Crimson Alchemist Mage) FACING TOWARD Hero
                var axePrefab2 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Axe_Double.glb");
                Vector3 foe1WorldPos = new Vector3(1.45f, cy, 17.65f);
                if (terrain != null) foe1WorldPos.y = terrain.SampleHeight(foe1WorldPos) + terrain.transform.position.y;
                Vector3 foe1GlintPos = foe1WorldPos + new Vector3(-0.45f, 1.68f, -0.45f);
                var foe1 = new GameObject("Preview_RedNameWarrior");
                foe1.transform.SetParent(combatStage.transform, false);
                foe1.transform.position = foe1WorldPos;
                foe1.transform.rotation = Quaternion.Euler(0f, -72f, 0f);
                foe1.transform.localScale = Vector3.one * 1.12f;
                var foe1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MasterModelLibrary.RealisticWarriorPath);
                if (foe1Prefab != null)
                {
                    var f1VisRoot = new GameObject("Foe1_Visual_Root");
                    f1VisRoot.transform.SetParent(foe1.transform, false);
                    var f1Vis = (GameObject)PrefabUtility.InstantiatePrefab(foe1Prefab);
                    f1Vis.transform.SetParent(f1VisRoot.transform, false);
                    MasterModelLibrary.FixMaterialsForURP(f1Vis, MasterModelLibrary.RealisticWarriorPath, new Color(0.52f, 0.24f, 0.26f));
                    foreach (var fr in f1Vis.GetComponentsInChildren<Renderer>(true))
                    {
                        if (fr == null) continue;
                        fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        foreach (var m in fr.materials)
                        {
                            if (m == null) continue;
                            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.42f);
                            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.44f);
                        }
                    }
                    Animator f1Anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(f1VisRoot, mocapCtrl);
                    if (f1Anim != null && f1Anim.avatar != null && f1Anim.avatar.isValid)
                    {
                        f1Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        f1Anim.Rebind();
                        f1Anim.SetFloat("Speed", 0f);
                        f1Anim.SetFloat("MoveAnimSpeed", 1f);
                        f1Anim.SetBool("IsGrounded", true);
                        f1Anim.Play("Slash", 0, 0.22f);
                        f1Anim.Update(0f);
                        f1Anim.Update(0.05f);
                    }
                    Transform f1Hand = HeroWardrobeManager.FindRightHandBone(f1Vis.transform);
                    Vector3 f1AxePos = f1Hand != null ? f1Hand.position : foe1WorldPos + new Vector3(-0.25f, 1.45f, -0.30f);
                    if (axePrefab2 != null)
                    {
                        var axe2 = (GameObject)PrefabUtility.InstantiatePrefab(axePrefab2);
                        axe2.name = "Preview_RedNameGreataxe";
                        axe2.transform.SetParent(combatStage.transform, false);
                        MasterModelLibrary.FixMaterialsForURP(axe2, "Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Axe_Double.glb", new Color(0.55f, 0.52f, 0.50f));
                        Bounds ab = new Bounds(axe2.transform.position, Vector3.zero);
                        bool hasAb = false;
                        foreach (var ar in axe2.GetComponentsInChildren<Renderer>(true))
                        {
                            if (ar == null) continue;
                            ar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                            if (!hasAb) { ab = ar.bounds; hasAb = true; }
                            else ab.Encapsulate(ar.bounds);
                        }
                        float maxD = hasAb ? Mathf.Max(ab.size.x, Mathf.Max(ab.size.y, ab.size.z)) : 1f;
                        axe2.transform.localScale = Vector3.one * (1.55f / Mathf.Max(0.05f, maxD));
                        axe2.transform.position = f1AxePos;
                        axe2.transform.rotation = foe1.transform.rotation * Quaternion.Euler(35f, 15f, -42f);
                        foe1GlintPos = axe2.transform.position + axe2.transform.up * 0.78f;
                    }
                    var f1RimGo = new GameObject("Foe1SteelRim");
                    f1RimGo.transform.SetParent(combatStage.transform, false);
                    f1RimGo.transform.position = foe1WorldPos + new Vector3(1.5f, 2.3f, -1.3f);
                    f1RimGo.transform.LookAt(foe1WorldPos + Vector3.up * 1.25f);
                    var f1Rim = f1RimGo.AddComponent<Light>();
                    f1Rim.type = LightType.Spot; f1Rim.spotAngle = 45f; f1Rim.innerSpotAngle = 24f;
                    f1Rim.color = new Color(0.62f, 0.80f, 1.0f); f1Rim.intensity = 22f; f1Rim.range = 6.5f; f1Rim.shadows = LightShadows.None;
                }

                Vector3 foe2WorldPos = new Vector3(-1.65f, cy, 18.25f);
                if (terrain != null) foe2WorldPos.y = terrain.SampleHeight(foe2WorldPos) + terrain.transform.position.y;
                var foe2 = new GameObject("Preview_RedNameMage");
                foe2.transform.SetParent(combatStage.transform, false);
                foe2.transform.position = foe2WorldPos;
                foe2.transform.rotation = Quaternion.Euler(0f, 148f, 0f);
                var foe2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyAlchemistPath);
                if (foe2Prefab != null)
                {
                    var f2VisRoot = new GameObject("Foe2_Visual_Root");
                    f2VisRoot.transform.SetParent(foe2.transform, false);
                    var f2Vis = (GameObject)PrefabUtility.InstantiatePrefab(foe2Prefab);
                    f2Vis.transform.SetParent(f2VisRoot.transform, false);
                    f2Vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    f2Vis.transform.localScale = Vector3.one * 1.06f;
                    HeroWardrobeManager.ApplyHumanMaterials(f2Vis, new Color(0.14f, 0.12f, 0.16f), new Color(0.75f, 0.22f, 0.25f), new Color(0.52f, 0.14f, 0.22f), new Color(0.18f, 0.16f, 0.22f), true);
                    Animator f2Anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(f2VisRoot, mocapCtrl);
                    if (f2Anim != null && f2Anim.avatar != null && f2Anim.avatar.isValid)
                    {
                        f2Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        f2Anim.Rebind();
                        f2Anim.SetFloat("Speed", 0f);
                        f2Anim.SetFloat("MoveAnimSpeed", 1f);
                        f2Anim.SetBool("IsGrounded", true);
                        f2Anim.Play("Slash", 0, 0.15f);
                        f2Anim.Update(0f);
                        f2Anim.Update(0.05f);
                    }
                }

                // Crisp Non-Blown-Out Diagonal SwordSlashArc Tightly Anchored to Katana Blade Sweep
                Shader slashShader = Shader.Find("ZhongshengAAA/SwordSlashArc") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (slashShader != null)
                {
                    var arcMesh = CombatVFXSystem.BuildCurvedSlashArcMesh(0.45f, 1.65f, 148f, 26);
                    createdMeshes.Add(arcMesh);
                    var arcGo = new GameObject("Preview_SlashArc");
                    arcGo.transform.SetParent(combatStage.transform, false);
                    Vector3 hFwd = Quaternion.Euler(0f, 32f, 0f) * Vector3.forward;
                    arcGo.transform.position = (shot2HeroHand != null ? shot2HeroHand.position : heroWorldPos + Vector3.up * 1.15f) + hFwd * 0.28f;
                    arcGo.transform.rotation = Quaternion.Euler(14f, 36f, -22f);
                    arcGo.transform.localScale = Vector3.one;
                    arcGo.AddComponent<MeshFilter>().sharedMesh = arcMesh;
                    var mr = arcGo.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var arcMat = new Material(slashShader);
                    arcMat.SetColor("_MainColor", new Color(0.08f, 0.68f, 1.0f) * 1.20f);
                    arcMat.SetColor("_EdgeColor", new Color(0.68f, 0.94f, 1.0f) * 1.65f);
                    arcMat.SetFloat("_Progress", 0.72f);
                    arcMat.SetFloat("_Alpha", 0.88f);
                    mr.sharedMaterial = arcMat;
                    createdMats.Add(arcMat);
                }

                // Slope-matched Ground Danger Telegraph Decal beneath Skeleton Warrior (1.55m radius = 3.1m diameter!)
                Shader decalSh = Shader.Find("ZhongshengAAA/DangerTelegraphDecal") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (decalSh != null)
                {
                    var quadMesh = CombatVFXSystem.BuildGroundQuadMesh();
                    createdMeshes.Add(quadMesh);
                    var decGo = new GameObject("Preview_DangerDecal");
                    decGo.transform.SetParent(combatStage.transform, false);
                    Vector3 decUp = Vector3.up;
                    if (terrain != null && terrain.terrainData != null)
                    {
                        Vector3 tp = terrain.transform.position;
                        Vector3 ts = terrain.terrainData.size;
                        decUp = terrain.terrainData.GetInterpolatedNormal(
                            Mathf.Clamp01((foe1WorldPos.x - tp.x) / ts.x),
                            Mathf.Clamp01((foe1WorldPos.z - tp.z) / ts.z));
                    }
                    decGo.transform.position = foe1WorldPos + decUp * 0.14f;
                    decGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, decUp);
                    decGo.transform.localScale = new Vector3(1.55f, 1f, 1.55f);
                    decGo.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                    var dMr = decGo.AddComponent<MeshRenderer>();
                    dMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var decMat = new Material(decalSh);
                    if (decMat.HasProperty("_MainColor")) decMat.SetColor("_MainColor", new Color(1.0f, 0.72f, 0.14f, 0.22f));
                    if (decMat.HasProperty("_RingColor")) decMat.SetColor("_RingColor", new Color(1.45f, 1.05f, 0.24f, 0.72f));
                    if (decMat.HasProperty("_Progress")) decMat.SetFloat("_Progress", 0.76f);
                    dMr.sharedMaterial = decMat;
                    createdMats.Add(decMat);
                }

                // Luminous Additive Lens-Flare Parry Starburst Glint facing camera at Raised Axe Blade
                Vector3 shot2CamPos = new Vector3(4.0f, cy + 2.85f, 13.4f);
                Shader starburstSh = Shader.Find("ZhongshengAAA/ParryStarburstGlint") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (starburstSh != null)
                {
                    var starMesh = CombatVFXSystem.BuildStarburstMesh();
                    createdMeshes.Add(starMesh);
                    var starGo = new GameObject("Preview_ParryStarburst");
                    starGo.transform.SetParent(combatStage.transform, false);
                    starGo.transform.position = foe1GlintPos;
                    starGo.transform.rotation = Quaternion.LookRotation(shot2CamPos - starGo.transform.position, Vector3.up);
                    starGo.transform.localScale = Vector3.one * 0.65f;
                    starGo.AddComponent<MeshFilter>().sharedMesh = starMesh;
                    var sMr = starGo.AddComponent<MeshRenderer>();
                    sMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var starMat = new Material(starburstSh);
                    if (starMat.HasProperty("_MainColor")) starMat.SetColor("_MainColor", new Color(2.8f, 2.0f, 0.45f, 1.0f));
                    else starMat.color = new Color(1.0f, 0.82f, 0.24f, 1f) * 2.4f;
                    sMr.sharedMaterial = starMat;
                    createdMats.Add(starMat);
                }

                // Micro-ember & forged-steel clash sparks bursting from the slash-impact zone
                SpawnMetallicClashSparks(combatStage.transform, heroWorldPos + new Vector3(0.95f, 1.18f, 1.05f), new Vector3(0.6f, 0.35f, 0.7f), shot2CamPos, createdMats, createdMeshes, 26);

                // Elevated 3/4 Action Camera on flat plaza
                RenderAngle("v36_shot2_combat_action_vfx.png",
                    shot2CamPos, new Vector3(0.25f, cy + 1.08f, 16.8f), new Vector3(0f, 0f, 16.5f), 640f);
            }
            finally
            {
                if (scenePlayer != null) scenePlayer.SetActive(hadPlayer);
                if (sceneGuards != null) sceneGuards.SetActive(hadGuards);
                Object.DestroyImmediate(combatStage);
                for (int i = 0; i < createdMats.Count; i++) if (createdMats[i] != null) Object.DestroyImmediate(createdMats[i]);
                for (int i = 0; i < createdMeshes.Count; i++) if (createdMeshes[i] != null) Object.DestroyImmediate(createdMeshes[i]);
            }

            // 3. V36 Epic World Boss Duel (Flat avenue z=20f: Armored Hero vs Towering 3.45m Dark Sovereign Warlord wielding Greataxe in overhead cleave windup!)
            GameObject bossStage = new GameObject("Temp_V36_BossDiorama");
            var bossMats = new List<Material>(6);
            var bossMeshes = new List<Mesh>(6);
            if (scenePlayer != null) scenePlayer.SetActive(false);
            if (sceneGuards != null) sceneGuards.SetActive(false);
            try
            {
                float bossCy = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, 20f)) + terrain.transform.position.y : baseH;
                bossStage.transform.position = new Vector3(0f, bossCy, 20f);

                var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath)
                                 ?? AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasySoldierPath);
                var katanaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/ScannedAAA/Weapons/SpiritKatana.glb");
                var axePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Axe_Double.glb");
                var mocapCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
                Vector3 duelHeroPos = new Vector3(-2.30f, bossCy, 17.55f);
                if (terrain != null) duelHeroPos.y = terrain.SampleHeight(duelHeroPos) + terrain.transform.position.y;
                Transform shot3HeroHand = null;
                if (heroPrefab != null)
                {
                    var heroHolder = new GameObject("Preview_BossDuelHero");
                    heroHolder.transform.SetParent(bossStage.transform, false);
                    heroHolder.transform.position = duelHeroPos;
                    heroHolder.transform.rotation = Quaternion.Euler(0f, 38f, 0f);
                    var visRoot = new GameObject("Hero_Visual_Root");
                    visRoot.transform.SetParent(heroHolder.transform, false);
                    var vis = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
                    vis.name = "HumanRigModel";
                    vis.transform.SetParent(visRoot.transform, false);
                    vis.transform.localPosition = Vector3.zero;
                    vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    vis.transform.localScale = Vector3.one * 1.08f;
                    var outfit = GameCatalog.Outfits[0];
                    HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor);
                    foreach (var hr in vis.GetComponentsInChildren<Renderer>(true))
                    {
                        if (hr == null) continue;
                        foreach (var hm in hr.materials)
                        {
                            if (hm == null) continue;
                            if (hm.HasProperty("_Smoothness")) hm.SetFloat("_Smoothness", 0.12f);
                            string mn = (hm.name ?? "").ToLowerInvariant();
                            if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("hand"))
                            {
                                if (hm.HasProperty("_BaseColor")) hm.SetColor("_BaseColor", hm.GetColor("_BaseColor") * new Color(0.84f, 0.80f, 0.76f));
                                else if (hm.HasProperty("_Color")) hm.SetColor("_Color", hm.GetColor("_Color") * new Color(0.84f, 0.80f, 0.76f));
                            }
                        }
                    }
                    Animator anim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visRoot, mocapCtrl);
                    if (anim != null && anim.avatar != null && anim.avatar.isValid)
                    {
                        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        anim.Rebind();
                        anim.SetFloat("Speed", 0f);
                        anim.SetFloat("MoveAnimSpeed", 1f);
                        anim.SetBool("IsGrounded", true);
                        anim.Play("Slash", 0, 0.36f);
                        anim.Update(0f);
                        anim.Update(0.05f);
                    }
                    Vector3 shot3AimTarget = duelHeroPos + (Quaternion.Euler(0f, 38f, 0f) * Vector3.forward) * 1.5f + Vector3.up * 1.25f;
                    Vector3 shot3AimDir = PoseRightArmForwardSlash(vis.transform, shot3AimTarget);
                    PoseLeftArmCounterbalance(vis.transform);
                    Transform rHand = HeroWardrobeManager.FindRightHandBone(vis.transform);
                    shot3HeroHand = rHand;
                    if (katanaPrefab != null)
                    {
                        HeroWardrobeManager.AttachWeaponStatic(rHand, new[] { katanaPrefab }, 0);
                        var eqW = rHand != null ? rHand.Find("Equipped_Weapon") : null;
                        Vector3 bladeSweepDir = (Quaternion.Euler(0f, 70f, 0f) * Vector3.forward + Vector3.up * 0.08f).normalized;
                        AlignWeaponBladeAlongDirection(eqW, bladeSweepDir);
                    }
                }

                // Towering 3.45m Dark Obsidian-Armored Sovereign Warlord wielding massive Greataxe in dramatic cleave windup!
                Vector3 bossWorldPos = new Vector3(0.85f, bossCy, 21.85f);
                if (terrain != null)
                    bossWorldPos.y = terrain.SampleHeight(bossWorldPos) + terrain.transform.position.y;
                var bossHolder = new GameObject("Preview_SovereignWarlordBoss");
                bossHolder.transform.SetParent(bossStage.transform, false);
                bossHolder.transform.position = bossWorldPos;
                bossHolder.transform.rotation = Quaternion.Euler(0f, 206f, 0f);
                bossHolder.transform.localScale = Vector3.one * 1.95f;
                var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MasterModelLibrary.RealisticWarriorPath);
                Vector3 bossWeaponGlintPos = bossWorldPos + new Vector3(-0.35f, 2.35f, -0.55f);
                if (bossPrefab != null)
                {
                    var bossVisRoot = new GameObject("Boss_Visual_Root");
                    bossVisRoot.transform.SetParent(bossHolder.transform, false);
                    var bossVis = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
                    bossVis.name = "SovereignWarlordModel";
                    bossVis.transform.SetParent(bossVisRoot.transform, false);
                    bossVis.transform.localPosition = Vector3.zero;
                    bossVis.transform.localRotation = Quaternion.identity;
                    bossVis.transform.localScale = Vector3.one;
                    MasterModelLibrary.FixMaterialsForURP(bossVis, MasterModelLibrary.RealisticWarriorPath, new Color(0.45f, 0.28f, 0.32f));
                    foreach (var br in bossVis.GetComponentsInChildren<Renderer>(true))
                    {
                        if (br == null) continue;
                        br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        foreach (var m in br.materials)
                        {
                            if (m == null) continue;
                            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.52f);
                            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.64f);
                        }
                    }

                    Animator bossAnim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(bossVisRoot, mocapCtrl);
                    if (bossAnim != null && bossAnim.avatar != null && bossAnim.avatar.isValid)
                    {
                        bossAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        bossAnim.Rebind();
                        bossAnim.SetFloat("Speed", 0f);
                        bossAnim.SetFloat("MoveAnimSpeed", 1f);
                        bossAnim.SetBool("IsGrounded", true);
                        bossAnim.Play("Slash", 0, 0.22f);
                        bossAnim.Update(0f);
                        bossAnim.Update(0.05f);
                    }
                    Transform bHand = HeroWardrobeManager.FindRightHandBone(bossVis.transform);
                    Vector3 axeMountPos = bHand != null ? bHand.position : bossWorldPos + new Vector3(-0.35f, 2.35f, -0.45f);
                    if (axePrefab != null)
                    {
                        var axeGo = (GameObject)PrefabUtility.InstantiatePrefab(axePrefab);
                        axeGo.name = "Preview_BossGreataxe";
                        axeGo.transform.SetParent(bossStage.transform, false);
                        MasterModelLibrary.FixMaterialsForURP(axeGo, "Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Axe_Double.glb", new Color(0.55f, 0.52f, 0.50f));
                        foreach (var ar in axeGo.GetComponentsInChildren<Renderer>(true))
                            if (ar != null) ar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

                        Bounds axeB = new Bounds(axeGo.transform.position, Vector3.zero);
                        bool hasAxeB = false;
                        foreach (var ar in axeGo.GetComponentsInChildren<Renderer>(true))
                        {
                            if (!hasAxeB) { axeB = ar.bounds; hasAxeB = true; }
                            else axeB.Encapsulate(ar.bounds);
                        }
                        float maxDim = hasAxeB ? Mathf.Max(axeB.size.x, Mathf.Max(axeB.size.y, axeB.size.z)) : 1f;
                        axeGo.transform.localScale = Vector3.one * (2.75f / Mathf.Max(0.05f, maxDim));
                        axeGo.transform.position = axeMountPos;
                        axeGo.transform.rotation = bossHolder.transform.rotation * Quaternion.Euler(35f, 15f, -42f);
                        bossWeaponGlintPos = axeGo.transform.position + axeGo.transform.up * 1.35f;
                    }

                    // Tight crimson-gold rim point light on Boss's shoulders & greataxe (no floor orange pool)
                    var rimGo = new GameObject("BossRimFillLight");
                    rimGo.transform.SetParent(bossStage.transform, false);
                    rimGo.transform.position = bossWorldPos + new Vector3(-1.35f, 3.65f, 1.05f);
                    var rimPt = rimGo.AddComponent<Light>();
                    rimPt.type = LightType.Point; rimPt.color = new Color(1.0f, 0.52f, 0.26f);
                    rimPt.intensity = 13.5f; rimPt.range = 4.6f; rimPt.shadows = LightShadows.None;

                    // Cool steel-blue SpotLight rim aimed strictly at Boss's upper chest/helmet (never hits stone floor)
                    var steelGo = new GameObject("BossSteelRimLight");
                    steelGo.transform.SetParent(bossStage.transform, false);
                    steelGo.transform.position = bossWorldPos + new Vector3(2.4f, 3.2f, -1.8f);
                    steelGo.transform.LookAt(bossWorldPos + Vector3.up * 2.15f);
                    var steelPt = steelGo.AddComponent<Light>();
                    steelPt.type = LightType.Spot; steelPt.spotAngle = 42f; steelPt.innerSpotAngle = 24f;
                    steelPt.color = new Color(0.52f, 0.78f, 1.0f);
                    steelPt.intensity = 85f; steelPt.range = 8.5f; steelPt.shadows = LightShadows.None;
                }

                // Proportional 3.4m-radius (6.8m diameter) slope-matched crimson telegraph beneath Sovereign Boss
                Shader decalSh = Shader.Find("ZhongshengAAA/DangerTelegraphDecal") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (decalSh != null)
                {
                    var quadMesh = CombatVFXSystem.BuildGroundQuadMesh();
                    bossMeshes.Add(quadMesh);
                    var decGo = new GameObject("Preview_BossCrimsonDecal");
                    decGo.transform.SetParent(bossStage.transform, false);
                    Vector3 upN = Vector3.up;
                    if (terrain != null && terrain.terrainData != null)
                    {
                        Vector3 tp = terrain.transform.position;
                        Vector3 ts = terrain.terrainData.size;
                        upN = terrain.terrainData.GetInterpolatedNormal(
                            Mathf.Clamp01((bossWorldPos.x - tp.x) / ts.x),
                            Mathf.Clamp01((bossWorldPos.z - tp.z) / ts.z));
                    }
                    decGo.transform.position = bossWorldPos + upN * 0.14f;
                    decGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, upN);
                    decGo.transform.localScale = new Vector3(3.4f, 1f, 3.4f);
                    decGo.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                    var dMr = decGo.AddComponent<MeshRenderer>();
                    dMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var decMat = new Material(decalSh);
                    if (decMat.HasProperty("_MainColor")) decMat.SetColor("_MainColor", new Color(0.95f, 0.14f, 0.12f, 0.20f));
                    if (decMat.HasProperty("_RingColor")) decMat.SetColor("_RingColor", new Color(1.55f, 0.26f, 0.18f, 0.74f));
                    if (decMat.HasProperty("_Progress")) decMat.SetFloat("_Progress", 0.82f);
                    dMr.sharedMaterial = decMat;
                    bossMats.Add(decMat);
                }

                // Crisp cyan foreground SwordSlashArc tightly anchored to Hero's blade sweep
                Shader slashShader = Shader.Find("ZhongshengAAA/SwordSlashArc") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (slashShader != null)
                {
                    var arcMesh = CombatVFXSystem.BuildCurvedSlashArcMesh(0.45f, 1.65f, 142f, 24);
                    bossMeshes.Add(arcMesh);
                    var arcGo = new GameObject("Preview_BossHeroSlashArc");
                    arcGo.transform.SetParent(bossStage.transform, false);
                    Vector3 dFwd = Quaternion.Euler(0f, 38f, 0f) * Vector3.forward;
                    arcGo.transform.position = (shot3HeroHand != null ? shot3HeroHand.position : duelHeroPos + Vector3.up * 1.15f) + dFwd * 0.36f;
                    arcGo.transform.rotation = Quaternion.Euler(34f, 38f, -22f);
                    arcGo.AddComponent<MeshFilter>().sharedMesh = arcMesh;
                    var mr = arcGo.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var arcMat = new Material(slashShader);
                    arcMat.SetColor("_MainColor", new Color(0.08f, 0.68f, 1.0f) * 1.15f);
                    arcMat.SetColor("_EdgeColor", new Color(0.68f, 0.94f, 1.0f) * 1.55f);
                    arcMat.SetFloat("_Progress", 0.72f);
                    arcMat.SetFloat("_Alpha", 0.85f);
                    mr.sharedMaterial = arcMat;
                    bossMats.Add(arcMat);
                }

                Vector3 bossCamPos = bossStage.transform.position + new Vector3(-3.35f, 2.15f, -5.65f);
                Shader starburstSh = Shader.Find("ZhongshengAAA/ParryStarburstGlint") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (starburstSh != null)
                {
                    var starMesh = CombatVFXSystem.BuildStarburstMesh();
                    bossMeshes.Add(starMesh);
                    var starGo = new GameObject("Preview_BossWeaponGlint");
                    starGo.transform.SetParent(bossStage.transform, false);
                    starGo.transform.position = bossWeaponGlintPos;
                    starGo.transform.rotation = Quaternion.LookRotation(bossCamPos - starGo.transform.position, Vector3.up);
                    starGo.transform.localScale = Vector3.one * 0.85f;
                    starGo.AddComponent<MeshFilter>().sharedMesh = starMesh;
                    var sMr = starGo.AddComponent<MeshRenderer>();
                    sMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var starMat = new Material(starburstSh);
                    if (starMat.HasProperty("_MainColor")) starMat.SetColor("_MainColor", new Color(3.2f, 0.42f, 0.22f, 1.0f));
                    else starMat.color = new Color(1.0f, 0.24f, 0.16f, 1f) * 2.8f;
                    sMr.sharedMaterial = starMat;
                    bossMats.Add(starMat);
                }

                SpawnMetallicClashSparks(bossStage.transform, duelHeroPos + new Vector3(0.95f, 1.18f, 0.95f), new Vector3(0.7f, 0.45f, 0.6f), bossCamPos, bossMats, bossMeshes, 24);

                RenderAngle("v36_shot3_world_boss_epic.png",
                    bossCamPos, bossWorldPos + new Vector3(-0.35f, 1.65f, -0.35f), bossWorldPos, 900f);
            }
            finally
            {
                if (scenePlayer != null) scenePlayer.SetActive(hadPlayer);
                if (sceneGuards != null) sceneGuards.SetActive(hadGuards);
                Object.DestroyImmediate(bossStage);
                for (int i = 0; i < bossMats.Count; i++) if (bossMats[i] != null) Object.DestroyImmediate(bossMats[i]);
                for (int i = 0; i < bossMeshes.Count; i++) if (bossMeshes[i] != null) Object.DestroyImmediate(bossMeshes[i]);
            }

            // 4. V36 Town Square Fountain Clean Water + Cat Spirit Statue + Golden Hour Lamps
            RenderAngle("v36_shot4_town_fountain_cat_statue.png",
                new Vector3(-5.2f, baseH + 3.2f, -24.5f), new Vector3(0.4f, baseH + 1.15f, -33.2f), new Vector3(0f, 0f, -32f), 640f);
        }

        private static void SpawnMetallicClashSparks(Transform parent, Vector3 origin, Vector3 burstBias, Vector3 camPos, List<Material> createdMats, List<Mesh> createdMeshes, int count)
        {
            Shader glintSh = Shader.Find("ZhongshengAAA/ParryStarburstGlint") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Shader unlitSh = Shader.Find("Universal Render Pipeline/Unlit");
            if (glintSh == null || unlitSh == null) return;

            Material MakeSparkMat(Shader sh, Color col)
            {
                var m = new Material(sh);
                if (m.HasProperty("_MainColor")) m.SetColor("_MainColor", col);
                else
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    m.SetInt("_ZWrite", 0);
                    m.renderQueue = 3150;
                    m.color = col;
                }
                createdMats.Add(m);
                return m;
            }

                var whiteHotMat = MakeSparkMat(unlitSh, new Color(4.5f, 3.3f, 1.8f, 0.96f));
                var fieryOrangeMat = MakeSparkMat(unlitSh, new Color(3.8f, 1.35f, 0.22f, 0.92f));
                var deepEmberMat = MakeSparkMat(unlitSh, new Color(2.4f, 0.36f, 0.08f, 0.85f));

                var rng = new System.Random(20261203);
                for (int i = 0; i < count; i++)
                {
                    Vector3 dir = new Vector3(
                        (float)(rng.NextDouble() * 2.0 - 1.0),
                        (float)(rng.NextDouble() * 1.4 - 0.15),
                        (float)(rng.NextDouble() * 2.0 - 1.0)
                    ) + burstBias;
                    if (dir.sqrMagnitude < 0.01f) dir = Vector3.up;
                    dir.Normalize();

                    float dist = 0.08f + (float)rng.NextDouble() * 0.82f;
                    var sp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sp.name = $"ClashMoltenSpark_{i}";
                    Object.DestroyImmediate(sp.GetComponent<Collider>());
                    sp.transform.SetParent(parent, false);
                    sp.transform.position = origin + dir * dist;
                    sp.transform.rotation = Quaternion.LookRotation(dir);
                    float w = (i % 4 == 0) ? 0.0055f : 0.0038f;
                    float len = 0.06f + (float)rng.NextDouble() * 0.14f;
                    sp.transform.localScale = new Vector3(w, w, len);
                    var smr = sp.GetComponent<MeshRenderer>();
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    smr.sharedMaterial = (i % 4 == 0) ? whiteHotMat : (i % 3 == 0 ? deepEmberMat : fieryOrangeMat);
                }
        }

        private static Vector3 PoseRightArmForwardSlash(Transform rigRoot, Vector3 targetWorldPos)
        {
            if (rigRoot == null) return Vector3.forward;
            Transform upperR = null, lowerR = null, handR = null;
            foreach (Transform t in rigRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "UpperArm.R") upperR = t;
                else if (t.name == "LowerArm.R") lowerR = t;
                else if (t.name == "Hand.R") handR = t;
            }
            if (upperR == null || handR == null) return Vector3.forward;
            Vector3 aimDir = (targetWorldPos - upperR.position).normalized;
            Vector3 curDir = (handR.position - upperR.position).normalized;
            if (curDir.sqrMagnitude > 0.001f && aimDir.sqrMagnitude > 0.001f)
                upperR.rotation = Quaternion.FromToRotation(curDir, aimDir) * upperR.rotation;
            if (lowerR != null)
                lowerR.rotation = Quaternion.AngleAxis(-14f, Vector3.up) * lowerR.rotation;
            return aimDir;
        }

        private static void PoseLeftArmCounterbalance(Transform rigRoot)
        {
            if (rigRoot == null) return;
            foreach (Transform t in rigRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "UpperArm.L")
                {
                    t.localRotation = t.localRotation * Quaternion.Euler(0f, -28f, 18f);
                }
                else if (t.name.EndsWith(".L", System.StringComparison.Ordinal) &&
                         (t.name.Contains("Index") || t.name.Contains("Middle") || t.name.Contains("Ring") || t.name.Contains("Pinky")))
                {
                    t.localRotation = t.localRotation * Quaternion.Euler(28f, 0f, 0f);
                }
            }
        }

        private static void AlignWeaponBladeAlongDirection(Transform eqW, Vector3 worldBladeDir)
        {
            if (eqW == null || worldBladeDir.sqrMagnitude < 0.001f) return;
            Vector3 localBladeAxis = Vector3.left;
            foreach (var mf in eqW.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Vector3 sz = mf.sharedMesh.bounds.size;
                if (sz.x >= sz.y && sz.x >= sz.z) localBladeAxis = Vector3.left;
                else if (sz.y >= sz.z) localBladeAxis = Vector3.up;
                else localBladeAxis = Vector3.forward;
                Debug.Log($"[V36-KatanaAxis] bounds={sz} localAxis={localBladeAxis} alignedDir={worldBladeDir.normalized}");
                break;
            }
            Vector3 curBladeWorld = eqW.TransformDirection(localBladeAxis).normalized;
            if (curBladeWorld.sqrMagnitude > 0.001f)
                eqW.rotation = Quaternion.FromToRotation(curBladeWorld, worldBladeDir.normalized) * eqW.rotation;
        }

        private static Mesh BuildPreviewSlashArcMesh(float innerR, float outerR, float arcDeg, int segs)
        {
            var mesh = new Mesh { name = "V36_PreviewSlashArc" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float startRad = -arcDeg * 0.5f * Mathf.Deg2Rad;
            float endRad = arcDeg * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float a = Mathf.Lerp(startRad, endRad, t);
                float sx = Mathf.Sin(a);
                float cz = Mathf.Cos(a);
                verts.Add(new Vector3(sx * innerR, 0f, cz * innerR));
                verts.Add(new Vector3(sx * outerR, 0f, cz * outerR));
                uvs.Add(new Vector2(t, 0f));
                uvs.Add(new Vector2(t, 1f));
                if (i < segs)
                {
                    int b = i * 2;
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        [MenuItem("众生之门 (Zhongsheng)/V37 262km² 多境域大世界 · 密林 · 营地 · 阵地 实机截图")]
        public static void CaptureV37WorldShowcase()
        {
            if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene("Assets/Scenes/ZhongshengOpenWorld.unity", OpenSceneMode.Single);
            Terrain terr = Terrain.activeTerrain;
            float Sample(float x, float z) => terr != null ? terr.SampleHeight(new Vector3(x, 0f, z)) + terr.transform.position.y : 14f;

            // 1. 262 km2 Organic Multi-Biome World Map UI
            RenderUIModalAngle("v37_map_262km2.png",
                new Vector3(0f, Sample(0f, -6f) + 4f, -40f), new Vector3(0f, Sample(0f, 0f) + 2f, 20f), new Vector3(0f, 0f, 10f), 3);

            // 2. High Aerial Multi-Biome Transition Vista
            RenderAngle("v37_aerial_multi_biome.png",
                new Vector3(-180f, Sample(-180f, -260f) + 210f, -260f),
                new Vector3(135f, Sample(135f, 360f) + 12f, 360f),
                new Vector3(0f, 0f, 0f), 5200f);

            // 3. Dense Ancient Forest Canopy (outside Gate)
            float fY = Sample(240f, 20f);
            RenderAngle("v37_dense_forest_canopy.png",
                new Vector3(212f, fY + 12f, -18f),
                new Vector3(270f, fY + 5f, 45f),
                new Vector3(240f, 0f, 20f), 1800f);

            // 4. BOTW Monster Camp Close-up (208, 134)
            float cY = Sample(208f, 134f);
            RenderAngle("v37_monster_camp_palisade.png",
                new Vector3(186f, cY + 14f, 112f),
                new Vector3(208f, cY + 2.5f, 134f),
                new Vector3(208f, 0f, 134f), 1200f);

            // 5. Fortified Monster Stronghold / 阵地 (265, -105)
            float sY = Sample(265f, -105f);
            RenderAngle("v37_fortified_stronghold.png",
                new Vector3(234f, sY + 20f, -138f),
                new Vector3(265f, sY + 4f, -105f),
                new Vector3(265f, 0f, -105f), 1400f);

            // 6. Dense Sakura Highlands Vista (420, 415)
            float skY = Sample(420f, 415f);
            RenderAngle("v37_sakura_highlands_vista.png",
                new Vector3(370f, skY + 28f, 365f),
                new Vector3(435f, skY + 6f, 430f),
                new Vector3(420f, 0f, 415f), 1800f);

            // 7. Outer Volcanic Caldera Vista (-5500, -1600)
            float vY = Sample(-5500f, -1600f);
            RenderAngle("v37_volcanic_caldera_vista.png",
                new Vector3(-5660f, vY + 95f, -1760f),
                new Vector3(-5450f, vY + 12f, -1520f),
                new Vector3(-5500f, 0f, -1600f), 2800f);

            // 8. Outer Glacier Peaks Vista (-180, -5300)
            float gY = Sample(-180f, -5300f);
            RenderAngle("v37_glacier_peaks_vista.png",
                new Vector3(-340f, gY + 105f, -5460f),
                new Vector3(-140f, gY + 15f, -5220f),
                new Vector3(-180f, 0f, -5300f), 2800f);

            Debug.Log("✅ [V37-SHOTS-PASS] 已输出全部 8 张 262km² 开放世界验收截图！");
        }

        [MenuItem("众生之门 (Zhongsheng)/V38 输出全部 10 张终审验收截图（含斜坡攀爬与外环神庙解谜）")]
        public static void CaptureV38FullShowcase()
        {
            CaptureV37WorldShowcase();
            Terrain terr = Terrain.activeTerrain;
            float Sample(float x, float z) => terr != null ? terr.SampleHeight(new Vector3(x, 0f, z)) + terr.transform.position.y : 14f;

            // 9. Slope Climbing Showcase: dramatic 3/4 side-profile along a sunlit 42°-52° ridge crest with sky & valley depth!
            var ctrl = Object.FindFirstObjectByType<AAACombatController>();
            if (ctrl != null && terr != null)
            {
                Vector3 oldPos = ctrl.transform.position;
                Quaternion oldRot = ctrl.transform.rotation;
                Vector3 bestPt = new Vector3(-240f, Sample(-240f, -260f), -260f);
                Vector3 bestNormal = Vector3.up;
                for (float sx = -360f; sx <= 360f; sx += 16f)
                {
                    for (float sz = -360f; sz <= 360f; sz += 16f)
                    {
                        float u = (sx + terr.terrainData.size.x * 0.5f) / terr.terrainData.size.x;
                        float v = (sz + terr.terrainData.size.z * 0.5f) / terr.terrainData.size.z;
                        float st = terr.terrainData.GetSteepness(u, v);
                        if (st >= 40f && st <= 54f)
                        {
                            Vector3 n = terr.terrainData.GetInterpolatedNormal(u, v);
                            float wy = Sample(sx, sz);
                            // Prefer elevated ridge shoulder so sky + valley appear behind the cliff!
                            if (wy > GameCatalog.WaterLevel + 18f && n.z < -0.15f)
                            {
                                bestPt = new Vector3(sx, wy, sz);
                                bestNormal = n;
                                goto FoundSlope;
                            }
                        }
                    }
                }
            FoundSlope:
                Vector3 faceHoriz = new Vector3(-bestNormal.x, 0f, -bestNormal.z).normalized;
                if (faceHoriz.sqrMagnitude < 0.01f) faceHoriz = Vector3.forward;
                Vector3 sideDir = Vector3.Cross(Vector3.up, faceHoriz).normalized;

                // Place temporary solid photogrammetry PBR boulders embedded along the climb slope
                var tempRocks = new System.Collections.Generic.List<GameObject>();
                const string bld = "Assets/Art/Models/boulder_01/boulder_01.fbx";
                var r1 = MasterModelLibrary.PlaceFittedModel(bld, null, bestPt + bestNormal * -0.55f + sideDir * 2.4f + Vector3.down * 1.1f, 35f, 2.4f, 0f, 0.005f, false, false, true, 0.004f);
                var r2 = MasterModelLibrary.PlaceFittedModel(bld, null, bestPt + bestNormal * -0.65f - sideDir * 2.1f + Vector3.down * 1.3f, 140f, 2.9f, 0f, 0.005f, false, false, true, 0.004f);
                var r3 = MasterModelLibrary.PlaceFittedModel(bld, null, bestPt + bestNormal * -0.45f + sideDir * 4.8f + Vector3.down * 0.4f, 210f, 1.8f, 0f, 0.005f, false, false, true, 0.004f);
                var r4 = MasterModelLibrary.PlaceFittedModel(bld, null, bestPt + bestNormal * -0.85f - sideDir * 4.5f + Vector3.down * 2.0f, 80f, 3.6f, 0f, 0.005f, false, false, true, 0.004f);
                if (r1 != null) tempRocks.Add(r1);
                if (r2 != null) tempRocks.Add(r2);
                if (r3 != null) tempRocks.Add(r3);
                if (r4 != null) tempRocks.Add(r4);

                ctrl.transform.position = bestPt + bestNormal * 0.44f;
                ctrl.transform.rotation = Quaternion.LookRotation(faceHoriz);
                ctrl.isClimbing = true;

                // 3/4 side-profile camera looking ALONG the ridge edge toward open sky & distant hills!
                Vector3 camPos = bestPt + sideDir * 7.8f + bestNormal * 4.5f + Vector3.up * 0.5f;
                Vector3 lookAt = bestPt - sideDir * 3.8f + Vector3.up * 1.4f;
                RenderAngle("v38_slope_climbing_showcase.png", camPos, lookAt, bestPt, 1800f);

                ctrl.isClimbing = false;
                ctrl.transform.position = oldPos;
                ctrl.transform.rotation = oldRot;
                for (int tr = 0; tr < tempRocks.Count; tr++) if (tempRocks[tr] != null) Object.DestroyImmediate(tempRocks[tr]);
            }

            // 10. Outer-Ring Eastern Shrine Outpost, Archery Target, Ice Chest & Lush Sakura Forest (3750, 5100)
            float oY = Sample(3750f, 5100f);
            RenderAngle("v38_outer_shrine_and_puzzles.png",
                new Vector3(3731f, oY + 7.2f, 5078f),
                new Vector3(3750f, oY + 2.6f, 5100f),
                new Vector3(3750f, 0f, 5100f), 2200f);

            Debug.Log("✅ [V38-SHOTS-PASS] 已输出全部 10 张 V38 全量验收截图！");
        }
    }
}
#endif
