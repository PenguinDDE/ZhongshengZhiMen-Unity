#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V34 Unified CC0 3D Model Registry, Auto-Scale/Ground-Snap Fitting Engine,
    /// Stylized Branching Biome Foliage Builder, and Rigged Monster Selector.
    /// Eliminates every primitive cube building/landmark/camp and every lollipop tree.
    /// </summary>
    public static class MasterModelLibrary
    {
        public const string Root             = "Assets/Art/V34_MasterModels";
        public const string NatureFbx        = Root + "/Nature/FBX";
        public const string NatureTex        = Root + "/Nature/Textures";
        public const string Village          = Root + "/MedievalVillage/Village";
        public const string Modular          = Root + "/MedievalVillage/ModularBuildings";
        public const string RTS              = Root + "/MedievalVillage/RTS";
        public const string Fair             = Root + "/MedievalVillage/Fair";
        public const string Eastern          = Root + "/EasternShrine";
        public const string Crystal          = Root + "/RuinsAndCrystals/Crystal";
        public const string Tomb             = Root + "/RuinsAndCrystals/Tomb";
        public const string Dungeon          = Root + "/RuinsAndCrystals/Dungeon";
        public const string UltimateMonsters = Root + "/CreaturesAndMonsters/UltimateMonsters";
        public const string Ships            = Root + "/PropsAndShips/Ships";
        public const string Survival         = Root + "/PropsAndShips/Survival";
        public const string Weapons          = Root + "/PropsAndShips/MedievalWeapons";
        public const string PolyHaven        = Root + "/PropsAndShips/PolyHaven";

        public const string KayKitSkeletons      = "Assets/Art/Monsters/KayKit-Character-Pack-Skeletons-1.0-main/addons/kaykit_character_pack_skeletons/Characters/gltf";
        public const string KayKitAdventurers    = "Assets/Art/Characters/KayKit-Character-Pack-Adventures-1.0-main/addons/kaykit_character_pack_adventures/Characters/gltf";
        public const string RealisticWarriorPath = "Assets/Art/ScannedAAA/Characters/RealisticWarrior.glb";
        public const string SpiritWolfFoxPath    = "Assets/Art/BOTW_Creatures/SpiritWolfFox.glb";
        private const string MatDir          = "Assets/Generated/PBRMats";
        private const string MonsterCtrlDir  = "Assets/Generated/MonsterControllers";
        private const string MonsterClipsDir = "Assets/Generated/MonsterControllers/Clips";

        private struct CachedPrefabInfo
        {
            public GameObject prefab;
            public Bounds localBounds;
            public float preRotX;
            public bool validBounds;
        }

        private static readonly Dictionary<string, CachedPrefabInfo> _prefabCache = new Dictionary<string, CachedPrefabInfo>(256);
        private static readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>(256);
        private static readonly Dictionary<string, RuntimeAnimatorController> _ctrlCache = new Dictionary<string, RuntimeAnimatorController>(32);

        // Persisted Nature PBR / CelFoliage Materials
        public static Material BarkNormal, BarkBirch, BarkMaple, BarkPine, BarkPalm;
        public static Material LeavesEmerald, LeavesDeep, LeavesBirch, LeavesAutumn, LeavesSakura, LeavesPine, LeavesFrostPine, LeavesPalm, LeavesBush, LeavesFlowers;
        public static Material RockDefault, RockDarkGreen, RockDesert, RockRedDesert;

        public static void ClearCache()
        {
            _prefabCache.Clear();
            _matCache.Clear();
            _ctrlCache.Clear();
        }

        // ==================== 1. NATURE MATERIALS & REAL BRANCHING TREES ====================
        public static void BuildNatureMaterials()
        {
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
            string[] repairFiles = { "NormalTree_Bark.png", "NormalTree_Leaves.png", "NormalTree_Leaves_Dark.png" };
            foreach (string rf in repairFiles)
            {
                string rp = $"{NatureTex}/{rf}";
                var ti = AssetImporter.GetAtPath(rp) as TextureImporter;
                if (ti != null && (ti.textureType != TextureImporterType.Default || !ti.sRGBTexture))
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.sRGBTexture = true;
                    if (rf.Contains("Leaves"))
                    {
                        ti.mipMapsPreserveCoverage = true;
                        ti.alphaTestReferenceValue = 0.28f;
                    }
                    ti.SaveAndReimport();
                }
            }
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader celFol = Shader.Find("ZhongshengBOTW/CelFoliage") ?? urpLit;

            BarkNormal = CreateOrUpdateBarkMat("V34_Bark_Normal", "NormalTree_Bark.png", "NormalTree_Bark_Normal.png", new Color(0.92f, 0.88f, 0.84f), urpLit);
            BarkBirch  = CreateOrUpdateBarkMat("V34_Bark_Birch",  "BirchTree_Bark.png",  "BirchTree_Bark_Normal.png",  new Color(0.96f, 0.96f, 0.95f), urpLit);
            BarkMaple  = CreateOrUpdateBarkMat("V34_Bark_Maple",  "MapleTree_Bark.png",  "MapleTree_Bark_Normal.png",  new Color(0.92f, 0.86f, 0.80f), urpLit);
            BarkPine   = CreateOrUpdateBarkMat("V34_Bark_Pine",   "PineTree_Bark.png",   "PineTree_Bark_Normal.png",   new Color(0.88f, 0.82f, 0.78f), urpLit);
            BarkPalm   = CreateOrUpdateBarkMat("V34_Bark_Palm",   "PalmTree_Trunk.png",  "PalmTree_Trunk_Normal.png",  new Color(0.92f, 0.88f, 0.82f), urpLit);

            LeavesEmerald = CreateOrUpdateLeafMat("V34_Leaves_NormalEmerald", "NormalTree_Leaves.png", celFol,
                new Color(0.32f, 0.56f, 0.24f), new Color(0.16f, 0.36f, 0.18f), new Color(0.08f, 0.18f, 0.16f), new Color(0.56f, 0.74f, 0.34f), 0.042f);
            LeavesDeep = CreateOrUpdateLeafMat("V34_Leaves_NormalDeep", "NormalTree_Leaves_Dark.png", celFol,
                new Color(0.22f, 0.44f, 0.22f), new Color(0.11f, 0.28f, 0.17f), new Color(0.05f, 0.14f, 0.14f), new Color(0.42f, 0.62f, 0.34f), 0.042f);
            LeavesBirch = CreateOrUpdateLeafMat("V34_Leaves_Birch", "BirchTree_Leaves.png", celFol,
                new Color(0.46f, 0.64f, 0.24f), new Color(0.26f, 0.44f, 0.18f), new Color(0.12f, 0.24f, 0.14f), new Color(0.72f, 0.82f, 0.38f), 0.044f);
            LeavesAutumn = CreateOrUpdateLeafMat("V34_Leaves_Autumn", "MapleTree_Leaves.png", celFol,
                new Color(0.78f, 0.48f, 0.18f), new Color(0.56f, 0.28f, 0.13f), new Color(0.26f, 0.13f, 0.10f), new Color(0.94f, 0.68f, 0.30f), 0.044f);
            LeavesSakura = CreateOrUpdateLeafMat("V34_Leaves_Sakura", "MapleTree_Leaves_BW.png", celFol,
                new Color(0.64f, 0.36f, 0.44f), new Color(0.46f, 0.24f, 0.34f), new Color(0.26f, 0.14f, 0.22f), new Color(0.72f, 0.48f, 0.54f), 0.045f);
            LeavesPine = CreateOrUpdateLeafMat("V34_Leaves_Pine", "PineTree_Leaves.png", celFol,
                new Color(0.20f, 0.42f, 0.24f), new Color(0.10f, 0.26f, 0.18f), new Color(0.05f, 0.14f, 0.13f), new Color(0.38f, 0.60f, 0.36f), 0.032f);
            LeavesFrostPine = CreateOrUpdateLeafMat("V34_Leaves_FrostPine", "PineTree_Leaves.png", celFol,
                new Color(0.46f, 0.66f, 0.62f), new Color(0.22f, 0.42f, 0.44f), new Color(0.12f, 0.22f, 0.28f), new Color(0.82f, 0.92f, 0.96f), 0.030f);
            LeavesPalm = CreateOrUpdateLeafMat("V34_Leaves_Palm", "PalmTree_Leaves.png", celFol,
                new Color(0.36f, 0.60f, 0.24f), new Color(0.18f, 0.38f, 0.18f), new Color(0.09f, 0.20f, 0.14f), new Color(0.62f, 0.78f, 0.36f), 0.055f);
            LeavesBush = CreateOrUpdateLeafMat("V34_Leaves_Bush", "Bush_Leaves.png", celFol,
                new Color(0.36f, 0.58f, 0.22f), new Color(0.18f, 0.38f, 0.18f), new Color(0.09f, 0.20f, 0.18f), new Color(0.64f, 0.78f, 0.34f), 0.060f);

            // Multi-color flowers use URP/Lit AlphaClip so multi-hue petals preserve exact RGB colors!
            LeavesFlowers = CreateOrUpdateCutoutLitMat("V34_Leaves_Flowers", $"{NatureTex}/Flowers.png", Color.white, urpLit, 0.35f);

            RockDefault   = CreateOrUpdateBarkMat("V34_Rock_Default",   "Rocks.png",            null, Color.white, urpLit);
            RockDarkGreen = CreateOrUpdateBarkMat("V34_Rock_DarkGreen", "Rocks_Dark_Green.png", null, Color.white, urpLit);
            RockDesert    = CreateOrUpdateBarkMat("V34_Rock_Desert",    "Rocks_Desert.png",     null, Color.white, urpLit);
            RockRedDesert = CreateOrUpdateBarkMat("V34_Rock_RedDesert", "Rocks_Red_Desert.png", null, Color.white, urpLit);

            AssetDatabase.SaveAssets();
        }

        private static Material CreateOrUpdateBarkMat(string matName, string diffFile, string normFile, Color tint, Shader urpLit)
        {
            string p = $"{MatDir}/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(urpLit);
                AssetDatabase.CreateAsset(m, p);
            }
            else if (m.shader != urpLit) m.shader = urpLit;

            var diff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTex}/{diffFile}");
            var norm = !string.IsNullOrEmpty(normFile) ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTex}/{normFile}") : null;
            if (diff != null) m.SetTexture("_BaseMap", diff);
            if (norm != null)
            {
                m.SetTexture("_BumpMap", norm);
                m.SetFloat("_BumpScale", 1.15f);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateLeafMat(string matName, string leafFile, Shader folShader, Color lit, Color mid, Color shadow, Color rim, float wind)
        {
            string p = $"{MatDir}/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(folShader);
                AssetDatabase.CreateAsset(m, p);
            }
            else if (m.shader != folShader) m.shader = folShader;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTex}/{leafFile}");
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_LitColor")) m.SetColor("_LitColor", lit);
            if (m.HasProperty("_MidColor")) m.SetColor("_MidColor", mid);
            if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", shadow);
            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", rim);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", lit);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.56f);
            if (m.HasProperty("_NormalUpBias")) m.SetFloat("_NormalUpBias", 0.26f);
            if (m.HasProperty("_WindSpeed")) m.SetFloat("_WindSpeed", 1.35f);
            if (m.HasProperty("_WindStrength")) m.SetFloat("_WindStrength", wind);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateCutoutLitMat(string matName, string texPath, Color tint, Shader urpLit, float cutoff)
        {
            string p = $"{MatDir}/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(urpLit);
                AssetDatabase.CreateAsset(m, p);
            }
            else if (m.shader != urpLit) m.shader = urpLit;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", 1f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_Smoothness", 0.12f);
            m.renderQueue = (int)RenderQueue.AlphaTest;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void EnsureNatureMaterialsLoaded()
        {
            if (LeavesEmerald != null && BarkNormal != null) return;
            BuildNatureMaterials();
        }

        public static GameObject PlaceRealBiomeTree(Transform parent, Vector3 pos, float yaw, float requestedScale, Material legacyCanopyMat)
        {
            EnsureNatureMaterialsLoaded();

            int h = Mathf.Abs(Mathf.RoundToInt(pos.x * 13.7f) * 73856093 ^ Mathf.RoundToInt(pos.z * 19.3f) * 19349663);
            int var5 = (h % 5) + 1;
            int var10 = (h % 10) + 1;
            int roll = h % 100;

            BiomeId b = GameCatalog.GetBiome(pos);
            string legacyName = legacyCanopyMat != null ? legacyCanopyMat.name.ToLowerInvariant() : "";
            bool wantBlossom = legacyName.Contains("sakura") || legacyName.Contains("blossom");
            bool wantAutumn  = legacyName.Contains("autumn");
            bool wantJade    = legacyName.Contains("deep");

            string fbxName;
            Material barkMat = BarkNormal;
            Material leafMat = LeavesEmerald;

            if (wantBlossom || (b == BiomeId.BlossomValley && !wantAutumn))
            {
                fbxName = roll < 75 ? $"MapleTree_{var5}.fbx" : $"NormalTree_{var5}.fbx";
                barkMat = roll < 75 ? BarkMaple : BarkNormal;
                leafMat = LeavesSakura;
            }
            else if (b == BiomeId.SnowPeaks || b == BiomeId.GlacierCrown || b == BiomeId.AbyssalGlacier)
            {
                if (roll < 12)
                {
                    fbxName = $"DeadTree_{var10}.fbx";
                    barkMat = BarkPine;
                    leafMat = LeavesFrostPine;
                }
                else
                {
                    fbxName = $"PineTree_{var5}.fbx";
                    barkMat = BarkPine;
                    leafMat = (pos.y > 46f || roll < 60) ? LeavesFrostPine : LeavesPine;
                }
            }
            else if (b == BiomeId.CrimsonCaldera)
            {
                fbxName = $"DeadTree_{var10}.fbx";
                barkMat = BarkPine;
                leafMat = LeavesAutumn;
            }
            else if (b == BiomeId.ObsidianHighlands)
            {
                if (roll < 55)
                {
                    fbxName = $"DeadTree_{var10}.fbx";
                    barkMat = BarkPine;
                    leafMat = LeavesAutumn;
                }
                else
                {
                    fbxName = $"PineTree_{var5}.fbx";
                    barkMat = BarkPine;
                    leafMat = LeavesDeep;
                }
            }
            else if (b == BiomeId.AncientRuins || b == BiomeId.SunkenColossus)
            {
                if (roll < 38 && pos.z < -400f)
                {
                    fbxName = $"PalmTree_{var5}.fbx";
                    barkMat = BarkPalm;
                    leafMat = LeavesPalm;
                }
                else if (roll < 62)
                {
                    fbxName = $"DeadTree_{var10}.fbx";
                    barkMat = BarkNormal;
                    leafMat = LeavesAutumn;
                }
                else
                {
                    fbxName = $"NormalTree_{var5}.fbx";
                    barkMat = BarkNormal;
                    leafMat = LeavesAutumn;
                }
            }
            else if ((b == BiomeId.CelestialSea || b == BiomeId.MirrorSea || b == BiomeId.LanxiLake) && pos.y < GameCatalog.WaterLevel + 6.5f && roll < 42)
            {
                fbxName = roll < 22 ? $"BirchTree_{var5}.fbx" : $"NormalTree_{var5}.fbx";
                barkMat = roll < 22 ? BarkBirch : BarkNormal;
                leafMat = roll < 22 ? LeavesBirch : LeavesEmerald;
            }
            else if (wantAutumn || b == BiomeId.Dragonspine)
            {
                if (roll < 56 || wantAutumn)
                {
                    fbxName = $"MapleTree_{var5}.fbx";
                    barkMat = BarkMaple;
                    leafMat = LeavesAutumn;
                }
                else if (roll < 82)
                {
                    fbxName = $"BirchTree_{var5}.fbx";
                    barkMat = BarkBirch;
                    leafMat = LeavesBirch;
                }
                else
                {
                    fbxName = $"PineTree_{var5}.fbx";
                    barkMat = BarkPine;
                    leafMat = LeavesPine;
                }
            }
            else
            {
                // Lush mixed forest across EmeraldCanyon, GiantForest, GatePlaza, JadeSwordPeaks
                if (wantJade && roll < 52)
                {
                    fbxName = $"PineTree_{var5}.fbx";
                    barkMat = BarkPine;
                    leafMat = LeavesPine;
                }
                else if (roll < 36)
                {
                    fbxName = $"NormalTree_{var5}.fbx";
                    barkMat = BarkNormal;
                    leafMat = wantJade ? LeavesDeep : LeavesEmerald;
                }
                else if (roll < 64)
                {
                    fbxName = $"BirchTree_{var5}.fbx";
                    barkMat = BarkBirch;
                    leafMat = LeavesBirch;
                }
                else if (roll < 88)
                {
                    fbxName = $"PineTree_{var5}.fbx";
                    barkMat = BarkPine;
                    leafMat = LeavesPine;
                }
                else
                {
                    fbxName = $"MapleTree_{var5}.fbx";
                    barkMat = BarkMaple;
                    leafMat = (b == BiomeId.JadeSwordPeaks && roll < 94) ? LeavesSakura : LeavesAutumn;
                }
            }

            string fbxPath = $"{NatureFbx}/{fbxName}";
            var info = GetOrMeasurePrefab(fbxPath);
            if (info.prefab == null) return null;

            float baseH = info.validBounds ? Mathf.Max(0.25f, info.localBounds.size.y) : 5.0f;
            float targetH = Mathf.Clamp(requestedScale * 4.8f, 5.8f, 13.5f);
            float scale = targetH / baseH;
            float minY = info.validBounds ? info.localBounds.min.y : 0f;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(info.prefab);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = new Vector3(pos.x, pos.y - minY * scale - 0.10f, pos.z);
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            for (int ri = 0; ri < rends.Length; ri++)
            {
                var r = rends[ri];
                var mats = r.sharedMaterials;
                var assigned = new Material[mats.Length];
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    string mn = mats[mi] != null ? mats[mi].name.ToLowerInvariant() : "";
                    bool isLeaves = mn.Contains("leaf") || mn.Contains("leaves") || mn.Contains("foliage") || mn.Contains("canopy") || mn.Contains("needle");
                    bool isBark = mn.Contains("bark") || mn.Contains("trunk") || mn.Contains("wood");
                    if (!isLeaves && !isBark) isLeaves = (mi > 0);
                    assigned[mi] = isLeaves ? leafMat : barkMat;
                }
                r.sharedMaterials = assigned;
            }

            if (rends.Length > 0)
            {
                var lg = inst.GetComponent<LODGroup>();
                if (lg == null) lg = inst.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.013f, rends) });
                lg.RecalculateBounds();
            }

            // Trunk CapsuleCollider scaled properly in local space so PlayerCollider bumps cleanly
            float invScale = 1f / Mathf.Max(0.01f, scale);
            var cap = inst.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, minY + 2.6f * invScale, 0f);
            cap.radius = 0.34f * invScale;
            cap.height = 5.2f * invScale;
            inst.AddComponent<ChoppableTreeNode>();
            return inst;
        }

        public static GameObject PlaceRealBiomeBush(Transform parent, Vector3 pos, float yaw, float scale)
        {
            EnsureNatureMaterialsLoaded();
            int h = Mathf.Abs(Mathf.RoundToInt(pos.x * 31.1f) * 73856093 ^ Mathf.RoundToInt(pos.z * 17.9f) * 19349663);
            string[] picks =
            {
                $"{NatureFbx}/Bush.fbx",
                $"{NatureFbx}/Bush_Flowers.fbx",
                $"{NatureFbx}/Bush_Large.fbx",
                $"{NatureFbx}/Bush_Large_Flowers.fbx",
                $"{NatureFbx}/Flower_1_Clump.fbx",
                $"{NatureFbx}/Flower_2_Clump.fbx",
                $"{NatureFbx}/Flower_3_Clump.fbx",
                $"{NatureFbx}/Flower_4_Clump.fbx",
                $"{NatureFbx}/Flower_5_Clump.fbx",
                $"{NatureFbx}/Plant_Flowers.fbx"
            };
            string path = picks[h % picks.Length];
            bool isPureFlower = path.Contains("Flower_") || path.Contains("Plant_");

            var info = GetOrMeasurePrefab(path);
            if (info.prefab == null) return null;

            float baseH = info.validBounds ? Mathf.Max(0.15f, info.localBounds.size.y) : 1.0f;
            float targetH = isPureFlower ? Mathf.Clamp(scale * 0.55f, 0.35f, 0.85f) : Mathf.Clamp(scale * 1.15f, 0.75f, 1.85f);
            float fitScale = targetH / baseH;
            float minY = info.validBounds ? info.localBounds.min.y : 0f;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(info.prefab);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = new Vector3(pos.x, pos.y - minY * fitScale - 0.04f, pos.z);
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * fitScale;

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            for (int ri = 0; ri < rends.Length; ri++)
            {
                var r = rends[ri];
                r.shadowCastingMode = ShadowCastingMode.Off;
                var mats = r.sharedMaterials;
                var assigned = new Material[mats.Length];
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    string mn = mats[mi] != null ? mats[mi].name.ToLowerInvariant() : "";
                    bool isFlow = isPureFlower || mn.Contains("flower") || mn.Contains("petal");
                    assigned[mi] = isFlow ? LeavesFlowers : LeavesBush;
                }
                r.sharedMaterials = assigned;
            }
            if (rends.Length > 0)
            {
                var lg = inst.GetComponent<LODGroup>();
                if (lg == null) lg = inst.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.012f, rends) });
                lg.RecalculateBounds();
            }
            return inst;
        }

        // ==================== 2. UNIVERSAL MODEL FITTER & URP UPGRADER ====================
        private static float GetPreRotX(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return 0f;
            if (assetPath.IndexOf("/EasternShrine/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/MedievalVillage/Fair/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/RuinsAndCrystals/Crystal/", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 90f;
            }
            return 0f;
        }

        private static void StripExternalColliderProxies(GameObject inst)
        {
            if (inst == null) return;
            var toDestroy = new List<GameObject>();
            foreach (Transform tf in inst.GetComponentsInChildren<Transform>(true))
            {
                if (tf == null || tf == inst.transform) continue;
                if (tf.name.EndsWith("_collider", StringComparison.OrdinalIgnoreCase))
                    toDestroy.Add(tf.gameObject);
            }
            for (int i = 0; i < toDestroy.Count; i++)
            {
                if (toDestroy[i] != null) UnityEngine.Object.DestroyImmediate(toDestroy[i]);
            }
        }

        public static GameObject PlaceFittedModel(
            string assetPath, Transform parent, Vector3 localPos, float yawDeg,
            float targetHeight, float maxFootprintXZ, float sinkY,
            bool addCollider, bool useMeshCollider, bool castShadow,
            float lodCullRelH, Color? tintOverride = null)
        {
            var info = GetOrMeasurePrefab(assetPath);
            if (info.prefab == null) return null;

            float baseH = info.validBounds ? Mathf.Max(0.05f, info.localBounds.size.y) : 1.0f;
            float scale = targetHeight > 0f ? (targetHeight / baseH) : 1.0f;
            if (maxFootprintXZ > 0f && info.validBounds)
            {
                float maxXZ = Mathf.Max(info.localBounds.size.x, info.localBounds.size.z) * scale;
                if (maxXZ > maxFootprintXZ) scale *= (maxFootprintXZ / maxXZ);
            }

            float minY = info.validBounds ? info.localBounds.min.y : 0f;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(info.prefab);
            StripExternalColliderProxies(inst);

            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = new Vector3(localPos.x, localPos.y - minY * scale - sinkY, localPos.z);
            inst.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(info.preRotX, 0f, 0f);
            inst.transform.localScale = Vector3.one * scale;

            if (assetPath.IndexOf("/PolyHaven/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/Models/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/TownProps/", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                bool isFoliage = assetPath.ToLowerInvariant().Contains("shrub");
                PhotogrammetryAssetPostprocessor.ApplyPhotogrammetryURPMaterials(inst, assetPath, isFoliage);
                if (tintOverride.HasValue)
                    TintMaterialsCached(inst, assetPath, tintOverride.Value);
            }
            else if (assetPath.IndexOf("/Nature/FBX/", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                EnsureNatureMaterialsLoaded();
                string lowerPath = assetPath.ToLowerInvariant();
                bool isRock = lowerPath.Contains("rock_") || lowerPath.Contains("boulder");
                bool isDeadTree = lowerPath.Contains("deadtree");
                bool isPureFlower = lowerPath.Contains("flower_") || lowerPath.Contains("plant_");

                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    var mats = r.sharedMaterials;
                    var assigned = new Material[mats.Length];
                    for (int mi = 0; mi < mats.Length; mi++)
                    {
                        string mn = mats[mi] != null ? mats[mi].name.ToLowerInvariant() : "";
                        if (isRock)
                        {
                            assigned[mi] = RockDefault != null ? RockDefault : BarkNormal;
                        }
                        else if (isDeadTree)
                        {
                            assigned[mi] = BarkNormal;
                        }
                        else if (mn.Contains("bark") || mn.Contains("trunk") || mn.Contains("wood"))
                        {
                            assigned[mi] = lowerPath.Contains("birch") ? BarkBirch
                                         : lowerPath.Contains("maple") ? BarkMaple
                                         : lowerPath.Contains("pine")  ? BarkPine
                                         : BarkNormal;
                        }
                        else
                        {
                            bool isFlow = isPureFlower || mn.Contains("flower") || mn.Contains("petal");
                            assigned[mi] = isFlow ? LeavesFlowers : LeavesBush;
                        }

                        if (tintOverride.HasValue && assigned[mi] != null)
                        {
                            var mCopy = new Material(assigned[mi]);
                            if (mCopy.HasProperty("_BaseColor")) mCopy.SetColor("_BaseColor", tintOverride.Value);
                            mCopy.color = tintOverride.Value;
                            assigned[mi] = mCopy;
                        }
                    }
                    r.sharedMaterials = assigned;
                }
            }
            else
            {
                FixMaterialsForURP(inst, assetPath, tintOverride);
            }

            foreach (var anim in inst.GetComponentsInChildren<Animator>(true))
            {
                if (anim != null) anim.cullingMode = AnimatorCullingMode.CullCompletely;
            }

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                rends[i].shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }

            if (lodCullRelH > 0f && rends.Length > 0)
            {
                var lg = inst.GetComponent<LODGroup>();
                if (lg == null) lg = inst.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(lodCullRelH, rends) });
                lg.RecalculateBounds();
            }

            if (addCollider)
            {
                bool forceMeshForSpecial = useMeshCollider || ShouldUseExactMeshCollider(assetPath, inst);
                if (forceMeshForSpecial)
                {
                    bool added = false;
                    foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf == null || mf.sharedMesh == null || mf.sharedMesh.vertexCount < 3) continue;
                        if (mf.gameObject.GetComponent<Collider>() != null) continue;
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        added = true;
                    }
                    if (!added) ZhongshengWorldBuilder.AddBoundsBoxCollider(inst);
                }
                else
                {
                    ZhongshengWorldBuilder.AddBoundsBoxCollider(inst);
                }
            }

            return inst;
        }

        private static Material GetOrCreateToriiMat(string key, string texPath, string normPath, Color col, float smooth, float metal, Color? emission = null)
        {
            if (_matCache.TryGetValue(key, out var cached) && cached != null) return cached;
            string p = $"{MatDir}/{key}.mat";
            cached = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (cached == null)
            {
                if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
                cached = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
                if (!string.IsNullOrEmpty(texPath))
                {
                    var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                    if (diff != null) cached.SetTexture("_BaseMap", diff);
                }
                if (!string.IsNullOrEmpty(normPath))
                {
                    var norm = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                    if (norm != null) { cached.SetTexture("_BumpMap", norm); cached.SetFloat("_BumpScale", 0.9f); cached.EnableKeyword("_NORMALMAP"); }
                }
                cached.SetColor("_BaseColor", col);
                cached.SetFloat("_Smoothness", smooth);
                cached.SetFloat("_Metallic", metal);
                if (emission.HasValue)
                {
                    cached.EnableKeyword("_EMISSION");
                    cached.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    cached.SetColor("_EmissionColor", emission.Value);
                }
                AssetDatabase.CreateAsset(cached, p);
            }
            _matCache[key] = cached;
            return cached;
        }

        private static GameObject AddStructurePart(Transform parent, List<Renderer> rends, string n, PrimitiveType pt, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool addCol)
        {
            var p = GameObject.CreatePrimitive(pt);
            p.name = n;
            if (!addCol) UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localRotation = rot;
            p.transform.localScale = scale;
            var mr = p.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            rends.Add(mr);
            return p;
        }

        public static GameObject BuildCleanVermilionTorii(Transform parent, Vector3 localPos, float yawDeg, float height, float width)
        {
            var vermilionMat = GetOrCreateToriiMat("V38_Torii_Vermilion", "Assets/Art/Textures/Town/wood_diff.jpg", "Assets/Art/Textures/Town/wood_nor.jpg", new Color(0.76f, 0.20f, 0.14f, 1f), 0.24f, 0f);
            var roofMat      = GetOrCreateToriiMat("V38_Torii_SlateRoof", "Assets/Art/Textures/Town/roof_diff.jpg", "Assets/Art/Textures/Town/roof_nor.jpg", new Color(0.24f, 0.27f, 0.34f, 1f), 0.22f, 0f);
            var stoneMat     = GetOrCreateToriiMat("V38_Torii_StoneBase", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.56f, 0.54f, 0.52f, 1f), 0.14f, 0f);
            var tabletMat    = GetOrCreateToriiMat("V38_Torii_TabletGold", "Assets/Art/Textures/Town/wood_diff.jpg", "Assets/Art/Textures/Town/wood_nor.jpg", new Color(0.22f, 0.14f, 0.10f, 1f), 0.30f, 0f);

            var root = new GameObject("Eastern_Vermilion_Torii");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            var rends = new List<Renderer>(12);
            float colX = width * 0.42f;
            float colR = Mathf.Max(0.16f, width * 0.055f);
            float baseH = Mathf.Clamp(height * 0.11f, 0.45f, 1.05f);
            float pilH = height * 0.88f;

            foreach (float side in new[] { -1f, 1f })
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * colX;
                AddStructurePart(root.transform, rends, $"ToriiStoneBase_{tag}", PrimitiveType.Cylinder, new Vector3(x, baseH * 0.45f, 0f), new Vector3(colR * 2.85f, baseH * 0.5f, colR * 2.85f), Quaternion.identity, stoneMat, false);
                AddStructurePart(root.transform, rends, $"ToriiPillar_{tag}", PrimitiveType.Cylinder, new Vector3(x, pilH * 0.5f, 0f), new Vector3(colR * 2.0f, pilH * 0.5f, colR * 2.0f), Quaternion.identity, vermilionMat, true);
            }

            AddStructurePart(root.transform, rends, "ToriiBeam_Nuki", PrimitiveType.Cube, new Vector3(0f, height * 0.76f, 0f), new Vector3(width * 1.16f, colR * 1.15f, colR * 1.25f), Quaternion.identity, vermilionMat, false);
            AddStructurePart(root.transform, rends, "ToriiTablet", PrimitiveType.Cube, new Vector3(0f, height * 0.84f, 0f), new Vector3(colR * 2.2f, height * 0.14f, colR * 1.6f), Quaternion.identity, tabletMat, false);
            AddStructurePart(root.transform, rends, "ToriiBeam_Shimaki", PrimitiveType.Cube, new Vector3(0f, height * 0.91f, 0f), new Vector3(width * 1.24f, colR * 1.35f, colR * 1.75f), Quaternion.identity, vermilionMat, false);
            AddStructurePart(root.transform, rends, "ToriiRoof_Kasagi", PrimitiveType.Cube, new Vector3(0f, height * 0.96f, 0f), new Vector3(width * 1.30f, colR * 1.10f, colR * 2.40f), Quaternion.identity, roofMat, false);

            foreach (float side in new[] { -1f, 1f })
            {
                AddStructurePart(root.transform, rends, $"ToriiEaveTip_{side}", PrimitiveType.Cube,
                    new Vector3(side * (width * 0.68f), height * 0.975f, 0f),
                    new Vector3(width * 0.16f, colR * 1.05f, colR * 2.42f),
                    Quaternion.Euler(0f, 0f, side * 12f), roofMat, false);
            }

            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(0.006f, rends.ToArray()) });
            lg.RecalculateBounds();
            return root;
        }

        public static GameObject BuildCleanStoneLantern(Transform parent, Vector3 localPos, float yawDeg, float height = 2.4f)
        {
            var stoneMat = GetOrCreateToriiMat("V38_Torii_StoneBase", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.56f, 0.54f, 0.52f, 1f), 0.14f, 0f);
            var roofMat  = GetOrCreateToriiMat("V38_Torii_SlateRoof", "Assets/Art/Textures/Town/roof_diff.jpg", "Assets/Art/Textures/Town/roof_nor.jpg", new Color(0.24f, 0.27f, 0.34f, 1f), 0.22f, 0f);
            var glowMat  = GetOrCreateToriiMat("V39_Torii_LanternGlow", null, null, new Color(1.0f, 0.80f, 0.38f, 1f), 0.25f, 0f, new Color(1.8f, 1.15f, 0.38f));

            var root = new GameObject("Eastern_Stone_Lantern");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            root.transform.localScale = Vector3.one * (height / 2.4f);

            var rends = new List<Renderer>(12);
            AddStructurePart(root.transform, rends, "BasePlinth", PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.76f, 0.24f, 0.76f), Quaternion.identity, stoneMat, true);
            AddStructurePart(root.transform, rends, "Shaft", PrimitiveType.Cylinder, new Vector3(0f, 0.82f, 0f), new Vector3(0.30f, 0.58f, 0.30f), Quaternion.identity, stoneMat, true);
            AddStructurePart(root.transform, rends, "Chudai", PrimitiveType.Cube, new Vector3(0f, 1.44f, 0f), new Vector3(0.68f, 0.14f, 0.68f), Quaternion.identity, stoneMat, false);
            AddStructurePart(root.transform, rends, "HibukuroCore", PrimitiveType.Cube, new Vector3(0f, 1.72f, 0f), new Vector3(0.40f, 0.42f, 0.40f), Quaternion.identity, glowMat, false);

            foreach (float cx in new[] { -0.19f, 0.19f })
                foreach (float cz in new[] { -0.19f, 0.19f })
                    AddStructurePart(root.transform, rends, $"Mullion_{cx}_{cz}", PrimitiveType.Cube, new Vector3(cx, 1.72f, cz), new Vector3(0.08f, 0.45f, 0.08f), Quaternion.identity, stoneMat, false);

            AddStructurePart(root.transform, rends, "KasaEaveLower", PrimitiveType.Cube, new Vector3(0f, 2.00f, 0f), new Vector3(1.02f, 0.16f, 1.02f), Quaternion.identity, roofMat, false);
            AddStructurePart(root.transform, rends, "KasaEaveUpper", PrimitiveType.Cube, new Vector3(0f, 2.13f, 0f), new Vector3(0.68f, 0.14f, 0.68f), Quaternion.identity, roofMat, false);
            AddStructurePart(root.transform, rends, "HojuFinial", PrimitiveType.Sphere, new Vector3(0f, 2.30f, 0f), new Vector3(0.22f, 0.24f, 0.22f), Quaternion.identity, stoneMat, false);

            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(0.01f, rends.ToArray()) });
            lg.RecalculateBounds();
            return root;
        }

        public static GameObject BuildCleanEasternShrinePavilion(Transform parent, Vector3 localPos, float yawDeg, float scale = 1.0f)
        {
            var stoneMat      = GetOrCreateToriiMat("V38_Torii_StoneBase", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.56f, 0.54f, 0.52f, 1f), 0.14f, 0f);
            var darkStoneMat  = GetOrCreateToriiMat("V39_Eastern_DarkStone", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.36f, 0.36f, 0.38f, 1f), 0.18f, 0f);
            var vermilionMat  = GetOrCreateToriiMat("V38_Torii_Vermilion", "Assets/Art/Textures/Town/wood_diff.jpg", "Assets/Art/Textures/Town/wood_nor.jpg", new Color(0.76f, 0.20f, 0.14f, 1f), 0.24f, 0f);
            var plasterMat    = GetOrCreateToriiMat("V39_Eastern_Plaster", "Assets/Art/Textures/Town/plaster_diff.jpg", "Assets/Art/Textures/Town/plaster_nor.jpg", new Color(0.88f, 0.85f, 0.78f, 1f), 0.10f, 0f);
            var darkTimberMat = GetOrCreateToriiMat("V39_Eastern_DarkTimber", "Assets/Art/Textures/Town/wood_diff.jpg", "Assets/Art/Textures/Town/wood_nor.jpg", new Color(0.26f, 0.16f, 0.11f, 1f), 0.22f, 0f);
            var slateMat      = GetOrCreateToriiMat("V38_Torii_SlateRoof", "Assets/Art/Textures/Town/roof_diff.jpg", "Assets/Art/Textures/Town/roof_nor.jpg", new Color(0.24f, 0.27f, 0.34f, 1f), 0.22f, 0f);
            var glowMat       = GetOrCreateToriiMat("V39_Torii_LanternGlow", null, null, new Color(1.0f, 0.80f, 0.38f, 1f), 0.25f, 0f, new Color(1.4f, 0.90f, 0.30f));
            var goldMat       = GetOrCreateToriiMat("V39_Torii_GoldFinial", null, null, new Color(0.45f, 0.35f, 0.20f, 1f), 0.40f, 0.62f, Color.black);

            var root = new GameObject("Eastern_Shrine_Pavilion");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            root.transform.localScale = Vector3.one * scale;

            var rends = new List<Renderer>(64);

            // Two-tier stone terrace + 6 front steps descending -Z
            AddStructurePart(root.transform, rends, "Terrace_Lower", PrimitiveType.Cube, new Vector3(0f, 0.475f, 0f), new Vector3(11.2f, 0.95f, 9.6f), Quaternion.identity, darkStoneMat, true);
            AddStructurePart(root.transform, rends, "Terrace_Upper", PrimitiveType.Cube, new Vector3(0f, 1.275f, 0f), new Vector3(9.6f, 0.65f, 8.0f), Quaternion.identity, stoneMat, true);
            for (int st = 0; st < 6; st++)
            {
                float sz = -4.25f - st * 0.42f;
                float sy = 1.44f - st * 0.26f;
                AddStructurePart(root.transform, rends, $"FrontStep_{st}", PrimitiveType.Cube, new Vector3(0f, sy * 0.5f, sz), new Vector3(3.6f, sy, 0.48f), Quaternion.identity, stoneMat, true);
            }

            // 8 Vermilion colonnade pillars framing perimeter
            float[] colXs = { -4.1f, -1.5f, 1.5f, 4.1f };
            float[] colZs = { -3.3f, 3.3f };
            foreach (float cx in colXs)
            {
                foreach (float cz in colZs)
                {
                    AddStructurePart(root.transform, rends, $"ColPlinth_{cx}_{cz}", PrimitiveType.Cylinder, new Vector3(cx, 1.70f, cz), new Vector3(0.56f, 0.12f, 0.56f), Quaternion.identity, stoneMat, false);
                    AddStructurePart(root.transform, rends, $"Col_{cx}_{cz}", PrimitiveType.Cylinder, new Vector3(cx, 3.45f, cz), new Vector3(0.38f, 1.85f, 0.38f), Quaternion.identity, vermilionMat, true);
                }
            }

            // Inner plaster sanctuary + dark timber framing & glowing shoji window bays
            AddStructurePart(root.transform, rends, "SanctuaryCore", PrimitiveType.Cube, new Vector3(0f, 3.40f, 0f), new Vector3(6.8f, 3.6f, 5.4f), Quaternion.identity, plasterMat, true);
            foreach (float px in new[] { -3.42f, 3.42f })
                foreach (float pz in new[] { -2.72f, 2.72f })
                    AddStructurePart(root.transform, rends, $"CornerTimber_{px}_{pz}", PrimitiveType.Cube, new Vector3(px, 3.45f, pz), new Vector3(0.28f, 3.7f, 0.28f), Quaternion.identity, darkTimberMat, false);

            AddStructurePart(root.transform, rends, "FrontLintel", PrimitiveType.Cube, new Vector3(0f, 4.75f, -2.74f), new Vector3(6.9f, 0.24f, 0.20f), Quaternion.identity, darkTimberMat, false);
            foreach (float wx in new[] { -2.05f, 0f, 2.05f })
            {
                AddStructurePart(root.transform, rends, $"FrontShoji_{wx}", PrimitiveType.Cube, new Vector3(wx, 3.25f, -2.73f), new Vector3(1.15f, 1.85f, 0.08f), Quaternion.identity, glowMat, false);
                AddStructurePart(root.transform, rends, $"FrontShojiFrame_{wx}", PrimitiveType.Cube, new Vector3(wx, 3.25f, -2.76f), new Vector3(0.08f, 1.88f, 0.06f), Quaternion.identity, darkTimberMat, false);
            }
            foreach (float sx in new[] { -3.43f, 3.43f })
                foreach (float sz in new[] { -1.25f, 1.25f })
                    AddStructurePart(root.transform, rends, $"SideShoji_{sx}_{sz}", PrimitiveType.Cube, new Vector3(sx, 3.25f, sz), new Vector3(0.08f, 1.65f, 1.15f), Quaternion.identity, glowMat, false);

            // Classical Chinese timber lattice mullions, terrace veranda balustrade & Dougong eaves corbels!
            foreach (float lx in new[] { -2.85f, -1.15f, 1.15f, 2.85f })
                AddStructurePart(root.transform, rends, $"FrontTimberStud_{lx}", PrimitiveType.Cube, new Vector3(lx, 3.40f, -2.75f), new Vector3(0.14f, 3.55f, 0.14f), Quaternion.identity, darkTimberMat, false);
            foreach (float sx in new[] { -3.44f, 3.44f })
                AddStructurePart(root.transform, rends, $"SideMidBeam_{sx}", PrimitiveType.Cube, new Vector3(sx, 4.45f, 0f), new Vector3(0.16f, 0.22f, 5.5f), Quaternion.identity, darkTimberMat, false);
            foreach (float sideX in new[] { -4.45f, 4.45f })
                AddStructurePart(root.transform, rends, $"BalustradeSide_{sideX}", PrimitiveType.Cube, new Vector3(sideX, 1.98f, 0f), new Vector3(0.14f, 0.14f, 7.2f), Quaternion.identity, vermilionMat, false);
            foreach (float bx in new[] { -3.1f, 3.1f })
                AddStructurePart(root.transform, rends, $"BalustradeFront_{bx}", PrimitiveType.Cube, new Vector3(bx, 1.98f, -3.72f), new Vector3(2.6f, 0.14f, 0.14f), Quaternion.identity, vermilionMat, false);
            for (int dg = -3; dg <= 3; dg++)
            {
                AddStructurePart(root.transform, rends, $"LowerDougong_{dg}", PrimitiveType.Cube, new Vector3(dg * 1.45f, 5.15f, -3.95f), new Vector3(0.32f, 0.28f, 0.65f), Quaternion.identity, darkTimberMat, false);
                AddStructurePart(root.transform, rends, $"UpperDougong_{dg}", PrimitiveType.Cube, new Vector3(dg * 1.05f, 7.52f, -3.05f), new Vector3(0.26f, 0.22f, 0.52f), Quaternion.identity, darkTimberMat, false);
            }

            // Lower wide hipped slate pagoda roof + vermilion rafters & upswept corner wings
            AddStructurePart(root.transform, rends, "LowerRafterFascia", PrimitiveType.Cube, new Vector3(0f, 5.32f, 0f), new Vector3(11.4f, 0.28f, 9.6f), Quaternion.identity, vermilionMat, false);
            AddStructurePart(root.transform, rends, "LowerRoofDeck", PrimitiveType.Cube, new Vector3(0f, 5.64f, 0f), new Vector3(12.2f, 0.36f, 10.4f), Quaternion.identity, slateMat, false);
            AddStructurePart(root.transform, rends, "LowerEaveFront", PrimitiveType.Cube, new Vector3(0f, 5.65f, -4.65f), new Vector3(12.8f, 0.24f, 2.1f), Quaternion.Euler(16f, 0f, 0f), slateMat, false);
            AddStructurePart(root.transform, rends, "LowerEaveBack", PrimitiveType.Cube, new Vector3(0f, 5.65f, 4.65f), new Vector3(12.8f, 0.24f, 2.1f), Quaternion.Euler(-16f, 0f, 0f), slateMat, false);
            AddStructurePart(root.transform, rends, "LowerEaveLeft", PrimitiveType.Cube, new Vector3(-5.55f, 5.65f, 0f), new Vector3(2.1f, 0.24f, 11.0f), Quaternion.Euler(0f, 0f, -16f), slateMat, false);
            AddStructurePart(root.transform, rends, "LowerEaveRight", PrimitiveType.Cube, new Vector3(5.55f, 5.65f, 0f), new Vector3(2.1f, 0.24f, 11.0f), Quaternion.Euler(0f, 0f, 16f), slateMat, false);
            foreach (float cx in new[] { -6.15f, 6.15f })
                foreach (float cz in new[] { -5.15f, 5.15f })
                    AddStructurePart(root.transform, rends, $"LowerHorn_{cx}_{cz}", PrimitiveType.Cube, new Vector3(cx, 5.90f, cz), new Vector3(1.1f, 0.22f, 1.1f), Quaternion.Euler(cz < 0 ? -16f : 16f, 0f, cx < 0 ? 16f : -16f), slateMat, false);

            // Upper clerestory tier & upper hipped pagoda roof + golden finial
            AddStructurePart(root.transform, rends, "UpperClerestory", PrimitiveType.Cube, new Vector3(0f, 6.75f, 0f), new Vector3(7.4f, 1.9f, 5.8f), Quaternion.identity, plasterMat, false);
            foreach (float ux in new[] { -2.4f, 0f, 2.4f })
                AddStructurePart(root.transform, rends, $"UpperFrontStud_{ux}", PrimitiveType.Cube, new Vector3(ux, 6.75f, -2.93f), new Vector3(0.18f, 1.85f, 0.12f), Quaternion.identity, darkTimberMat, false);
            AddStructurePart(root.transform, rends, "UpperFrontRail", PrimitiveType.Cube, new Vector3(0f, 6.95f, -2.93f), new Vector3(7.45f, 0.16f, 0.12f), Quaternion.identity, darkTimberMat, false);
            AddStructurePart(root.transform, rends, "UpperVermilionTrim", PrimitiveType.Cube, new Vector3(0f, 7.68f, 0f), new Vector3(8.0f, 0.24f, 6.4f), Quaternion.identity, vermilionMat, false);
            AddStructurePart(root.transform, rends, "UpperRoofDeck", PrimitiveType.Cube, new Vector3(0f, 8.05f, 0f), new Vector3(9.0f, 0.36f, 7.4f), Quaternion.identity, slateMat, false);
            AddStructurePart(root.transform, rends, "UpperEaveFront", PrimitiveType.Cube, new Vector3(0f, 8.05f, -3.25f), new Vector3(9.5f, 0.22f, 1.7f), Quaternion.Euler(18f, 0f, 0f), slateMat, false);
            AddStructurePart(root.transform, rends, "UpperEaveBack", PrimitiveType.Cube, new Vector3(0f, 8.05f, 3.25f), new Vector3(9.5f, 0.22f, 1.7f), Quaternion.Euler(-18f, 0f, 0f), slateMat, false);
            AddStructurePart(root.transform, rends, "UpperEaveLeft", PrimitiveType.Cube, new Vector3(-4.05f, 8.05f, 0f), new Vector3(1.7f, 0.22f, 7.9f), Quaternion.Euler(0f, 0f, -18f), slateMat, false);
            AddStructurePart(root.transform, rends, "UpperEaveRight", PrimitiveType.Cube, new Vector3(4.05f, 8.05f, 0f), new Vector3(1.7f, 0.22f, 7.9f), Quaternion.Euler(0f, 0f, 18f), slateMat, false);
            AddStructurePart(root.transform, rends, "UpperRoofCrown", PrimitiveType.Cube, new Vector3(0f, 8.48f, 0f), new Vector3(5.6f, 0.55f, 4.2f), Quaternion.identity, slateMat, false);
            AddStructurePart(root.transform, rends, "RoofRidgeGold", PrimitiveType.Cube, new Vector3(0f, 8.84f, 0f), new Vector3(5.8f, 0.26f, 0.34f), Quaternion.identity, goldMat, false);
            AddStructurePart(root.transform, rends, "FinialLotus", PrimitiveType.Cylinder, new Vector3(0f, 9.15f, 0f), new Vector3(0.85f, 0.22f, 0.85f), Quaternion.identity, goldMat, false);
            AddStructurePart(root.transform, rends, "FinialSpire", PrimitiveType.Cylinder, new Vector3(0f, 9.80f, 0f), new Vector3(0.28f, 0.60f, 0.28f), Quaternion.identity, goldMat, false);
            AddStructurePart(root.transform, rends, "FinialOrb", PrimitiveType.Sphere, new Vector3(0f, 10.45f, 0f), new Vector3(0.42f, 0.42f, 0.42f), Quaternion.identity, goldMat, false);

            var ptGo = new GameObject("ShrineWarmInteriorLight");
            ptGo.transform.SetParent(root.transform, false);
            ptGo.transform.localPosition = new Vector3(0f, 3.8f, -1.8f);
            var pt = ptGo.AddComponent<Light>();
            pt.type = LightType.Point; pt.color = new Color(1.0f, 0.78f, 0.36f); pt.intensity = 6f; pt.range = 14f; pt.shadows = LightShadows.None;

            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(0.004f, rends.ToArray()) });
            lg.RecalculateBounds();
            return root;
        }

        public static GameObject BuildJadeSwordMonolith(Transform parent, Vector3 localPos, float yawDeg, float height = 14.5f)
        {
            var darkStoneMat = GetOrCreateToriiMat("V39_Eastern_DarkStone", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.36f, 0.36f, 0.38f, 1f), 0.18f, 0f);
            var stoneMat     = GetOrCreateToriiMat("V38_Torii_StoneBase", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.56f, 0.54f, 0.52f, 1f), 0.14f, 0f);
            var jadeMat      = GetOrCreateToriiMat("V39_JadeSword_Blade", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.20f, 0.42f, 0.38f, 1f), 0.42f, 0.12f, new Color(0.05f, 0.18f, 0.16f));
            var goldMat      = GetOrCreateToriiMat("V39_Torii_GoldFinial", null, null, new Color(0.66f, 0.52f, 0.24f, 1f), 0.48f, 0.38f, new Color(0.08f, 0.05f, 0.01f));
            var bronzeMat    = GetOrCreateToriiMat("V39_Eastern_DarkTimber", "Assets/Art/Textures/Town/wood_diff.jpg", "Assets/Art/Textures/Town/wood_nor.jpg", new Color(0.26f, 0.16f, 0.11f, 1f), 0.22f, 0f);

            var root = new GameObject("Eastern_JadeSword_Monolith");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            root.transform.localScale = Vector3.one * (height / 14.5f);

            var rends = new List<Renderer>(18);
            AddStructurePart(root.transform, rends, "Pedestal_Lower", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(6.4f, 0.7f, 6.4f), Quaternion.identity, darkStoneMat, true);
            AddStructurePart(root.transform, rends, "Pedestal_Upper", PrimitiveType.Cube, new Vector3(0f, 1.00f, 0f), new Vector3(4.4f, 0.6f, 4.4f), Quaternion.identity, stoneMat, true);
            AddStructurePart(root.transform, rends, "SwordSocket", PrimitiveType.Cube, new Vector3(0f, 1.70f, 0f), new Vector3(2.2f, 0.8f, 2.2f), Quaternion.identity, darkStoneMat, true);

            // Blade plunged into altar socket (tip points down or sky-ward hilt skyward)
            AddStructurePart(root.transform, rends, "JadeBlade_Core", PrimitiveType.Cube, new Vector3(0f, 7.05f, 0f), new Vector3(1.18f, 10.2f, 0.34f), Quaternion.identity, jadeMat, true);
            AddStructurePart(root.transform, rends, "JadeBlade_Ridge", PrimitiveType.Cube, new Vector3(0f, 7.05f, 0f), new Vector3(0.46f, 10.3f, 0.56f), Quaternion.identity, goldMat, false);
            AddStructurePart(root.transform, rends, "JadeBlade_PointBase", PrimitiveType.Cube, new Vector3(0f, 2.15f, 0f), new Vector3(0.84f, 0.9f, 0.30f), Quaternion.identity, jadeMat, false);

            // Winged gold crossguard & wrapped hilt at top
            AddStructurePart(root.transform, rends, "Crossguard_Bar", PrimitiveType.Cube, new Vector3(0f, 12.25f, 0f), new Vector3(3.6f, 0.44f, 0.72f), Quaternion.identity, goldMat, false);
            foreach (float side in new[] { -1f, 1f })
                AddStructurePart(root.transform, rends, $"CrossguardWing_{side}", PrimitiveType.Cube, new Vector3(side * 2.0f, 12.50f, 0f), new Vector3(1.1f, 0.34f, 0.58f), Quaternion.Euler(0f, 0f, side * 24f), goldMat, false);
            AddStructurePart(root.transform, rends, "Hilt_Grip", PrimitiveType.Cylinder, new Vector3(0f, 13.15f, 0f), new Vector3(0.38f, 0.78f, 0.38f), Quaternion.identity, bronzeMat, false);
            AddStructurePart(root.transform, rends, "Pommel_GoldRing", PrimitiveType.Cylinder, new Vector3(0f, 14.00f, 0f), new Vector3(0.62f, 0.16f, 0.62f), Quaternion.identity, goldMat, false);
            AddStructurePart(root.transform, rends, "Pommel_JadeCrystal", PrimitiveType.Sphere, new Vector3(0f, 14.35f, 0f), new Vector3(0.56f, 0.68f, 0.56f), Quaternion.identity, jadeMat, false);

            // Volcanic rock sanctuary ring, 4 carved spirit-seal stone pillars & rising cyan spirit aura!
            for (int r = 0; r < 6; r++)
            {
                float ang = r * (Mathf.PI * 2f / 6f) + 0.35f;
                float rad = 3.8f + (r % 2) * 1.1f;
                ZhongshengWorldBuilder.PlaceOptimizedBoulder("Assets/Art/Models/boulder_01/boulder_01.fbx",
                    root.transform, new Vector3(Mathf.Cos(ang) * rad, -0.15f, Mathf.Sin(ang) * rad),
                    Quaternion.Euler(0f, r * 58f, 0f), 1.15f + (r % 2) * 0.35f);
            }
            foreach (float px in new[] { -4.2f, 4.2f })
                foreach (float pz in new[] { -4.2f, 4.2f })
                {
                    AddStructurePart(root.transform, rends, $"SealPillar_{px}_{pz}", PrimitiveType.Cube, new Vector3(px, 1.85f, pz), new Vector3(0.68f, 3.7f, 0.68f), Quaternion.identity, darkStoneMat, true);
                    AddStructurePart(root.transform, rends, $"SealCap_{px}_{pz}", PrimitiveType.Cube, new Vector3(px, 3.85f, pz), new Vector3(0.88f, 0.28f, 0.88f), Quaternion.identity, jadeMat, false);
                }
            ZhongshengWorldBuilder.AddSoftParticles(root.transform, new Vector3(0f, 2.2f, 0f), new Color(0.28f, 0.92f, 0.84f), 2.4f, 16f);

            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(0.004f, rends.ToArray()) });
            lg.RecalculateBounds();
            return root;
        }

        private static bool ShouldUseExactMeshCollider(string assetPath, GameObject inst)
        {
            if (IsCrystalOrObeliskMeshOnRoot(inst)) return true;
            if (string.IsNullOrEmpty(assetPath)) return false;
            string[] exactMeshKeywords =
            {
                "entrance", "arch", "gate", "bridge", "well", "marketstand", "gazebo", "torii",
                "house_", "bell_tower", "watchtower", "pointytower", "towncenter", "wonder_",
                "castle", "stair", "column", "podium", "statue", "cauldron", "ship", "boat",
                "tabern", "booth_", "fair_", "bellstructure", "mainaltar", "dragon", "portal",
                "wallbricks", "squaretowerbricks"
            };
            for (int i = 0; i < exactMeshKeywords.Length; i++)
            {
                if (assetPath.IndexOf(exactMeshKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static bool IsCrystalOrObeliskMeshOnRoot(GameObject inst)
        {
            var mf = inst.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            string mn = mf.sharedMesh.name;
            return mn.Contains("Pyramid") || mn.Contains("Crystal") || mn.Contains("Obelisk") || mn.Contains("Cylinder");
        }

        private static CachedPrefabInfo GetOrMeasurePrefab(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return default;
            if (_prefabCache.TryGetValue(assetPath, out var cached)) return cached;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            float preRotX = GetPreRotX(assetPath);
            var info = new CachedPrefabInfo { prefab = prefab, preRotX = preRotX };
            if (prefab != null)
            {
                info.validBounds = TryComputeHierarchyLocalBounds(prefab, out info.localBounds, preRotX);
            }
            _prefabCache[assetPath] = info;
            return info;
        }

        public static bool TryComputeHierarchyLocalBounds(GameObject prefabOrInst, out Bounds localBounds, float preRotX = 0f)
        {
            localBounds = default;
            bool has = false;
            Matrix4x4 rotPre = preRotX != 0f ? Matrix4x4.Rotate(Quaternion.Euler(preRotX, 0f, 0f)) : Matrix4x4.identity;
            Matrix4x4 rootInv = rotPre * prefabOrInst.transform.worldToLocalMatrix;

            foreach (var mf in prefabOrInst.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                if (mf.name.EndsWith("_collider", StringComparison.OrdinalIgnoreCase)) continue;
                EncapsulateMeshBounds(ref localBounds, ref has, mf.sharedMesh.bounds, rootInv * mf.transform.localToWorldMatrix);
            }
            foreach (var smr in prefabOrInst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr == null || smr.sharedMesh == null) continue;
                if (smr.name.EndsWith("_collider", StringComparison.OrdinalIgnoreCase)) continue;
                EncapsulateMeshBounds(ref localBounds, ref has, smr.sharedMesh.bounds, rootInv * smr.transform.localToWorldMatrix);
            }
            return has;
        }

        private static void EncapsulateMeshBounds(ref Bounds acc, ref bool has, Bounds mb, Matrix4x4 m)
        {
            Vector3 min = mb.min, max = mb.max;
            for (int c = 0; c < 8; c++)
            {
                Vector3 pt = m.MultiplyPoint3x4(new Vector3(
                    (c & 1) != 0 ? max.x : min.x,
                    (c & 2) != 0 ? max.y : min.y,
                    (c & 4) != 0 ? max.z : min.z));
                if (!has) { acc = new Bounds(pt, Vector3.zero); has = true; }
                else acc.Encapsulate(pt);
            }
        }

        private static bool IsArchitectureAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return false;
            return assetPath.IndexOf("/MedievalVillage/Village/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/MedievalVillage/ModularBuildings/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/MedievalVillage/RTS/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/MedievalVillage/Fair/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/RuinsAndCrystals/Tomb/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/RuinsAndCrystals/Dungeon/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/PropsAndShips/Survival/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/PropsAndShips/Ships/", StringComparison.OrdinalIgnoreCase) >= 0
                || assetPath.IndexOf("/EasternShrine/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Color ClampMinBrightness(Color c, float minChannel)
        {
            float peak = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (peak < 0.001f) return new Color(minChannel, minChannel * 0.96f, minChannel * 0.92f, 1f);
            if (peak < minChannel)
            {
                float k = minChannel / peak;
                return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
            }
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
        }

        private static Material CreateOrGetTriplanarArchMat(Material src, string assetPath, string modelKey, string tintKey, int slotIndex, Color? tintOverride)
        {
            Shader triShader = Shader.Find("ZhongshengBOTW/TriplanarArch");
            if (triShader == null) return null;

            string matKey = $"V38_Arch_{modelKey}_{SanitizeKey(src.name)}{tintKey}_{slotIndex}";
            if (_matCache.TryGetValue(matKey, out var cached) && cached != null) return cached;

            string assetMatPath = $"{MatDir}/{matKey}.mat";
            cached = AssetDatabase.LoadAssetAtPath<Material>(assetMatPath);
            if (cached == null)
            {
                if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
                cached = new Material(triShader);

                string mn = (src.name ?? "").ToLowerInvariant();
                Color c = ExtractBaseCol(src);
                if (tintOverride.HasValue) c *= tintOverride.Value;

                bool isRuins = assetPath.IndexOf("/RuinsAndCrystals/", StringComparison.OrdinalIgnoreCase) >= 0
                            || assetPath.IndexOf("/Tomb/", StringComparison.OrdinalIgnoreCase) >= 0
                            || assetPath.IndexOf("/Dungeon/", StringComparison.OrdinalIgnoreCase) >= 0;

                bool isWindow = mn.Contains("window") || mn.Contains("glass") || mn.Contains("lantern") || mn.Contains("flame") || mn.Contains("ember");
                bool isMetal  = !isWindow && (mn.Contains("bell") || mn.Contains("gold") || mn.Contains("brass") || mn.Contains("iron") || mn.Contains("steel") || mn.Contains("metal") || mn.Contains("chain"));
                bool isRoof   = !isWindow && !isMetal && (mn.Contains("roof") || mn.Contains("tile") || mn.Contains("shingle") || mn.Contains("celing") || mn.Contains("ceiling") || mn.Contains("spire") || mn.Contains("cone"));
                bool isWood   = !isWindow && !isMetal && !isRoof && (mn.Contains("wood") || mn.Contains("plank") || mn.Contains("beam") || mn.Contains("door") || mn.Contains("barrel") || mn.Contains("crate") || mn.Contains("log") || mn.Contains("bark") || mn.Contains("fence"));
                bool isPlaster = !isWindow && !isMetal && !isRoof && !isWood && (mn.Contains("plaster") || mn.Contains("beige") || mn.Contains("cream") || mn.Contains("white") || mn.Contains("main") || mn.Contains("stucco") || mn.Contains("wall_light"));

                string diffPath, normPath;
                float tileScale = 0.36f;
                float smoothness = 0.15f;
                float metallic = 0.0f;

                if (isWindow)
                {
                    diffPath = "Assets/Art/Textures/Town/plaster_diff.jpg";
                    normPath = "Assets/Art/Textures/Town/plaster_nor.jpg";
                    c = new Color(0.96f, 0.78f, 0.44f, 1f);
                    cached.SetColor("_EmissionColor", new Color(0.95f, 0.58f, 0.20f, 1f));
                    tileScale = 0.50f;
                    smoothness = 0.60f;
                    metallic = 0.04f;
                }
                else if (isMetal)
                {
                    diffPath = "Assets/Art/Textures/Town/brick_diff.jpg";
                    normPath = "Assets/Art/Textures/Town/brick_nor.jpg";
                    c = ClampMinBrightness(c, 0.42f);
                    tileScale = 0.45f;
                    smoothness = 0.56f;
                    metallic = 0.76f;
                }
                else if (isRoof)
                {
                    diffPath = "Assets/Art/Textures/Town/roof_diff.jpg";
                    normPath = "Assets/Art/Textures/Town/roof_nor.jpg";
                    float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    float avg = (c.r + c.g + c.b) / 3f;
                    if (sat < 0.10f && avg > 0.55f)
                        c = new Color(0.42f, 0.49f, 0.60f, 1f);
                    else
                        c = ClampMinBrightness(c, 0.50f);
                    tileScale = 0.46f;
                    smoothness = 0.18f;
                    metallic = 0.0f;
                }
                else if (isWood)
                {
                    diffPath = "Assets/Art/Textures/Town/wood_diff.jpg";
                    normPath = "Assets/Art/Textures/Town/wood_nor.jpg";
                    c = ClampMinBrightness(c, 0.58f);
                    tileScale = 0.46f;
                    smoothness = 0.16f;
                    metallic = 0.0f;
                }
                else if (isPlaster)
                {
                    diffPath = "Assets/Art/Textures/Town/plaster_diff.jpg";
                    normPath = "Assets/Art/Textures/Town/plaster_nor.jpg";
                    c = ClampMinBrightness(c, 0.62f);
                    tileScale = 0.35f;
                    smoothness = 0.12f;
                    metallic = 0.0f;
                }
                else if (isRuins)
                {
                    diffPath = "Assets/Art/Textures/RuinsRock/aerial_rocks_01_Diffuse.jpg";
                    normPath = "Assets/Art/Textures/RuinsRock/aerial_rocks_01_nor_gl.jpg";
                    c = ClampMinBrightness(c, 0.54f);
                    tileScale = 0.34f;
                    smoothness = 0.16f;
                    metallic = 0.0f;
                }
                else
                {
                    diffPath = "Assets/Art/Textures/Town/brick_diff.jpg";
                    normPath = "Assets/Art/Textures/Town/brick_nor.jpg";
                    c = ClampMinBrightness(c, 0.54f);
                    tileScale = 0.36f;
                    smoothness = 0.15f;
                    metallic = 0.0f;
                }

                var diffTex = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
                var normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                if (diffTex != null) cached.SetTexture("_BaseMap", diffTex);
                if (normTex != null) cached.SetTexture("_BumpMap", normTex);
                cached.SetColor("_BaseColor", c);
                cached.SetFloat("_TileScale", tileScale);
                cached.SetFloat("_BumpScale", isPlaster ? 0.55f : 0.95f);
                cached.SetFloat("_Smoothness", smoothness);
                cached.SetFloat("_Metallic", metallic);
                cached.enableInstancing = true;
                AssetDatabase.CreateAsset(cached, assetMatPath);
            }

            _matCache[matKey] = cached;
            return cached;
        }

        public static void FixMaterialsForURP(GameObject inst, string assetPath, Color? tintOverride = null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;
            string modelKey = SanitizeKey(Path.GetFileNameWithoutExtension(assetPath));
            string tintKey = tintOverride.HasValue ? $"_{ColorUtility.ToHtmlStringRGBA(tintOverride.Value)}" : "";
            bool isArch = IsArchitectureAsset(assetPath) && assetPath.IndexOf("Tent", StringComparison.OrdinalIgnoreCase) < 0;

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                var upgraded = new Material[mats.Length];
                bool dirty = false;

                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null)
                    {
                        upgraded[i] = GetFallbackWhiteUrpMat(urpLit);
                        dirty = true;
                        continue;
                    }

                    Texture tex = ExtractBaseTex(src);
                    if (isArch && tex == null)
                    {
                        var archMat = CreateOrGetTriplanarArchMat(src, assetPath, modelKey, tintKey, i, tintOverride);
                        if (archMat != null)
                        {
                            upgraded[i] = archMat;
                            dirty = true;
                            continue;
                        }
                    }

                    string sName = src.shader != null ? src.shader.name : "";
                    bool hasMetalRoughTex = src.HasProperty("metallicRoughnessTexture") && src.GetTexture("metallicRoughnessTexture") != null;
                    float gltfMetal = src.HasProperty("metallicFactor") ? src.GetFloat("metallicFactor") : (hasMetalRoughTex ? 1f : 0f);
                    bool isGltfShader = sName.StartsWith("glTF/", StringComparison.OrdinalIgnoreCase)
                                     || sName.IndexOf("glTF", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isGltfMetallicFix = isGltfShader
                                          && ((tex == null && gltfMetal > 0.12f)
                                           || (isArch && (gltfMetal > 0.20f || hasMetalRoughTex)));

                    bool supportedUrpShader = !isGltfMetallicFix
                                           && (sName.StartsWith("Universal Render Pipeline/", StringComparison.OrdinalIgnoreCase)
                                            || sName.StartsWith("Shader Graphs/", StringComparison.OrdinalIgnoreCase)
                                            || sName.StartsWith("Zhongsheng", StringComparison.OrdinalIgnoreCase)
                                            || isGltfShader);

                    if (supportedUrpShader && !tintOverride.HasValue)
                    {
                        if (!src.enableInstancing) src.enableInstancing = true;
                        upgraded[i] = src;
                        continue;
                    }

                    bool isCrystalAsset = assetPath.IndexOf("/Crystal/", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool stripCrystalTex = isCrystalAsset && tintOverride.HasValue;
                    string matKey = $"V37R6_{modelKey}_{SanitizeKey(src.name)}{tintKey}_{i}";
                    if (!_matCache.TryGetValue(matKey, out var cachedMat) || cachedMat == null)
                    {
                        string assetMatPath = $"{MatDir}/{matKey}.mat";
                        cachedMat = AssetDatabase.LoadAssetAtPath<Material>(assetMatPath);
                        if (cachedMat == null)
                        {
                            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
                            cachedMat = new Material(urpLit);
                            if (tex != null && !stripCrystalTex) cachedMat.SetTexture("_BaseMap", tex);
                            Texture norm = src.HasProperty("normalTexture")
                                ? src.GetTexture("normalTexture")
                                : (src.HasProperty("_BumpMap") ? src.GetTexture("_BumpMap") : null);
                            if (norm != null)
                            {
                                cachedMat.SetTexture("_BumpMap", norm);
                                cachedMat.EnableKeyword("_NORMALMAP");
                            }
                            Color c = ExtractBaseCol(src);
                            if (stripCrystalTex) c = tintOverride.Value;
                            else if (tintOverride.HasValue) c *= tintOverride.Value;
                            else if (isCrystalAsset) c = new Color(c.r * 0.55f, c.g * 0.68f, c.b * 0.72f, 1f);
                            if (assetPath.IndexOf("Windmill", StringComparison.OrdinalIgnoreCase) >= 0)
                                c = new Color(c.r * 0.64f, c.g * 0.64f, c.b * 0.62f, 1f);
                            if (isArch && tex != null) c = ClampMinBrightness(c, 0.85f);
                            else if (assetPath.IndexOf("/Fair/", StringComparison.OrdinalIgnoreCase) >= 0 && tex == null) c = ClampMinBrightness(c, 0.35f);
                            cachedMat.SetColor("_BaseColor", c);
                            cachedMat.SetFloat("_Smoothness", isArch ? 0.18f : 0.22f);
                            string lowerName = (src.name ?? "").ToLowerInvariant();
                            bool metalSlot = lowerName.Contains("metal") || lowerName.Contains("iron") || lowerName.Contains("steel") || lowerName.Contains("gold") || lowerName.Contains("armor");
                            float metalVal = (isArch && tex != null)
                                ? (metalSlot ? 0.55f : 0.04f)
                                : (metalSlot ? 0.65f : Mathf.Min(0.08f, src.HasProperty("metallicFactor") ? src.GetFloat("metallicFactor") * 0.2f : 0f));
                            cachedMat.SetFloat("_Metallic", metalVal);
                            cachedMat.enableInstancing = true;
                            AssetDatabase.CreateAsset(cachedMat, assetMatPath);
                        }
                        _matCache[matKey] = cachedMat;
                    }
                    upgraded[i] = cachedMat;
                    dirty = true;
                }

                if (dirty) r.sharedMaterials = upgraded;
            }
        }

        private static void TintMaterialsCached(GameObject inst, string assetPath, Color tint)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;
            string modelKey = SanitizeKey(Path.GetFileNameWithoutExtension(assetPath));
            string tintKey = ColorUtility.ToHtmlStringRGBA(tint);

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                var tinted = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null) continue;
                    string key = $"V34_T_{modelKey}_{SanitizeKey(src.name)}_{tintKey}_{i}";
                    if (!_matCache.TryGetValue(key, out var m) || m == null)
                    {
                        string p = $"{MatDir}/{key}.mat";
                        m = AssetDatabase.LoadAssetAtPath<Material>(p);
                        if (m == null)
                        {
                            m = new Material(src);
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
                            else if (m.HasProperty("_Color")) m.SetColor("_Color", m.GetColor("_Color") * tint);
                            m.enableInstancing = true;
                            AssetDatabase.CreateAsset(m, p);
                        }
                        _matCache[key] = m;
                    }
                    tinted[i] = m;
                }
                r.sharedMaterials = tinted;
            }
        }

        private static Material GetFallbackWhiteUrpMat(Shader urpLit)
        {
            const string k = "V34_FallbackDefault";
            if (_matCache.TryGetValue(k, out var m) && m != null) return m;
            string p = $"{MatDir}/{k}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
                m = new Material(urpLit);
                m.SetColor("_BaseColor", new Color(0.72f, 0.72f, 0.70f, 1f));
                m.SetFloat("_Smoothness", 0.15f);
                m.enableInstancing = true;
                AssetDatabase.CreateAsset(m, p);
            }
            _matCache[k] = m;
            return m;
        }

        private static Texture ExtractBaseTex(Material m)
        {
            if (m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture") != null) return m.GetTexture("baseColorTexture");
            if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) return m.GetTexture("_BaseMap");
            if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) return m.GetTexture("_MainTex");
            return m.mainTexture;
        }

        private static Color ExtractBaseCol(Material m)
        {
            if (m.HasProperty("baseColorFactor")) return m.GetColor("baseColorFactor");
            if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            if (m.HasProperty("_Color")) return m.GetColor("_Color");
            return Color.white;
        }

        private static string SanitizeKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return "mat";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                sb.Append((char.IsLetterOrDigit(c) || c == '_') ? c : '_');
            }
            return sb.Length > 32 ? sb.ToString(0, 32) : sb.ToString();
        }

        // ==================== 3. VARIED RIGGED MONSTER & GENERIC ANIMATOR ENGINE ====================
        public static RuntimeAnimatorController EnsureGenericMonsterController(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            if (_ctrlCache.TryGetValue(assetPath, out var cached) && cached != null) return cached;

            if (!Directory.Exists(MonsterCtrlDir)) Directory.CreateDirectory(MonsterCtrlDir);
            if (!Directory.Exists(MonsterClipsDir)) Directory.CreateDirectory(MonsterClipsDir);

            string key = SanitizeKey(Path.GetFileNameWithoutExtension(assetPath));
            string ctrlPath = $"{MonsterCtrlDir}/{key}.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null && existing.layers != null && existing.layers.Length > 0
                && existing.layers[0].stateMachine != null && existing.layers[0].stateMachine.states.Length >= 4)
            {
                _ctrlCache[assetPath] = existing;
                return existing;
            }

            var clips = new List<AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is AnimationClip ac && ac != null
                    && !ac.name.StartsWith("__preview__", StringComparison.Ordinal)
                    && ac.name.IndexOf("tpose", StringComparison.OrdinalIgnoreCase) < 0
                    && ac.name.IndexOf("t_pose", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    clips.Add(ac);
                }
            }
            if (clips.Count == 0) return null;

            AnimationClip PickClip(string[] exactLower, string[] containsLower, AnimationClip fallback)
            {
                foreach (string ex in exactLower)
                {
                    foreach (var c in clips)
                        if (c.name.Equals(ex, StringComparison.OrdinalIgnoreCase)) return c;
                }
                foreach (string sub in containsLower)
                {
                    foreach (var c in clips)
                        if (c.name.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0) return c;
                }
                return fallback ?? clips[0];
            }

            var srcIdle = PickClip(
                new[] { "idle", "idle1_action", "unarmed_idle", "2h_melee_idle" },
                new[] { "idle", "survey" },
                clips[0]);
            var srcRun = PickClip(
                new[] { "run", "running_a", "walk1_action" },
                new[] { "running_a", "running", "run", "walk1", "walking_a", "walk" },
                srcIdle);
            var srcAttack = PickClip(
                new[] { "1h_melee_attack_chop", "2h_melee_attack_chop", "punch", "bite_action", "weapon" },
                new[] { "attack_chop", "attack", "punch", "bite", "spellcast_shoot", "weapon", "roar" },
                srcRun);
            var srcDeath = PickClip(
                new[] { "death", "death_a", "death_action" },
                new[] { "death" },
                srcIdle);

            AnimationClip CloneOrLoadClip(AnimationClip src, string stateTag, bool loop)
            {
                string cp = $"{MonsterClipsDir}/{key}_{stateTag}.anim";
                var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);
                if (saved == null)
                {
                    saved = UnityEngine.Object.Instantiate(src);
                    saved.name = $"{key}_{stateTag}";
                    var settings = AnimationUtility.GetAnimationClipSettings(saved);
                    settings.loopTime = loop;
                    AnimationUtility.SetAnimationClipSettings(saved, settings);
                    AssetDatabase.CreateAsset(saved, cp);
                }
                return saved;
            }

            var idleClip   = CloneOrLoadClip(srcIdle,   "Idle",   true);
            var runClip    = CloneOrLoadClip(srcRun,    "Run",    true);
            var attackClip = CloneOrLoadClip(srcAttack, "Attack", false);
            var deathClip  = CloneOrLoadClip(srcDeath,  "Death",  false);

            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var stIdle   = sm.AddState("Idle");   stIdle.motion   = idleClip;
            var stRun    = sm.AddState("Run");    stRun.motion    = runClip;
            var stAttack = sm.AddState("Attack"); stAttack.motion = attackClip;
            var stDeath  = sm.AddState("Death");  stDeath.motion  = deathClip;
            sm.defaultState = stIdle;

            var tIdleToRun = stIdle.AddTransition(stRun);
            tIdleToRun.hasExitTime = false;
            tIdleToRun.duration = 0.12f;
            tIdleToRun.AddCondition(AnimatorConditionMode.Greater, 0.35f, "Speed");

            var tRunToIdle = stRun.AddTransition(stIdle);
            tRunToIdle.hasExitTime = false;
            tRunToIdle.duration = 0.14f;
            tRunToIdle.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");

            var tAnyAttack = sm.AddAnyStateTransition(stAttack);
            tAnyAttack.canTransitionToSelf = false;
            tAnyAttack.hasExitTime = false;
            tAnyAttack.duration = 0.08f;
            tAnyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            tAnyAttack.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

            var tAttackDone = stAttack.AddTransition(stIdle);
            tAttackDone.hasExitTime = true;
            tAttackDone.exitTime = 0.88f;
            tAttackDone.duration = 0.10f;

            var tAnyDeath = sm.AddAnyStateTransition(stDeath);
            tAnyDeath.canTransitionToSelf = false;
            tAnyDeath.hasExitTime = false;
            tAnyDeath.duration = 0.10f;
            tAnyDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

            var tDeathRevive = stDeath.AddTransition(stIdle);
            tDeathRevive.hasExitTime = false;
            tDeathRevive.duration = 0.15f;
            tDeathRevive.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            _ctrlCache[assetPath] = ctrl;
            return ctrl;
        }

        private static void PruneKayKitMultiWeaponClutter(GameObject inst, string assetPath)
        {
            if (inst == null || string.IsNullOrEmpty(assetPath)) return;
            string fn = Path.GetFileName(assetPath);
            string[] hideNames = null;
            if (fn.Equals("Barbarian.glb", StringComparison.OrdinalIgnoreCase))
                hideNames = new[] { "1H_Axe_Offhand", "Barbarian_Round_Shield", "1H_Axe", "Mug" };
            else if (fn.Equals("Knight.glb", StringComparison.OrdinalIgnoreCase))
                hideNames = new[] { "1H_Sword_Offhand", "Badge_Shield", "Rectangle_Shield", "Spike_Shield", "2H_Sword" };
            else if (fn.Equals("Mage.glb", StringComparison.OrdinalIgnoreCase))
                hideNames = new[] { "Spellbook", "Spellbook_open", "1H_Wand" };
            else if (fn.Equals("Rogue.glb", StringComparison.OrdinalIgnoreCase) || fn.Equals("Rogue_Hooded.glb", StringComparison.OrdinalIgnoreCase))
                hideNames = new[] { "1H_Crossbow", "2H_Crossbow", "Throwable" };

            if (hideNames == null) return;
            var hideSet = new HashSet<string>(hideNames, StringComparer.OrdinalIgnoreCase);
            foreach (var tf in inst.GetComponentsInChildren<Transform>(true))
            {
                if (tf != null && hideSet.Contains(tf.name))
                {
                    tf.gameObject.SetActive(false);
                    EditorUtility.SetDirty(tf.gameObject);
                    if (PrefabUtility.IsPartOfPrefabInstance(tf.gameObject))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(tf.gameObject);
                }
            }
        }

        public static void BakeEditModeIdlePose(Animator anim, float normalizedPhase)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.Rebind();
            anim.Play("Idle", 0, normalizedPhase);
            anim.Update(0.05f);
            foreach (var tf in anim.GetComponentsInChildren<Transform>(true))
            {
                if (tf == null) continue;
                EditorUtility.SetDirty(tf);
                if (PrefabUtility.IsPartOfPrefabInstance(tf))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tf);
            }
            anim.cullingMode = AnimatorCullingMode.CullCompletely;
            EditorUtility.SetDirty(anim);
        }

        public static GameObject SpawnRiggedMonsterVisual(
            Transform parent, string assetPath, float targetHeight, int poseHash, Color? tintOverride = null)
        {
            var info = GetOrMeasurePrefab(assetPath);
            if (info.prefab == null) return null;

            float baseH = info.validBounds ? Mathf.Max(0.25f, info.localBounds.size.y) : 2.0f;
            float scale = targetHeight / baseH;
            float minY = info.validBounds ? info.localBounds.min.y : 0f;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(info.prefab);
            PruneKayKitMultiWeaponClutter(inst, assetPath);
            AttachKayKitSkeletonWeapons(inst, assetPath);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = new Vector3(0f, -minY * scale, 0f);
            inst.transform.localRotation = Quaternion.Euler(info.preRotX, 0f, 0f);
            inst.transform.localScale = Vector3.one * scale;

            FixMaterialsForURP(inst, assetPath, tintOverride);

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null) r.shadowCastingMode = ShadowCastingMode.On;
            }

            if (assetPath.IndexOf("FantasyHumans", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (assetPath.IndexOf("Alchemist", StringComparison.OrdinalIgnoreCase) >= 0)
                    parent.gameObject.name = "Mage_Visual_Root";
                inst.name = "HumanRigModel";
                inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var hCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
                Animator mocap = HumanAvatarBuilder.SetupHumanoidMocapAnimator(parent.gameObject, hCtrl);
                if (mocap != null && mocap.avatar != null && mocap.avatar.isValid)
                {
                    if (!Directory.Exists("Assets/Generated/Avatars"))
                        Directory.CreateDirectory("Assets/Generated/Avatars");
                    string baseName = Path.GetFileNameWithoutExtension(assetPath);
                    string avPath = $"Assets/Generated/Avatars/{baseName}_HumanAvatar.asset";
                    var savedAv = AssetDatabase.LoadAssetAtPath<Avatar>(avPath);
                    if (savedAv == null)
                    {
                        AssetDatabase.CreateAsset(mocap.avatar, avPath);
                        savedAv = mocap.avatar;
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(mocap.avatar);
                    }
                    mocap.avatar = savedAv;
                    BakeEditModeIdlePose(mocap, (Mathf.Abs(poseHash) % 100) * 0.01f);
                }
            }
            else
            {
                var ctrl = EnsureGenericMonsterController(assetPath);
                var anim = inst.GetComponentInChildren<Animator>(true);
                if (anim == null) anim = inst.AddComponent<Animator>();
                if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                if (ctrl != null)
                {
                    BakeEditModeIdlePose(anim, (Mathf.Abs(poseHash) % 100) * 0.01f);
                }
            }

            foreach (var a in parent.GetComponentsInChildren<Animator>(true))
            {
                if (a != null) a.cullingMode = AnimatorCullingMode.CullCompletely;
            }
            return inst;
        }

        private const string KayKitSkeletonAssets = "Assets/Art/Monsters/KayKit-Character-Pack-Skeletons-1.0-main/addons/kaykit_character_pack_skeletons/Assets/gltf";

        private static void AttachKayKitSkeletonWeapons(GameObject inst, string assetPath)
        {
            if (inst == null || string.IsNullOrEmpty(assetPath)) return;
            string fn = Path.GetFileName(assetPath);
            if (!fn.StartsWith("Skeleton_", StringComparison.OrdinalIgnoreCase)) return;

            Transform slotR = null, slotL = null;
            foreach (var tf in inst.GetComponentsInChildren<Transform>(true))
            {
                if (tf == null) continue;
                if (tf.name.Equals("handslot.r", StringComparison.OrdinalIgnoreCase)) slotR = tf;
                else if (tf.name.Equals("handslot.l", StringComparison.OrdinalIgnoreCase)) slotL = tf;
            }

            void AttachProp(Transform slot, string relGltf)
            {
                if (slot == null || string.IsNullOrEmpty(relGltf)) return;
                string fullP = $"{KayKitSkeletonAssets}/{relGltf}";
                var prop = AssetDatabase.LoadAssetAtPath<GameObject>(fullP);
                if (prop == null) return;
                var w = (GameObject)PrefabUtility.InstantiatePrefab(prop);
                w.transform.SetParent(slot, false);
                w.transform.localPosition = Vector3.zero;
                w.transform.localRotation = Quaternion.identity;
                w.transform.localScale = Vector3.one;
                FixMaterialsForURP(w, fullP, null);
            }

            if (fn.IndexOf("Warrior", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                AttachProp(slotR, "Skeleton_Axe.gltf");
                AttachProp(slotL, "Skeleton_Shield_Large_A.gltf");
            }
            else if (fn.IndexOf("Mage", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                AttachProp(slotR, "Skeleton_Staff.gltf");
            }
            else if (fn.IndexOf("Rogue", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                AttachProp(slotR, "Skeleton_Blade.gltf");
            }
        }

        public static (string assetPath, float targetHeight) SelectBeastOrMonsterSpec(Vector3 worldPos, BotRole role, string botName)
        {
            BiomeId b = GameCatalog.GetBiome(worldPos);
            string bn = (botName ?? "").ToLowerInvariant();
            int h = Mathf.Abs(Mathf.RoundToInt(worldPos.x * 7.3f) * 73856093 ^ Mathf.RoundToInt(worldPos.z * 11.9f) * 19349663 ^ bn.GetHashCode());

            if (role == BotRole.WorldBoss)
            {
                // ALL 16 World Bosses use towering rigged 7-head-tall humanoid/creature silhouettes (ZERO chibi skeletons!)
                if (bn.Contains("灼天") || bn.Contains("炎狱") || bn.Contains("烬牙") || bn.Contains("魔君") || bn.Contains("赤渊"))
                    return ($"{UltimateMonsters}/CreepCreature.glb", 3.75f);
                if (bn.Contains("极夜") || bn.Contains("凛冬") || bn.Contains("霜牙") || bn.Contains("溟渊") || bn.Contains("鲲渊"))
                    return (RealisticWarriorPath, 3.55f);
                if (bn.Contains("绯月") || bn.Contains("凌霄") || bn.Contains("风啸") || b == BiomeId.BlossomValley)
                    return (ZhongshengWorldBuilder.FantasyAlchemistPath, 3.40f);
                return ((h & 1) == 0 ? RealisticWarriorPath : ZhongshengWorldBuilder.FantasyCommanderPath, 3.50f);
            }

            if (bn.Contains("狼") || bn.Contains("狐") || bn.Contains("犬"))
                return (SpiritWolfFoxPath, 1.15f);

            int r = h % 100;
            if (b == BiomeId.SnowPeaks || b == BiomeId.GlacierCrown || b == BiomeId.AbyssalGlacier)
            {
                if (r < 36) return (RealisticWarriorPath, 1.94f);
                if (r < 62) return (ZhongshengWorldBuilder.FantasySoldierPath, 1.86f);
                if (r < 84) return (ZhongshengWorldBuilder.FantasyAlchemistPath, 1.84f);
                return ($"{UltimateMonsters}/CreepCreature.glb", 1.92f);
            }
            if (b == BiomeId.CrimsonCaldera || b == BiomeId.ObsidianHighlands || b == BiomeId.SunkenColossus || b == BiomeId.AncientRuins)
            {
                if (r < 34) return ($"{UltimateMonsters}/CreepCreature.glb", 1.96f);
                if (r < 64) return (RealisticWarriorPath, 1.94f);
                if (r < 84) return (ZhongshengWorldBuilder.FantasyMaleAdvPath, 1.88f);
                return (ZhongshengWorldBuilder.FantasySoldierPath, 1.84f);
            }
            if (b == BiomeId.LanxiLake || b == BiomeId.MirrorSea || b == BiomeId.CelestialSea)
            {
                if (r < 32) return (ZhongshengWorldBuilder.FantasySoldierPath, 1.84f);
                if (r < 60) return (ZhongshengWorldBuilder.FantasyAlchemistPath, 1.82f);
                if (r < 84) return (RealisticWarriorPath, 1.90f);
                return ($"{UltimateMonsters}/CreepCreature.glb", 1.88f);
            }
            if (b == BiomeId.BlossomValley || b == BiomeId.Dragonspine || b == BiomeId.JadeSwordPeaks)
            {
                if (r < 36) return (RealisticWarriorPath, 1.92f);
                if (r < 62) return (ZhongshengWorldBuilder.FantasyMaleAdvPath, 1.86f);
                if (r < 84) return (ZhongshengWorldBuilder.FantasyAlchemistPath, 1.82f);
                return (ZhongshengWorldBuilder.FantasyFemaleAdvPath, 1.78f);
            }

            if (r < 30) return (RealisticWarriorPath, 1.92f);
            if (r < 50) return (ZhongshengWorldBuilder.FantasySoldierPath, 1.84f);
            if (r < 68) return (ZhongshengWorldBuilder.FantasyMaleAdvPath, 1.86f);
            if (r < 84) return (ZhongshengWorldBuilder.FantasyFemaleAdvPath, 1.78f);
            return ($"{UltimateMonsters}/CreepCreature.glb", 1.90f);
        }

        public static (string assetPath, float targetHeight) SelectBanditOrGuardSpec(Vector3 worldPos, bool isGuard, bool isRed, int seed)
        {
            if (isGuard || isRed) return (RealisticWarriorPath, 1.92f);
            int h = Mathf.Abs(seed ^ (Mathf.RoundToInt(worldPos.x) * 397) ^ (Mathf.RoundToInt(worldPos.z) * 7919));
            switch (h % 4)
            {
                case 0: return (RealisticWarriorPath, 1.90f);
                case 1: return (ZhongshengWorldBuilder.FantasyMaleAdvPath, 1.86f);
                case 2: return (ZhongshengWorldBuilder.FantasySoldierPath, 1.84f);
                default: return (ZhongshengWorldBuilder.FantasyAlchemistPath, 1.82f);
            }
        }

        // ==================== 4. BATCHMODE ASSET IMPORT PROBE ====================
        [MenuItem("众生之门 (Zhongsheng)/V34 探测新下载模型导入参数 (Bounds/Shader/Clips)")]
        public static void ProbeImportedV34Assets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildNatureMaterials();

            string[] samples =
            {
                $"{NatureFbx}/NormalTree_1.fbx",
                $"{NatureFbx}/BirchTree_1.fbx",
                $"{NatureFbx}/MapleTree_1.fbx",
                $"{NatureFbx}/PineTree_1.fbx",
                $"{NatureFbx}/PalmTree_1.fbx",
                $"{NatureFbx}/DeadTree_1.fbx",
                $"{NatureFbx}/Bush.fbx",
                $"{NatureFbx}/Flower_1_Clump.fbx",
                $"{Village}/House_1.glb",
                $"{Village}/Blacksmith.glb",
                $"{Village}/Inn.glb",
                $"{Village}/Bell_Tower.glb",
                $"{Village}/Mill.glb",
                $"{Village}/Well.glb",
                $"{Village}/Cauldron.glb",
                $"{Village}/Bonfire_Lit.glb",
                $"{Modular}/LargeTower.glb",
                $"{Modular}/PointyTower.glb",
                $"{RTS}/TownCenter_SecondAge_Level3.glb",
                $"{RTS}/WatchTower_SecondAge_Level3.glb",
                $"{RTS}/Wonder_SecondAge_Level3.glb",
                $"{RTS}/Windmill_SecondAge.glb",
                $"{Fair}/Tabern.glb",
                $"{Fair}/SignPost.glb",
                $"{Eastern}/ArchBanner.glb",
                $"{Eastern}/BellStructure.glb",
                $"{Eastern}/Dragon.glb",
                $"{Eastern}/MainAltar.glb",
                $"{Eastern}/Portal.glb",
                $"{Eastern}/Lamp01.glb",
                $"{Eastern}/OutterLamp.glb",
                $"{Crystal}/Arc.glb",
                $"{Crystal}/Crystal_Base.glb",
                $"{Crystal}/Crystal_Cluster.glb",
                $"{Crystal}/Crystal_ClusterSurrounded.glb",
                $"{Tomb}/Obelisk_Art.glb",
                $"{Tomb}/TempleArch01_Art.glb",
                $"{Dungeon}/Column_Broken.glb",
                $"{UltimateMonsters}/Demon.gltf",
                $"{UltimateMonsters}/BlueDemon.gltf",
                $"{UltimateMonsters}/Orc.gltf",
                $"{UltimateMonsters}/CreepCreature.glb",
                $"{KayKitSkeletons}/Skeleton_Warrior.glb",
                $"{KayKitSkeletons}/Skeleton_Mage.glb",
                $"{KayKitSkeletons}/Skeleton_Rogue.glb",
                $"{KayKitSkeletons}/Skeleton_Minion.glb",
                $"{KayKitAdventurers}/Knight.glb",
                $"{KayKitAdventurers}/Barbarian.glb",
                $"{KayKitAdventurers}/Mage.glb",
                $"{KayKitAdventurers}/Rogue.glb",
                $"{KayKitAdventurers}/Rogue_Hooded.glb",
                $"{Ships}/Sail_ship.glb",
                $"{Survival}/Tent.glb",
                $"{Weapons}/Sword_Golden.glb",
                $"{PolyHaven}/large_castle_door/large_castle_door_1k.fbx",
                $"{PolyHaven}/dutch_ship_medium/dutch_ship_medium_1k.fbx",
                $"{PolyHaven}/Lantern_01/Lantern_01_1k.fbx",
                $"{PolyHaven}/ornate_medieval_dagger/ornate_medieval_dagger_1k.fbx",
            };

            int ok = 0, missing = 0, ctrlOk = 0, ctrlFail = 0;
            foreach (string s in samples)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(s);
                if (go == null)
                {
                    Debug.LogError($"[V34-PROBE-MISSING] {s}");
                    missing++;
                    continue;
                }
                ok++;
                float preRot = GetPreRotX(s);
                TryComputeHierarchyLocalBounds(go, out Bounds b, preRot);
                var rends = go.GetComponentsInChildren<Renderer>(true);
                var matInfos = new List<string>();
                foreach (var r in rends)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) matInfos.Add("NULL");
                        else matInfos.Add($"{m.name}({m.shader?.name ?? "null"})");
                    }
                    if (matInfos.Count >= 3) break;
                }

                if (s.Contains("UltimateMonsters") || s.Contains("KayKit"))
                {
                    var ctrl = EnsureGenericMonsterController(s);
                    if (ctrl != null) ctrlOk++; else { ctrlFail++; Debug.LogError($"[V34-CTRL-FAIL] {s}"); }
                }

                Debug.Log($"[V34-PROBE] {Path.GetFileName(s),-34} | rotX={preRot:F0} size={b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} minY={b.min.y:F2} | rends={rends.Length} mats=[{string.Join(", ", matInfos)}]");
            }
            Debug.Log($"✅ [V34-PROBE-DONE] OK={ok}/{samples.Length} MISSING={missing} CTRL_OK={ctrlOk}/13 CTRL_FAIL={ctrlFail}");
            if (missing > 0 || ctrlFail > 0) throw new Exception($"[V34-PROBE-FAIL] missing={missing} ctrlFail={ctrlFail}");
        }
    }
}
#endif
