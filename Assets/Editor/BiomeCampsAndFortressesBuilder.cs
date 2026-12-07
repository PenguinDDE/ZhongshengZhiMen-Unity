#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V37 Round-2 旷野之息风格怪物营地 (48座) 与怪物阵地要塞 (12座) 生成器：
    /// - 100% 使用 MasterModelLibrary 真实 PBR 模型（RTS 哨塔/城墙/门楼、ModularBuildings 战旗、PolyHaven 铁箍炸药桶、Survival 篝火/铁锅/帐篷），彻底零白模方块！
    /// - 全部 132 个炸药桶均挂载 ExplosiveBarrel 组件，可被火箭/爆弹箭/雷箭/近战引爆并连环引燃！
    /// - 全部营地篝火均挂载 SpiritBrazier + CookingPotStation，可点燃/熄灭/烹饪/雪原取暖！
    /// - 哨塔顶部配置远程人类守卫，且自动清理营地/阵地半径 16m~25m 内的重叠树木，杜绝穿墙穿塔！
    /// </summary>
    public static class BiomeCampsAndFortressesBuilder
    {
        private const string BarrelPbrPath      = MasterModelLibrary.PolyHaven + "/wine_barrel_01/wine_barrel_01_1k.fbx";
        private const string CampTowerPath      = MasterModelLibrary.RTS + "/WatchTower_FirstAge_Level3.glb";
        private const string FortTowerPath      = MasterModelLibrary.RTS + "/WatchTower_SecondAge_Level3.glb";
        private const string WallPbrPath        = MasterModelLibrary.RTS + "/Wall_SecondAge.glb";
        private const string GatePbrPath        = MasterModelLibrary.RTS + "/WallTowers_Door_SecondAge.glb";
        private const string BrickWallPath      = MasterModelLibrary.Modular + "/WallBricks.glb";
        private const string BannerPbrPath      = MasterModelLibrary.Modular + "/Banner.glb";
        private const string BonfirePbrPath     = MasterModelLibrary.Survival + "/Bonfire_Fire.glb";
        private const string PotPbrPath         = MasterModelLibrary.Survival + "/Pot.glb";
        private const string TentPbrPath        = MasterModelLibrary.Survival + "/Tent.glb";
        private const string TorchPbrPath       = MasterModelLibrary.Survival + "/WoodenTorch_Fire.glb";

        public static void BuildCampsAndStrongholds(Terrain terrain)
        {
            if (terrain == null) return;

            var malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.AnimeLuochenPath);
            var femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyFemaleAdvPath);
            var chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/treasure_chest/treasure_chest.fbx");
            var weapons = new GameObject[ZhongshengWorldBuilder.WeaponPaths.Length];
            for (int i = 0; i < weapons.Length; i++)
                weapons[i] = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.WeaponPaths[i]);

            var existingTrees = Object.FindObjectsByType<ChoppableTreeNode>(FindObjectsSortMode.None);

            var root = new GameObject("World_V37_MonsterCampsAndStrongholds");
            var campCoords = new List<(float x, float z, int lv, string label)>
            {
                // 4 high-visibility starter-horizon camps (140m..380m from Gate!)
                (  208f,  134f, 2, "东林前哨营地"),
                ( -155f,  110f, 3, "赤砂西哨营地"),
                (  195f, -165f, 3, "风鸣谷口营地"),
                ( -185f, -195f, 4, "霜岭北坡营地"),
            };

            // 44 distributed camps across the 16,200m x 16,200m (262.44 km2) multi-biome continent
            Random.InitState(372026);
            int attempts = 0;
            while (campCoords.Count < 48 && attempts < 800)
            {
                attempts++;
                float wx = Random.Range(-7100f, 7100f);
                float wz = Random.Range(-7100f, 7100f);
                if (new Vector2(wx, wz).magnitude < 450f) continue;

                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                if (wy < GameCatalog.WaterLevel + 3.0f || wy > 230f) continue;

                float u = (wx + terrain.terrainData.size.x * 0.5f) / terrain.terrainData.size.x;
                float v = (wz + terrain.terrainData.size.z * 0.5f) / terrain.terrainData.size.z;
                if (terrain.terrainData.GetSteepness(u, v) > 18f) continue;

                bool tooClose = false;
                for (int i = 0; i < campCoords.Count; i++)
                {
                    if (Vector2.Distance(new Vector2(wx, wz), new Vector2(campCoords[i].x, campCoords[i].z)) < 580f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                BiomeId b = GameCatalog.GetBiome(new Vector3(wx, wy, wz));
                string bName = GameCatalog.GetBiomeName(b).Split('·')[0].Trim();
                int lv = Mathf.Clamp(3 + Mathf.RoundToInt(new Vector2(wx, wz).magnitude / 950f), 3, 18);
                campCoords.Add((wx, wz, lv, $"{bName}掠夺营地"));
            }

            for (int i = 0; i < campCoords.Count; i++)
            {
                var c = campCoords[i];
                ClearOverlappingTrees(existingTrees, c.x, c.z, 17f);
                BuildSingleMonsterCamp(root.transform, terrain, chestPrefab, malePrefab, femalePrefab, weapons,
                    $"v37_camp_{i}", c.label, c.x, c.z, c.lv, i);
            }

            // 12 Fortified Monster Strongholds (怪物阵地 / 要塞)
            var strongholds = new (float x, float z, int lv, string name)[]
            {
                (  265f, -105f,  5, "东境前线 · 黑棘怪物阵地"),
                ( -420f,  340f,  7, "黑曜石门 · 熔岩前哨阵地"),
                (  950f,  850f,  9, "落樱外域 · 绯林盗匪要塞"),
                (-1120f, -880f, 10, "霜雪西关 · 凛冬堡垒阵地"),
                ( 1750f, -240f, 12, "东境龙脊 · 断刃军寨阵地"),
                (-1720f,  160f, 12, "西境焚天 · 巨像战垒阵地"),
                ( -120f,-1680f, 14, "南境冰冠 · 极寒要塞阵地"),
                ( 1420f,-1520f, 13, "风鸣大峡 · 悬崖炮台阵地"),
                ( 5420f, 1560f, 16, "东极青岚 · 万剑霸主阵地"),
                (-5440f,-1560f, 16, "西极赤渊 · 焚星魔军阵地"),
                ( -220f,-5260f, 18, "南极永冻 · 冰渊重兵阵地"),
                (-3560f, 5040f, 15, "北境密林 · 古树王庭阵地")
            };

            for (int i = 0; i < strongholds.Length; i++)
            {
                var s = strongholds[i];
                ClearOverlappingTrees(existingTrees, s.x, s.z, 26f);
                BuildStrongholdFortress(root.transform, terrain, chestPrefab, malePrefab, femalePrefab, weapons,
                    $"v37_stronghold_{i}", s.name, s.x, s.z, s.lv, i);
            }
        }

        private static void ClearOverlappingTrees(ChoppableTreeNode[] trees, float cx, float cz, float radius)
        {
            if (trees == null) return;
            float r2 = radius * radius;
            for (int i = 0; i < trees.Length; i++)
            {
                if (trees[i] == null) continue;
                Vector3 p = trees[i].transform.position;
                float dx = p.x - cx, dz = p.z - cz;
                if (dx * dx + dz * dz < r2)
                    Object.DestroyImmediate(trees[i].gameObject);
            }
        }

        private static void BuildSingleMonsterCamp(
            Transform parent, Terrain terrain, GameObject chestPrefab,
            GameObject malePrefab, GameObject femalePrefab, GameObject[] weapons,
            string campId, string campName, float wx, float wz, int lv, int seedIdx)
        {
            float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
            var campGo = new GameObject($"BOTW_Camp_{campId}_{campName}");
            campGo.transform.SetParent(parent, false);
            campGo.transform.position = new Vector3(wx, wy, wz);

            // 1. Circular PBR Wall/Palisade Ring (leaves 2 front/back walkable entry gaps)
            const int segs = 12;
            const float radius = 10.8f;
            for (int i = 0; i < segs; i++)
            {
                if (i == 0 || i == 6) continue;
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                float sx = Mathf.Cos(ang) * radius;
                float sz = Mathf.Sin(ang) * radius;
                float sy = terrain.SampleHeight(new Vector3(wx + sx, 0f, wz + sz)) + terrain.transform.position.y;
                float yaw = -ang * Mathf.Rad2Deg + 90f;
                MasterModelLibrary.PlaceFittedModel(BrickWallPath, campGo.transform,
                    new Vector3(sx, sy - wy - 0.25f, sz), yaw, 2.85f, 0f, 0.014f,
                    addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);
            }

            // 2. PBR Watchtower + War Banner + Tent + Torches (positioned cleanly inside perimeter wall!)
            float towerDeckY = BuildWatchtowerPBR(campGo.transform, terrain, wx - 3.6f, wz + 3.4f, wy, CampTowerPath, 6.2f, $"Tower_{campId}");
            float tentY = terrain.SampleHeight(new Vector3(wx + 4.8f, 0f, wz + 4.2f)) + terrain.transform.position.y - wy;
            MasterModelLibrary.PlaceFittedModel(TentPbrPath, campGo.transform,
                new Vector3(4.8f, tentY - 0.05f, 4.2f), -135f, 3.2f, 0f, 0.014f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);
            float torchY = terrain.SampleHeight(new Vector3(wx + 9.2f, 0f, wz + 2.2f)) + terrain.transform.position.y - wy;
            MasterModelLibrary.PlaceFittedModel(TorchPbrPath, campGo.transform,
                new Vector3(9.2f, torchY, 2.2f), 0f, 2.3f, 0f, 0.05f,
                addCollider: false, useMeshCollider: false, castShadow: true, lodCullRelH: 0.010f);

            // 3. Real Interactive Campfire (SpiritBrazier + CookingPotStation)
            BuildInteractiveCampfire(campGo.transform, terrain, wx, wz, wy, campId);

            // 4. Two Real Interactive Explosive Barrels
            SpawnExplosiveBarrel(campGo.transform, terrain, wx + 3.8f, wz - 2.6f, wy, 25f);
            SpawnExplosiveBarrel(campGo.transform, terrain, wx - 3.4f, wz - 3.2f, wy, 140f);

            // 5. Locked Reward Chest + EnemyCampZone + Ground Guards + Watchtower Archer
            SpiritTreasure rewardChest = SpawnCampChest(campGo.transform, chestPrefab,
                new Vector3(0f, terrain.SampleHeight(new Vector3(wx, 0f, wz + 4.2f)) + terrain.transform.position.y - wy, 4.2f),
                campName, 120 + lv * 35);
            var zone = campGo.AddComponent<EnemyCampZone>();
            zone.campId = campId;
            zone.campName = campName;
            zone.bountyStones = 25 + lv * 6;
            zone.rewardChest = rewardChest;

            int guardCount = 3 + (seedIdx % 2);
            for (int g = 0; g < guardCount; g++)
            {
                float ga = (g / (float)guardCount) * Mathf.PI * 2f + 0.4f;
                float gx = wx + Mathf.Cos(ga) * 4.6f;
                float gz = wz + Mathf.Sin(ga) * 4.6f;
                GameObject p = (g % 2 == 0) ? malePrefab : femalePrefab;
                var agent = ZhongshengWorldBuilder.SpawnHumanEnemy(campGo.transform, terrain, p, weapons,
                    $"{campName.Split('·')[0]}掠夺者", BotRole.WildBeast, $"camp_{campId}",
                    lv, gx, gz, 185f + lv * 36f, 14f + lv * 2.6f, (seedIdx + g) % 6, (seedIdx + g) % 6, false);
                if (agent != null) zone.guards.Add(agent);
            }

            // Watchtower Lookout Archer on tower deck
            var lookout = ZhongshengWorldBuilder.SpawnHumanEnemy(campGo.transform, terrain, femalePrefab, weapons,
                $"{campName.Split('·')[0]}哨兵", BotRole.WildBeast, $"camp_{campId}",
                lv + 1, wx - 3.6f, wz + 3.4f, 155f + lv * 30f, 15f + lv * 2.5f, (seedIdx + 2) % 6, (seedIdx + 2) % 6, false);
            if (lookout != null)
            {
                lookout.transform.position = new Vector3(wx - 3.6f, towerDeckY, wz + 3.4f);
                lookout.stayElevatedOnStructure = true;
                lookout.archetype = EnemyArchetype.RangedCaster;
                zone.guards.Add(lookout);
            }
        }

        private static void BuildStrongholdFortress(
            Transform parent, Terrain terrain, GameObject chestPrefab,
            GameObject malePrefab, GameObject femalePrefab, GameObject[] weapons,
            string campId, string fortName, float wx, float wz, int lv, int seedIdx)
        {
            float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
            var fortGo = new GameObject($"BOTW_Stronghold_{campId}_{fortName}");
            fortGo.transform.SetParent(parent, false);
            fortGo.transform.position = new Vector3(wx, wy, wz);

            var bFort = GameCatalog.GetBiome(new Vector3(wx, wy, wz));
            bool coldFort = bFort == BiomeId.AbyssalGlacier || bFort == BiomeId.GlacierCrown || bFort == BiomeId.SnowPeaks;
            bool volcFort = bFort == BiomeId.CrimsonCaldera || bFort == BiomeId.ObsidianHighlands || bFort == BiomeId.SunkenColossus;
            Color? fortTint = coldFort ? new Color(0.66f, 0.74f, 0.84f, 1f)
                            : volcFort ? new Color(0.38f, 0.32f, 0.30f, 1f)
                            : (Color?)null;

            // 1. Octagonal PBR Stone/Timber Rampart Walls (radius 18.5m) with PBR Gatehouse
            const int wallCount = 8;
            const float rad = 18.5f;
            for (int i = 0; i < wallCount; i++)
            {
                float ang = (i / (float)wallCount) * Mathf.PI * 2f;
                float sx = Mathf.Cos(ang) * rad;
                float sz = Mathf.Sin(ang) * rad;
                float sy = terrain.SampleHeight(new Vector3(wx + sx, 0f, wz + sz)) + terrain.transform.position.y;
                float yaw = -ang * Mathf.Rad2Deg + 90f;

                if (i == 0)
                {
                    MasterModelLibrary.PlaceFittedModel(GatePbrPath, fortGo.transform,
                        new Vector3(sx, sy - wy - 0.25f, sz), yaw, 7.6f, 0f, 0.012f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.006f, tintOverride: fortTint);
                    continue;
                }
                MasterModelLibrary.PlaceFittedModel(WallPbrPath, fortGo.transform,
                    new Vector3(sx, sy - wy - 0.25f, sz), yaw, 4.8f, 0f, 0.012f,
                    addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.006f, tintOverride: fortTint);
            }

            // 2. Twin Elevated PBR Watchtowers + War Banners + Tents
            float towerLY = BuildWatchtowerPBR(fortGo.transform, terrain, wx - 8.5f, wz + 9.5f, wy, FortTowerPath, 8.2f, $"TowerL_{campId}");
            float towerRY = BuildWatchtowerPBR(fortGo.transform, terrain, wx - 8.5f, wz - 9.5f, wy, FortTowerPath, 8.2f, $"TowerR_{campId}");
            float tentY = terrain.SampleHeight(new Vector3(wx + 7.5f, 0f, wz + 8.5f)) + terrain.transform.position.y - wy;
            MasterModelLibrary.PlaceFittedModel(TentPbrPath, fortGo.transform,
                new Vector3(7.5f, tentY - 0.05f, 8.5f), -125f, 3.6f, 0f, 0.012f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            // 3. Central Interactive Bonfire & Cooking Pot + 3 Real Explosive Barrels
            BuildInteractiveCampfire(fortGo.transform, terrain, wx, wz, wy, campId);
            SpawnExplosiveBarrel(fortGo.transform, terrain, wx + 5.5f, wz + 3.2f, wy, 15f);
            SpawnExplosiveBarrel(fortGo.transform, terrain, wx + 5.5f, wz - 3.2f, wy, 110f);
            SpawnExplosiveBarrel(fortGo.transform, terrain, wx - 4.8f, wz,        wy, 240f);

            // 4. High-Tier Golden Chest + 6 Ground Elite Guards + 2 Watchtower Archers
            float chY = terrain.SampleHeight(new Vector3(wx - 6.0f, 0f, wz)) + terrain.transform.position.y - wy;
            SpiritTreasure rewardChest = SpawnCampChest(fortGo.transform, chestPrefab, new Vector3(-6.0f, chY, 0f), fortName, 360 + lv * 60);
            var zone = fortGo.AddComponent<EnemyCampZone>();
            zone.campId = campId;
            zone.campName = fortName;
            zone.bountyStones = 60 + lv * 10;
            zone.rewardChest = rewardChest;

            for (int g = 0; g < 6; g++)
            {
                float ga = (g / 6f) * Mathf.PI * 2f;
                float gx = wx + Mathf.Cos(ga) * 7.2f;
                float gz = wz + Mathf.Sin(ga) * 7.2f;
                bool isBoss = g == 0;
                GameObject p = (g % 2 == 0) ? malePrefab : femalePrefab;
                var agent = ZhongshengWorldBuilder.SpawnHumanEnemy(fortGo.transform, terrain, p, weapons,
                    isBoss ? $"{fortName.Split('·')[0]}战将" : $"{fortName.Split('·')[0]}精锐",
                    BotRole.WildBeast, $"camp_{campId}",
                    isBoss ? lv + 2 : lv, gx, gz,
                    isBoss ? (380f + lv * 65f) : (230f + lv * 42f),
                    isBoss ? (24f + lv * 3.8f) : (16f + lv * 3.0f),
                    (seedIdx + g) % 6, (seedIdx + g) % 6, isBoss);
                if (agent != null) zone.guards.Add(agent);
            }

            // Two Tower Archers on top of the twin watchtowers
            var archerL = ZhongshengWorldBuilder.SpawnHumanEnemy(fortGo.transform, terrain, femalePrefab, weapons,
                $"{fortName.Split('·')[0]}塔楼射手", BotRole.WildBeast, $"camp_{campId}",
                lv + 1, wx - 8.5f, wz + 9.5f, 180f + lv * 35f, 18f + lv * 3f, (seedIdx + 1) % 6, (seedIdx + 1) % 6, false);
            if (archerL != null)
            {
                archerL.transform.position = new Vector3(wx - 8.5f, towerLY, wz + 9.5f);
                archerL.stayElevatedOnStructure = true;
                archerL.archetype = EnemyArchetype.RangedCaster;
                zone.guards.Add(archerL);
            }
            var archerR = ZhongshengWorldBuilder.SpawnHumanEnemy(fortGo.transform, terrain, malePrefab, weapons,
                $"{fortName.Split('·')[0]}塔楼射手", BotRole.WildBeast, $"camp_{campId}",
                lv + 1, wx - 8.5f, wz - 9.5f, 180f + lv * 35f, 18f + lv * 3f, (seedIdx + 3) % 6, (seedIdx + 3) % 6, false);
            if (archerR != null)
            {
                archerR.transform.position = new Vector3(wx - 8.5f, towerRY, wz - 9.5f);
                archerR.stayElevatedOnStructure = true;
                archerR.archetype = EnemyArchetype.RangedCaster;
                zone.guards.Add(archerR);
            }
        }

        private static float BuildWatchtowerPBR(Transform parent, Terrain terrain, float tx, float tz, float baseWy, string towerPath, float targetH, string name)
        {
            float ty = terrain.SampleHeight(new Vector3(tx, 0f, tz)) + terrain.transform.position.y;
            var tower = new GameObject(name);
            tower.transform.SetParent(parent, false);
            tower.transform.position = new Vector3(tx, ty - 0.15f, tz);

            MasterModelLibrary.PlaceFittedModel(towerPath, tower.transform, Vector3.zero, Random.Range(0f, 360f),
                targetH, 0f, 0.012f, addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.006f);
            MasterModelLibrary.PlaceFittedModel(BannerPbrPath, tower.transform, new Vector3(1.8f, 0f, 0f), 15f,
                4.4f, 0f, 0.02f, addCollider: false, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            return ty + targetH * 0.62f;
        }

        private static void BuildInteractiveCampfire(Transform parent, Terrain terrain, float wx, float wz, float baseWy, string id)
        {
            float cy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y - baseWy;
            var cf = new GameObject($"InteractiveCampfire_{id}");
            cf.transform.SetParent(parent, false);
            cf.transform.localPosition = new Vector3(0f, cy, 0f);

            MasterModelLibrary.PlaceFittedModel(BonfirePbrPath, cf.transform, Vector3.zero, 0f,
                1.35f, 0f, 0.04f, addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.010f);
            MasterModelLibrary.PlaceFittedModel(PotPbrPath, cf.transform, new Vector3(0f, 0.52f, 0f), 25f,
                0.78f, 0f, 0.05f, addCollider: false, useMeshCollider: false, castShadow: true, lodCullRelH: 0.010f);

            var brazier = cf.AddComponent<SpiritBrazier>();
            brazier.brazierId = $"brazier_{id}";
            brazier.brazierName = "营地篝火";
            brazier.isIgnited = true;

            var pot = cf.AddComponent<CookingPotStation>();
            pot.stationName = "营地篝火铁锅";

            var vfxGo = new GameObject("CampfireFlameVFX");
            vfxGo.transform.SetParent(cf.transform, false);
            ZhongshengWorldBuilder.AddSoftParticles(vfxGo.transform, new Vector3(0f, 0.75f, 0f), new Color(2.4f, 1.15f, 0.25f), 0.75f, 8f);
            var lGo = new GameObject("CampfireLight");
            lGo.transform.SetParent(cf.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            var ptLight = lGo.AddComponent<Light>();
            ptLight.type = LightType.Point;
            ptLight.color = new Color(1.0f, 0.58f, 0.22f);
            ptLight.intensity = 3.2f;
            ptLight.range = 13f;

            brazier.flameVfx = vfxGo;
            brazier.flameLight = ptLight;
        }

        private static void SpawnExplosiveBarrel(Transform parent, Terrain terrain, float bx, float bz, float baseWy, float yaw)
        {
            float by = terrain.SampleHeight(new Vector3(bx, 0f, bz)) + terrain.transform.position.y - baseWy;
            var go = new GameObject("ExplosiveBarrel");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(bx, baseWy + by, bz);

            MasterModelLibrary.PlaceFittedModel(BarrelPbrPath, go.transform, Vector3.zero, yaw,
                1.18f, 0.96f, 0.02f, addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.012f,
                tintOverride: new Color(0.48f, 0.15f, 0.12f, 1f));
            go.AddComponent<ExplosiveBarrel>();
        }

        private static SpiritTreasure SpawnCampChest(Transform parent, GameObject chestPrefab, Vector3 localPos, string label, int gold)
        {
            GameObject chestGo = chestPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab)
                : GameObject.CreatePrimitive(PrimitiveType.Cube);
            chestGo.name = $"CampChest_{label}";
            chestGo.transform.SetParent(parent, false);
            chestGo.transform.localPosition = localPos;
            chestGo.transform.localScale = chestPrefab != null ? Vector3.one * 1.18f : new Vector3(1.2f, 0.8f, 0.9f);
            if (chestGo.GetComponent<Collider>() == null) chestGo.AddComponent<BoxCollider>();
            var tc = chestGo.AddComponent<SpiritTreasure>();
            tc.treasureId = $"v37_{label}_{Mathf.RoundToInt(parent.position.x)}_{Mathf.RoundToInt(parent.position.z)}";
            tc.treasureName = $"{label}战利品宝箱";
            tc.lore = $"清剿【{label}】后解锁的战利品宝箱！（灵石+{gold}）";
            tc.lockedByCamp = true;
            return tc;
        }
    }
}
#endif
