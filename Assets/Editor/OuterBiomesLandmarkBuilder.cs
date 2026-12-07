#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V37 Round-2 外环生态奇观与密林近景充实器：
    /// 1. 火山赤渊 (-5500, -1600 等)：熔岩湖泊、地热上升气流喷口 (WindUpdraftZone)、黑曜石尖柱、焦枯死树、玄武巨岩。
    /// 2. 永冻冰川 (-180, -5300 等)：半透明青蓝冰晶巨阵、覆雪寒松林、御寒圣火盆 (SpiritBrazier)、冰封宝箱。
    /// 3. 城门外近景密林 (240, 20) 与落樱林坡 (420, 415)：成片可砍伐实体树 (ChoppableTreeNode) + 灌木花丛 + 苔石，彻底消除稀疏草坪感。
    /// </summary>
    public static class OuterBiomesLandmarkBuilder
    {
        private static readonly string[] DeadTrees =
        {
            MasterModelLibrary.NatureFbx + "/DeadTree_1.fbx",
            MasterModelLibrary.NatureFbx + "/DeadTree_2.fbx",
            MasterModelLibrary.NatureFbx + "/DeadTree_3.fbx",
            MasterModelLibrary.NatureFbx + "/DeadTree_4.fbx"
        };

        private static readonly string[] PineTrees =
        {
            MasterModelLibrary.NatureFbx + "/PineTree_1.fbx",
            MasterModelLibrary.NatureFbx + "/PineTree_2.fbx",
            MasterModelLibrary.NatureFbx + "/PineTree_3.fbx"
        };

        private static readonly string[] ForestTrees =
        {
            MasterModelLibrary.NatureFbx + "/NormalTree_1.fbx",
            MasterModelLibrary.NatureFbx + "/NormalTree_2.fbx",
            MasterModelLibrary.NatureFbx + "/MapleTree_1.fbx",
            MasterModelLibrary.NatureFbx + "/BirchTree_1.fbx"
        };

        private static readonly string[] Bushes =
        {
            MasterModelLibrary.NatureFbx + "/Bush_Large.fbx",
            MasterModelLibrary.NatureFbx + "/Bush_Flowers.fbx",
            MasterModelLibrary.NatureFbx + "/Bush.fbx"
        };

        private const string Rock1Path = MasterModelLibrary.NatureFbx + "/Rock_1.fbx";
        private const string Rock2Path = MasterModelLibrary.NatureFbx + "/Rock_2.fbx";
        private const string CrystalClusterPath = MasterModelLibrary.Crystal + "/Crystal_Cluster.glb";
        private const string CrystalSurroundPath = MasterModelLibrary.Crystal + "/Crystal_ClusterSurrounded.glb";
        private const string CrystalBasePath = MasterModelLibrary.Crystal + "/Crystal_Base.glb";
        private const string BonfirePath = MasterModelLibrary.Survival + "/Bonfire_Fire.glb";

        public static void Build(Terrain terrain)
        {
            if (terrain == null) return;
            var root = new GameObject("World_V37_OuterBiomesAndForestGroves");

            BuildVolcanicCalderaLandmarks(terrain, root.transform);
            BuildGlacierPeaksLandmarks(terrain, root.transform);
            BuildDenseForestGroves(terrain, root.transform);
            BuildOuterShrineAndArchOutposts(terrain, root.transform);
            PolishSceneWindmillsAndPlainCrystals();
        }

        private static void BuildOuterShrineAndArchOutposts(Terrain terrain, Transform parent)
        {
            var outpostRoot = new GameObject("OuterBiomes_ShrinesAndArches");
            outpostRoot.transform.SetParent(parent, false);
            string targetPath = MasterModelLibrary.Modular + "/TargetWithArrows.glb";
            string archPath = MasterModelLibrary.Crystal + "/Arc.glb";
            var chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/treasure_chest/treasure_chest.fbx");

            (float x, float z, bool isEastern)[] spots =
            {
                ( 3750f,  5100f, true),  ( 5480f,  1580f, true),  ( 3640f, -5140f, false),
                (-3620f,  5060f, true),  (-5460f,  2340f, false), (-3700f, -5040f, false),
                ( 2840f,  2900f, true),  (-2800f, -2860f, false)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                float sx = spots[i].x, sz = spots[i].z;
                float sy = terrain.SampleHeight(new Vector3(sx, 0f, sz)) + terrain.transform.position.y;
                if (sy < GameCatalog.WaterLevel + 1.5f) continue;

                if (spots[i].isEastern)
                {
                    MasterModelLibrary.BuildCleanEasternShrinePavilion(outpostRoot.transform, new Vector3(sx, sy - 0.15f, sz), 35f, 1.0f);
                    float toriiY = terrain.SampleHeight(new Vector3(sx - 7.5f, 0f, sz - 7.5f)) + terrain.transform.position.y;
                    MasterModelLibrary.BuildCleanVermilionTorii(outpostRoot.transform, new Vector3(sx - 7.5f, toriiY - 0.10f, sz - 7.5f), 225f, 5.4f, 4.6f);
                    float lanY = terrain.SampleHeight(new Vector3(sx + 4.8f, 0f, sz - 3.6f)) + terrain.transform.position.y;
                    MasterModelLibrary.BuildCleanStoneLantern(outpostRoot.transform, new Vector3(sx + 4.8f, lanY - 0.1f, sz - 3.6f), 25f, 2.4f);

                    // Grounded Wooden Post + Forward-Facing Archery Target
                    float ty = terrain.SampleHeight(new Vector3(sx - 7.8f, 0f, sz - 2.5f)) + terrain.transform.position.y;
                    var tgtGo = new GameObject($"OutpostArchery_{i}");
                    tgtGo.transform.SetParent(outpostRoot.transform, false);
                    tgtGo.transform.position = new Vector3(sx - 7.8f, ty, sz - 2.5f);
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    post.name = "WoodenPost";
                    post.transform.SetParent(tgtGo.transform, false);
                    post.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                    post.transform.localScale = new Vector3(0.16f, 1.15f, 0.16f);
                    var postMr = post.GetComponent<MeshRenderer>();
                    if (postMr != null && MasterModelLibrary.BarkNormal != null) postMr.sharedMaterial = MasterModelLibrary.BarkNormal;
                    MasterModelLibrary.PlaceFittedModel(targetPath, tgtGo.transform, new Vector3(0f, 1.65f, 0f), 220f, 1.35f, 0f, 0.01f, true, false, true, 0.004f);
                    tgtGo.AddComponent<BOTWArcheryPuzzleTarget>();

                    // Frosted Ice-Sealed Treasure Shrine
                    float cy = terrain.SampleHeight(new Vector3(sx + 6.2f, 0f, sz - 6.8f)) + terrain.transform.position.y;
                    GameObject cGo = chestPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cGo.name = $"OutpostIceChest_{i}";
                    cGo.transform.SetParent(outpostRoot.transform, false);
                    cGo.transform.position = new Vector3(sx + 6.2f, cy + 0.08f, sz - 6.8f);
                    if (cGo.GetComponent<Collider>() == null) cGo.AddComponent<BoxCollider>();
                    var st = cGo.AddComponent<SpiritTreasure>();
                    st.treasureId = $"v38_outpost_ice_{i}";
                    st.treasureName = "外域秘境玄冰宝箱";
                    st.lockType = TreasureLockType.IceSeal;
                    var shell = MasterModelLibrary.PlaceFittedModel(CrystalClusterPath, cGo.transform, Vector3.zero, 20f, 2.3f, 0f, 0.1f, true, false, false, 0.004f, new Color(0.64f, 0.80f, 0.92f, 1f));
                    var sc = cGo.AddComponent<BOTWIceSealedChest>();
                    sc.targetChest = st;
                    sc.iceShell = shell;

                    if (i == 0)
                    {
                        // Populate lush sakura forest + pines + sculpted boulders + shrubs across 340m around (3750, 5100) so foreground AND distant ridge are rich!
                        Random.InitState(385100);
                        for (int k = 0; k < 155; k++)
                        {
                            float dist = k < 85 ? Random.Range(14f, 165f) : Random.Range(155f, 340f);
                            float ka = Random.Range(0f, Mathf.PI * 2f);
                            float kx = sx + Mathf.Cos(ka) * dist;
                            float kz = sz + Mathf.Sin(ka) * dist;
                            float ky = terrain.SampleHeight(new Vector3(kx, 0f, kz)) + terrain.transform.position.y;
                            if (ky < GameCatalog.WaterLevel + 1.5f) continue;

                            if (k % 7 == 0)
                            {
                                MasterModelLibrary.PlaceFittedModel("Assets/Art/Models/boulder_01/boulder_01.fbx", outpostRoot.transform,
                                    new Vector3(kx, ky - 0.45f, kz), Random.Range(0f, 360f), Random.Range(2.0f, 4.2f), 0f, 0.006f,
                                    true, false, true, 0.004f);
                            }
                            else if (k % 5 == 0 && k < 90)
                            {
                                MasterModelLibrary.PlaceFittedModel(Bushes[k % Bushes.Length], outpostRoot.transform,
                                    new Vector3(kx, ky - 0.1f, kz), Random.Range(0f, 360f), Random.Range(1.6f, 2.8f), 0f, 0.01f,
                                    false, false, true, 0.006f);
                            }
                            else
                            {
                                Material lm = (k % 3 == 0) ? MasterModelLibrary.LeavesPine : MasterModelLibrary.LeavesSakura;
                                var tree = MasterModelLibrary.PlaceRealBiomeTree(outpostRoot.transform,
                                    new Vector3(kx, ky - 0.25f, kz), Random.Range(0f, 360f), Random.Range(1.15f, 1.95f), lm);
                                if (tree != null) tree.AddComponent<ChoppableTreeNode>();
                            }
                        }
                    }
                }
                else
                {
                    MasterModelLibrary.PlaceFittedModel(archPath, outpostRoot.transform,
                        new Vector3(sx, sy - 0.15f, sz), i * 42f, 5.4f, 0f, 0.008f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.003f,
                        tintOverride: new Color(0.45f, 0.44f, 0.42f, 1f));
                    MasterModelLibrary.BuildCleanStoneLantern(outpostRoot.transform, new Vector3(sx + 3.6f, sy - 0.1f, sz + 2.2f), 0f, 2.2f);
                }
            }
        }

        private static void PolishSceneWindmillsAndPlainCrystals()
        {
            Transform volcTf = GameObject.Find("VolcanicCaldera_Landmarks")?.transform;
            Transform iceTf  = GameObject.Find("GlacierPeaks_Landmarks")?.transform;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null) continue;
                string goName = r.gameObject.name;
                string parentName = r.transform.parent != null ? r.transform.parent.name : "";
                bool isWindmill = goName.IndexOf("Windmill", System.StringComparison.OrdinalIgnoreCase) >= 0
                               || parentName.IndexOf("Windmill", System.StringComparison.OrdinalIgnoreCase) >= 0
                               || (r.transform.root != null && r.transform.root.name.IndexOf("Windmill", System.StringComparison.OrdinalIgnoreCase) >= 0);
                bool isPlainCrystal = (goName.IndexOf("Crystal", System.StringComparison.OrdinalIgnoreCase) >= 0 || parentName.IndexOf("Crystal", System.StringComparison.OrdinalIgnoreCase) >= 0)
                                   && goName.IndexOf("Anchor", System.StringComparison.OrdinalIgnoreCase) < 0
                                   && (volcTf == null || !r.transform.IsChildOf(volcTf))
                                   && (iceTf == null || !r.transform.IsChildOf(iceTf));
                if (!isWindmill && !isPlainCrystal) continue;

                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var m = new Material(mats[i]);
                    if (isWindmill)
                    {
                        Color bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                        Color muted = new Color(bc.r * 0.56f, bc.g * 0.58f, bc.b * 0.60f, 1f);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", muted);
                        m.color = muted;
                    }
                    else if (isPlainCrystal)
                    {
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
                        Color jade = new Color(0.42f, 0.54f, 0.56f, 1f);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", jade);
                        m.color = jade;
                        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                    }
                    mats[i] = m;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static void BuildVolcanicCalderaLandmarks(Terrain terrain, Transform parent)
        {
            var volcRoot = new GameObject("VolcanicCaldera_Landmarks");
            volcRoot.transform.SetParent(parent, false);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string magmaAlbPath = "Assets/Generated/V37_MagmaCrustAlbedo.png";
            string magmaEmPath  = "Assets/Generated/V37_MagmaCrustEmission.png";
            var magmaAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(magmaAlbPath);
            var magmaEm  = AssetDatabase.LoadAssetAtPath<Texture2D>(magmaEmPath);
            if (magmaAlb == null || magmaEm == null)
            {
                var albTex = new Texture2D(128, 128, TextureFormat.RGBA32, true);
                var emTex  = new Texture2D(128, 128, TextureFormat.RGBA32, true);
                for (int py = 0; py < 128; py++)
                {
                    for (int px = 0; px < 128; px++)
                    {
                        float u = px / 128f, v = py / 128f;
                        float n1 = Mathf.PerlinNoise(u * 8f + 1.3f, v * 8f + 4.7f);
                        float n2 = Mathf.PerlinNoise(u * 18f + 9.2f, v * 18f + 2.1f);
                        float vein = 1f - Mathf.Clamp01(Mathf.Abs(n1 - 0.5f) * 7.5f - n2 * 0.35f);
                        Color crust = new Color(0.11f, 0.08f, 0.07f, 1f);
                        Color molten = new Color(1.0f, 0.34f, 0.04f, 1f);
                        albTex.SetPixel(px, py, Color.Lerp(crust, molten, vein * 0.85f));
                        emTex.SetPixel(px, py, Color.Lerp(Color.black, molten, Mathf.Pow(vein, 1.25f)));
                    }
                }
                albTex.Apply(true); emTex.Apply(true);
                File.WriteAllBytes(magmaAlbPath, albTex.EncodeToPNG());
                File.WriteAllBytes(magmaEmPath, emTex.EncodeToPNG());
                AssetDatabase.ImportAsset(magmaAlbPath);
                AssetDatabase.ImportAsset(magmaEmPath);
                magmaAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(magmaAlbPath);
                magmaEm  = AssetDatabase.LoadAssetAtPath<Texture2D>(magmaEmPath);
            }

            var lavaMat = new Material(lit);
            lavaMat.color = Color.white;
            if (lavaMat.HasProperty("_BaseMap") && magmaAlb != null) lavaMat.SetTexture("_BaseMap", magmaAlb);
            if (lavaMat.HasProperty("_BaseColor")) lavaMat.SetColor("_BaseColor", Color.white);
            if (lavaMat.HasProperty("_Smoothness")) lavaMat.SetFloat("_Smoothness", 0.25f);
            if (lavaMat.HasProperty("_EmissionColor"))
            {
                lavaMat.EnableKeyword("_EMISSION");
                if (lavaMat.HasProperty("_EmissionMap") && magmaEm != null) lavaMat.SetTexture("_EmissionMap", magmaEm);
                lavaMat.SetColor("_EmissionColor", new Color(2.6f, 0.72f, 0.10f));
            }

            // Curated high-impact volcanic caldera pools & thermal updraft vents around (-5500, -1600) + outer west
            (float x, float z, float rad)[] lavaPools =
            {
                (-5495f, -1585f, 26f),
                (-5575f, -1640f, 18f),
                (-5390f, -1500f, 20f),
                (-5520f, -1420f, 15f),
                (-5420f,  2300f, 22f),
                (-2620f,   140f, 18f),
            };

            for (int i = 0; i < lavaPools.Length; i++)
            {
                var lp = lavaPools[i];
                // Sample terrain height around the basin so the magma pool sits flush in a valley without poking out of hillsides
                float hC = terrain.SampleHeight(new Vector3(lp.x, 0f, lp.z)) + terrain.transform.position.y;
                float hMin = hC;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * (Mathf.PI * 2f / 8f);
                    float hk = terrain.SampleHeight(new Vector3(lp.x + Mathf.Cos(a) * (lp.rad * 0.45f), 0f, lp.z + Mathf.Sin(a) * (lp.rad * 0.45f))) + terrain.transform.position.y;
                    if (hk < hMin) hMin = hk;
                }
                float rPool = Mathf.Clamp(lp.rad * 0.96f, 18.0f, 26.0f);
                var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pool.name = $"VolcanicLavaPool_{i}";
                pool.transform.SetParent(volcRoot.transform, false);
                pool.transform.position = new Vector3(lp.x, hMin + 1.8f, lp.z);
                pool.transform.localScale = new Vector3(rPool * 2f, 0.25f, rPool * 2f);
                pool.GetComponent<Renderer>().sharedMaterial = lavaMat;
                var col = pool.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
                pool.AddComponent<VolcanicLavaPool>();

                // Irregular varied-scale dark basalt cliff boulders embedded deeply around caldera rim
                for (int r = 0; r < 9; r++)
                {
                    float ra = r * (Mathf.PI * 2f / 9f) + Random.Range(-0.28f, 0.28f);
                    float dist = rPool + Random.Range(1.5f, 7.5f);
                    float rx = lp.x + Mathf.Cos(ra) * dist;
                    float rz = lp.z + Mathf.Sin(ra) * dist;
                    float ru = (rx + terrain.terrainData.size.x * 0.5f) / terrain.terrainData.size.x;
                    float rv = (rz + terrain.terrainData.size.z * 0.5f) / terrain.terrainData.size.z;
                    if (terrain.terrainData.GetSteepness(ru, rv) > 22f) continue;
                    float ry = terrain.SampleHeight(new Vector3(rx, 0f, rz)) + terrain.transform.position.y;
                    MasterModelLibrary.PlaceFittedModel(r % 2 == 0 ? Rock1Path : Rock2Path, volcRoot.transform,
                        new Vector3(rx, ry - 1.35f, rz), Random.Range(0f, 360f),
                        Random.Range(4.0f, 10.5f), 0f, 0.005f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.004f,
                        tintOverride: new Color(0.20f, 0.15f, 0.14f, 1f));
                }

                // Geothermal Updraft Vent right at edge of lava pool
                var vent = new GameObject($"GeothermalUpdraft_{i}");
                vent.transform.SetParent(volcRoot.transform, false);
                vent.transform.position = new Vector3(lp.x, hC + 0.4f, lp.z);
                var up = vent.AddComponent<WindUpdraftZone>();
                up.updraftName = "火山地热上升气流";
                up.radius = rPool * 0.9f;
                up.columnHeight = 42f;
                ZhongshengWorldBuilder.AddSoftParticles(vent.transform, new Vector3(0f, 3.2f, 0f), new Color(2.4f, 0.78f, 0.22f), 3.8f, 20f);
            }

            // Scatter jagged basalt/obsidian spires + charred dead trees across volcanic caldera vista & outer west
            Random.InitState(37881);
            for (int i = 0; i < 160; i++)
            {
                float wx = i < 75 ? Random.Range(-5760f, -5220f) : Random.Range(-6800f, -2200f);
                float wz = i < 75 ? Random.Range(-1860f, -1320f) : Random.Range(-2800f, 3200f);
                var b = GameCatalog.GetBiome(new Vector3(wx, 0f, wz));
                if (b != BiomeId.CrimsonCaldera && b != BiomeId.ObsidianHighlands && b != BiomeId.SunkenColossus) continue;

                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                if (wy < GameCatalog.WaterLevel + 2f) continue;
                float vu = (wx + terrain.terrainData.size.x * 0.5f) / terrain.terrainData.size.x;
                float vv = (wz + terrain.terrainData.size.z * 0.5f) / terrain.terrainData.size.z;
                if (terrain.terrainData.GetSteepness(vu, vv) > 20f) continue;

                if (i % 3 == 0)
                {
                    MasterModelLibrary.PlaceFittedModel(CrystalClusterPath, volcRoot.transform,
                        new Vector3(wx, wy - 0.5f, wz), Random.Range(0f, 360f),
                        Random.Range(5.5f, 11.5f), 0f, 0.008f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.004f,
                        tintOverride: new Color(0.14f, 0.11f, 0.12f, 1f));
                }
                else if (i % 3 == 1)
                {
                    string rk = (i % 2 == 0) ? Rock1Path : Rock2Path;
                    MasterModelLibrary.PlaceFittedModel(rk, volcRoot.transform,
                        new Vector3(wx, wy - 0.4f, wz), Random.Range(0f, 360f),
                        Random.Range(4.2f, 8.8f), 0f, 0.008f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.004f,
                        tintOverride: new Color(0.28f, 0.18f, 0.16f, 1f));
                }
                else
                {
                    string dt = DeadTrees[i % DeadTrees.Length];
                    MasterModelLibrary.PlaceFittedModel(dt, volcRoot.transform,
                        new Vector3(wx, wy - 0.25f, wz), Random.Range(0f, 360f),
                        Random.Range(5.5f, 9.5f), 0f, 0.008f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.004f,
                        tintOverride: new Color(0.22f, 0.18f, 0.16f, 1f));
                }
            }
        }

        private static void BuildGlacierPeaksLandmarks(Terrain terrain, Transform parent)
        {
            var iceRoot = new GameObject("GlacierPeaks_Landmarks");
            iceRoot.transform.SetParent(parent, false);

            // Warming Spirit Braziers around (-180, -5300) glacial stronghold & trails
            (float x, float z)[] braziers =
            {
                (-195f, -5280f), (-155f, -5325f), (-240f, -5360f), (-310f, -5410f), (-3650f, -5040f)
            };
            for (int i = 0; i < braziers.Length; i++)
            {
                float bx = braziers[i].x, bz = braziers[i].z;
                float by = terrain.SampleHeight(new Vector3(bx, 0f, bz)) + terrain.transform.position.y;
                var bGo = new GameObject($"GlacierWarmingBrazier_{i}");
                bGo.transform.SetParent(iceRoot.transform, false);
                bGo.transform.position = new Vector3(bx, by, bz);
                MasterModelLibrary.PlaceFittedModel(BonfirePath, bGo.transform, Vector3.zero, 0f,
                    1.8f, 0f, 0.03f, addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.006f);
                var sb = bGo.AddComponent<SpiritBrazier>();
                sb.brazierId = $"glacier_brazier_{i}";
                sb.brazierName = "冰原御寒圣火盆";
                sb.isIgnited = true;
                var vfxGo = new GameObject("GlacierBrazierVFX");
                vfxGo.transform.SetParent(bGo.transform, false);
                ZhongshengWorldBuilder.AddSoftParticles(vfxGo.transform, new Vector3(0f, 0.9f, 0f), new Color(2.4f, 1.15f, 0.25f), 0.9f, 9f);
                var lGo = new GameObject("GlacierBrazierLight");
                lGo.transform.SetParent(bGo.transform, false);
                lGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point; pt.color = new Color(1.0f, 0.58f, 0.22f); pt.intensity = 3.2f; pt.range = 14f;
                sb.flameVfx = vfxGo;
                sb.flameLight = pt;
            }

            // Frosted pale glacier ice formations, snow pines & dark alpine granite boulders
            Random.InitState(37992);
            for (int i = 0; i < 240; i++)
            {
                float wx = i < 120 ? Random.Range(-480f, 140f) : Random.Range(-4800f, 1600f);
                float wz = i < 120 ? Random.Range(-5600f, -5000f) : Random.Range(-6800f, -1500f);
                var b = GameCatalog.GetBiome(new Vector3(wx, 0f, wz));
                if (b != BiomeId.AbyssalGlacier && b != BiomeId.GlacierCrown && b != BiomeId.SnowPeaks) continue;

                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                if (wy < GameCatalog.WaterLevel + 2f) continue;
                float gu = (wx + terrain.terrainData.size.x * 0.5f) / terrain.terrainData.size.x;
                float gv = (wz + terrain.terrainData.size.z * 0.5f) / terrain.terrainData.size.z;
                float gSteep = terrain.terrainData.GetSteepness(gu, gv);

                if (i % 4 == 0 && gSteep < 18f)
                {
                    string cp = (i % 8 == 0) ? CrystalSurroundPath : CrystalClusterPath;
                    MasterModelLibrary.PlaceFittedModel(cp, iceRoot.transform,
                        new Vector3(wx, wy - 0.5f, wz), Random.Range(0f, 360f),
                        Random.Range(5.5f, 12.0f), 0f, 0.008f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.004f,
                        tintOverride: new Color(0.64f, 0.78f, 0.90f, 1f));
                }
                else if (i % 4 == 1 || i % 4 == 2)
                {
                    var pineGo = MasterModelLibrary.PlaceRealBiomeTree(iceRoot.transform,
                        new Vector3(wx, wy - 0.25f, wz), Random.Range(0f, 360f),
                        Random.Range(1.05f, 1.65f), MasterModelLibrary.LeavesFrostPine);
                    if (pineGo != null) pineGo.AddComponent<ChoppableTreeNode>();
                }
                else if (gSteep < 18f)
                {
                    MasterModelLibrary.PlaceFittedModel(i % 2 == 0 ? Rock1Path : Rock2Path, iceRoot.transform,
                        new Vector3(wx, wy - 1.15f, wz), Random.Range(0f, 360f),
                        Random.Range(5.0f, 10.5f), 0f, 0.008f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.004f,
                        tintOverride: new Color(0.32f, 0.35f, 0.40f, 1f));
                }
            }

            // Curated foreground snow-pine grove in the (-180, -5300) glacial valley for vista depth
            for (int p = 0; p < 14; p++)
            {
                float px = -285f + Random.Range(-55f, 95f);
                float pz = -5365f + Random.Range(-55f, 75f);
                float py = terrain.SampleHeight(new Vector3(px, 0f, pz)) + terrain.transform.position.y;
                var pine = MasterModelLibrary.PlaceRealBiomeTree(iceRoot.transform,
                    new Vector3(px, py - 0.25f, pz), Random.Range(0f, 360f),
                    Random.Range(1.1f, 1.75f), MasterModelLibrary.LeavesFrostPine);
                if (pine != null) pine.AddComponent<ChoppableTreeNode>();
            }
        }

        private static void BuildDenseForestGroves(Terrain terrain, Transform parent)
        {
            var groveRoot = new GameObject("DenseForestGroves_StarterAndSakura");
            groveRoot.transform.SetParent(parent, false);

            // Populate lush interactive woodland around (240, 20) outside Gate & around (420, 415) Sakura ridge
            // Using MasterModelLibrary.PlaceRealBiomeTree so trunks keep Bark* and canopies keep Leaves*!
            Random.InitState(37441);
            int placed = 0;
            for (int i = 0; i < 920 && placed < 400; i++)
            {
                bool sakura = i >= 620;
                float cx = sakura ? 420f : 255f;
                float cz = sakura ? 415f : 35f;
                float wx = cx + Random.Range(-85f, 85f);
                float wz = cz + Random.Range(-85f, 85f);

                // Keep windmill clearing (240, 20) r=9m and camp (165, 95) r=16m and fort (265, -105) r=25m and shrine (413, 386) r=18m clear
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(240f, 20f)) < 9f) continue;
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(208f, 134f)) < 17f) continue;
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(265f, -105f)) < 25f) continue;
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(413.5f, 386f)) < 18f) continue;

                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                if (wy < GameCatalog.WaterLevel + 1.8f) continue;

                if (i % 5 == 0)
                {
                    string bush = Bushes[i % Bushes.Length];
                    MasterModelLibrary.PlaceFittedModel(bush, groveRoot.transform,
                        new Vector3(wx, wy - 0.1f, wz), Random.Range(0f, 360f),
                        Random.Range(1.6f, 2.8f), 0f, 0.012f,
                        addCollider: false, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);
                }
                else if (i % 9 == 0)
                {
                    MasterModelLibrary.PlaceFittedModel(Rock1Path, groveRoot.transform,
                        new Vector3(wx, wy - 0.35f, wz), Random.Range(0f, 360f),
                        Random.Range(2.0f, 3.6f), 0f, 0.008f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);
                }
                else
                {
                    Material leafMat = sakura
                        ? MasterModelLibrary.LeavesSakura
                        : (i % 3 == 0 ? MasterModelLibrary.LeavesAutumn : (i % 2 == 0 ? MasterModelLibrary.LeavesDeep : MasterModelLibrary.LeavesEmerald));
                    var tGo = MasterModelLibrary.PlaceRealBiomeTree(groveRoot.transform,
                        new Vector3(wx, wy - 0.25f, wz), Random.Range(0f, 360f),
                        Random.Range(0.95f, 1.55f), leafMat);
                    if (tGo != null)
                        tGo.AddComponent<ChoppableTreeNode>();
                }
                placed++;
            }
        }
    }
}
#endif
