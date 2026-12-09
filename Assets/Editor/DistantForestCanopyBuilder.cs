#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V31 远山林冠实例化填充器：
    /// 使用 TerrainData.treeInstances 铺设 1.4 万+ 零 GameObject、零 MeshRenderer、零 Collider 的远景林冠，
    /// 与 WorldWildernessEnrichment / TerrainSurfaceRepainter 共用 600m 森林密度场，彻底消除 450m 高空「散点」感，
    /// 且不占用 135,000 MeshRenderer 预算。
    /// </summary>
    public static class DistantForestCanopyBuilder
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private const string ProtoEmeraldPath = "Assets/Generated/V34_CanopyProto_NormalEmerald.prefab";
        private const string ProtoPinePath = "Assets/Generated/V34_CanopyProto_Pine.prefab";
        private const string ProtoMaplePath = "Assets/Generated/V34_CanopyProto_MapleAutumn.prefab";
        private const string ProtoSakuraPath = "Assets/Generated/V37_CanopyProto_Sakura.prefab";

        private const int MaxCanopyInstances = 115000;
        private const float InnerProtect = 95f;
        private const float WorldLimit = 7800f;

        [MenuItem("众生之门 (Zhongsheng)/V31 远山林冠 Terrain.treeInstances 填充")]
        public static void BuildFromMenu()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var terr = Terrain.activeTerrain;
            if (terr == null || terr.terrainData == null)
            {
                Debug.LogError("[V31-CANOPY-FAIL] Terrain.activeTerrain 缺失！");
                return;
            }
            int count = Build(terr);
            EditorUtility.SetDirty(terr);
            EditorUtility.SetDirty(terr.terrainData);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"✅ [V31-CANOPY-PASS] 已在主场景写入 {count} 个 Terrain.treeInstances 远山林冠（0 MeshRenderer / 0 Collider）！");
        }

        public static int Build(Terrain terrain)
        {
            if (terrain == null || terrain.terrainData == null) return 0;
            var td = terrain.terrainData;

            MasterModelLibrary.BuildNatureMaterials();
            if (MasterModelLibrary.LeavesEmerald == null || MasterModelLibrary.BarkNormal == null)
            {
                Debug.LogWarning("[V31-CANOPY] 树叶材质尚未生成，跳过 Terrain.treeInstances 填充。");
                return 0;
            }

            GameObject protoEmerald = EnsureRealTreeCanopyPrefab(ProtoEmeraldPath, "V34_CanopyMesh_Emerald",
                $"{MasterModelLibrary.NatureFbx}/NormalTree_1.fbx", MasterModelLibrary.BarkNormal, MasterModelLibrary.LeavesEmerald, 7.6f);
            GameObject protoPine = EnsureRealTreeCanopyPrefab(ProtoPinePath, "V34_CanopyMesh_Pine",
                $"{MasterModelLibrary.NatureFbx}/PineTree_1.fbx", MasterModelLibrary.BarkPine, MasterModelLibrary.LeavesPine, 7.8f);
            GameObject protoMaple = EnsureRealTreeCanopyPrefab(ProtoMaplePath, "V34_CanopyMesh_Maple",
                $"{MasterModelLibrary.NatureFbx}/MapleTree_1.fbx", MasterModelLibrary.BarkMaple, MasterModelLibrary.LeavesAutumn, 7.2f);
            GameObject protoSakura = EnsureRealTreeCanopyPrefab(ProtoSakuraPath, "V37_CanopyMesh_Sakura",
                $"{MasterModelLibrary.NatureFbx}/NormalTree_1.fbx", MasterModelLibrary.BarkNormal, MasterModelLibrary.LeavesSakura != null ? MasterModelLibrary.LeavesSakura : MasterModelLibrary.LeavesAutumn, 7.6f);

            if (protoEmerald == null || protoPine == null || protoMaple == null)
            {
                Debug.LogWarning("[V31-CANOPY] 远山实体分枝树预制件生成失败！");
                return 0;
            }

            td.treePrototypes = protoSakura != null
                ? new[]
                {
                    new TreePrototype { prefab = protoEmerald, bendFactor = 0.08f },
                    new TreePrototype { prefab = protoPine,    bendFactor = 0.06f },
                    new TreePrototype { prefab = protoMaple,   bendFactor = 0.08f },
                    new TreePrototype { prefab = protoSakura,  bendFactor = 0.08f }
                }
                : new[]
                {
                    new TreePrototype { prefab = protoEmerald, bendFactor = 0.08f },
                    new TreePrototype { prefab = protoPine,    bendFactor = 0.06f },
                    new TreePrototype { prefab = protoMaple,   bendFactor = 0.08f }
                };
            td.RefreshPrototypes();

            terrain.treeDistance = 4200f;
            terrain.treeBillboardDistance = 3800f;
            terrain.treeCrossFadeLength = 80f;
            terrain.treeMaximumFullLODCount = 45000;

            Vector3 tPos = terrain.transform.position;
            float half = td.size.x * 0.5f;

            var camps = Object.FindObjectsByType<EnemyCampZone>(FindObjectsSortMode.None);
            var campPos = new List<Vector2>(camps.Length);
            for (int i = 0; i < camps.Length; i++)
                if (camps[i] != null) campPos.Add(new Vector2(camps[i].transform.position.x, camps[i].transform.position.z));

            Vector2[] clearings =
            {
                new Vector2(0f, 1080f), new Vector2(1160f, 60f), new Vector2(-240f, -1120f),
                new Vector2(-1140f, 80f), new Vector2(0f, 2680f), new Vector2(2680f, 120f),
                new Vector2(-280f, -2660f), new Vector2(-2660f, 140f), new Vector2(-1080f, 840f),
                new Vector2(1080f, -760f), new Vector2(520f, -1080f), new Vector2(420f, 415f),
                new Vector2(0f, 1860f), new Vector2(-920f, 2420f), new Vector2(960f, 2460f),
                new Vector2(2420f, 2260f), new Vector2(2420f, -2180f), new Vector2(1980f, -680f),
                new Vector2(1260f, -2520f), new Vector2(-1460f, -2480f), new Vector2(-2360f, 2240f)
            };

            var instances = new List<TreeInstance>(MaxCanopyInstances);
            Random.InitState(31202611);
            const float step = 15f;
            int cells = Mathf.FloorToInt(WorldLimit * 2f / step);

            for (int gz = 0; gz <= cells && instances.Count < MaxCanopyInstances; gz++)
            {
                for (int gx = 0; gx <= cells && instances.Count < MaxCanopyInstances; gx++)
                {
                    float wx = -WorldLimit + gx * step + Random.Range(-7.0f, 7.0f);
                    float wz = -WorldLimit + gz * step + Random.Range(-7.0f, 7.0f);
                    if (new Vector2(wx, wz).magnitude < InnerProtect) continue;

                    var b = GameCatalog.GetBiome(new Vector3(wx, 0f, wz));
                    if (b == BiomeId.TownHub || b == BiomeId.GatePlaza || b == BiomeId.AbyssalGlacier
                        || b == BiomeId.CrimsonCaldera || b == BiomeId.ObsidianHighlands)
                        continue;

                    bool denseBiome = b == BiomeId.GiantForest || b == BiomeId.JadeSwordPeaks
                                   || b == BiomeId.BlossomValley || b == BiomeId.Dragonspine || b == BiomeId.EmeraldCanyon;
                    // Non-dense biomes sample every other cell so we don't waste the 115k budget on meadows/tundra
                    if (!denseBiome && ((gx & 1) != 0 || (gz & 1) != 0)) continue;

                    float dens = ZhongshengWorldBuilder.SampleFbm(wx * 0.0014f + 11.3f, wz * 0.0014f + 5.7f, 4);
                    float thresh = denseBiome ? 0.16f : 0.44f;
                    if (dens < thresh) continue;
                    float gaps = ZhongshengWorldBuilder.SampleFbm(wx * 0.011f + 71f, wz * 0.011f + 33f, 2);
                    float prob = Mathf.Clamp01((dens - thresh) * (denseBiome ? 3.5f : 3.0f) - (1f - gaps) * 0.14f);
                    if (Random.value > prob) continue;

                    float u = (wx + half) / td.size.x;
                    float v = (wz + half) / td.size.z;
                    if (u <= 0.01f || u >= 0.99f || v <= 0.01f || v >= 0.99f) continue;

                    float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + tPos.y;
                    if (wy < GameCatalog.WaterLevel + 1.8f || wy > 210f) continue;
                    if (td.GetSteepness(u, v) > 34f) continue;

                    if (NearAny(clearings, wx, wz, 30f)) continue;
                    if (NearAny(campPos, wx, wz, 22f)) continue;
                    if (NearRoad(wx, wz, 7.5f)) continue;

                    float normY = Mathf.Clamp01((wy - 0.30f - tPos.y) / td.size.y);
                    float wScale = denseBiome ? Random.Range(1.15f, 1.95f) : Random.Range(0.95f, 1.65f);
                    float hScale = denseBiome ? Random.Range(1.15f, 2.05f) : Random.Range(0.95f, 1.80f);
                    Color tint = Color.Lerp(new Color(0.82f, 0.92f, 0.82f, 1f), Color.white, Random.value);

                    int pIdx;
                    if (b == BiomeId.BlossomValley && td.treePrototypes.Length >= 4)
                        pIdx = Random.value < 0.78f ? 3 : 0;
                    else if (b == BiomeId.Dragonspine)
                        pIdx = Random.value < 0.70f ? 2 : 1;
                    else if (b == BiomeId.SnowPeaks || b == BiomeId.GlacierCrown)
                        pIdx = 1;
                    else
                    {
                        float rr = Random.value;
                        pIdx = rr < 0.55f ? 0 : (rr < 0.85f ? 1 : 2);
                    }

                    instances.Add(new TreeInstance
                    {
                        position = new Vector3(u, normY, v),
                        widthScale = wScale,
                        heightScale = hScale,
                        rotation = Random.Range(0f, Mathf.PI * 2f),
                        color = tint,
                        lightmapColor = Color.white,
                        prototypeIndex = pIdx
                    });
                }
            }

            td.SetTreeInstances(instances.ToArray(), false);
            terrain.Flush();
            EditorUtility.SetDirty(td);
            EditorUtility.SetDirty(terrain);
            Debug.Log($"🌲 [V31-CANOPY] 远山真分枝林冠 Terrain.treeInstances = {instances.Count} (0 TreeColliders)");
            return instances.Count;
        }

        private static GameObject EnsureRealTreeCanopyPrefab(string prefabPath, string meshName, string fbxPath, Material barkMat, Material leafMat, float targetHeight)
        {
            var srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (srcPrefab == null) return null;

            var srcMf = srcPrefab.GetComponentInChildren<MeshFilter>(true);
            var srcMr = srcPrefab.GetComponentInChildren<MeshRenderer>(true);
            if (srcMf == null || srcMf.sharedMesh == null || srcMr == null) return null;

            Mesh srcMesh = srcMf.sharedMesh;
            Matrix4x4 xf = srcPrefab.transform.worldToLocalMatrix * srcMf.transform.localToWorldMatrix;

            // Measure vertices transformed into prefab root space
            Vector3[] srcVerts = srcMesh.vertices;
            if (srcVerts.Length == 0) return null; // 空网格时 minY 停在 float.MaxValue，算出的偏移是负无穷
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < srcVerts.Length; i++)
            {
                Vector3 wp = xf.MultiplyPoint3x4(srcVerts[i]);
                if (wp.y < minY) minY = wp.y;
                if (wp.y > maxY) maxY = wp.y;
            }
            float rawH = Mathf.Max(0.25f, maxY - minY);
            float sc = targetHeight / rawH;
            float offsetY = -minY * sc - 0.35f;

            string meshAssetPath = $"Assets/Generated/{meshName}.asset";
            Mesh bakedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);
            if (bakedMesh == null)
            {
                bakedMesh = Object.Instantiate(srcMesh);
                bakedMesh.name = meshName;
                Vector3[] v = bakedMesh.vertices;
                Vector3[] n = bakedMesh.normals;
                Matrix4x4 scaleRot = Matrix4x4.TRS(new Vector3(0f, offsetY, 0f), Quaternion.identity, Vector3.one * sc) * xf;
                for (int i = 0; i < v.Length; i++) v[i] = scaleRot.MultiplyPoint3x4(v[i]);
                if (n != null && n.Length == v.Length)
                {
                    for (int i = 0; i < n.Length; i++) n[i] = scaleRot.MultiplyVector(n[i]).normalized;
                    bakedMesh.normals = n;
                }
                bakedMesh.vertices = v;
                bakedMesh.RecalculateBounds();
                AssetDatabase.CreateAsset(bakedMesh, meshAssetPath);
            }

            var srcMats = srcMr.sharedMaterials;
            var assigned = new Material[srcMats.Length];
            for (int i = 0; i < srcMats.Length; i++)
            {
                string mn = srcMats[i] != null ? srcMats[i].name.ToLowerInvariant() : "";
                bool isLeaf = mn.Contains("leaf") || mn.Contains("leaves") || mn.Contains("foliage");
                bool isBark = mn.Contains("bark") || mn.Contains("trunk");
                if (!isLeaf && !isBark) isLeaf = (i > 0);
                assigned[i] = isLeaf ? leafMat : barkMat;
            }

            var go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = bakedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = assigned;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            if (File.Exists(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static bool NearAny(IList<Vector2> pts, float x, float z, float radius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pts[i].x - x, dz = pts[i].y - z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        private static bool NearRoad(float x, float z, float radius)
        {
            var roads = ZhongshengWorldBuilder.AdventureRoads;
            for (int r = 0; r < roads.Length; r++)
            {
                var pts = roads[r];
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    if (x < Mathf.Min(pts[s].x, pts[s + 1].x) - radius || x > Mathf.Max(pts[s].x, pts[s + 1].x) + radius) continue;
                    if (z < Mathf.Min(pts[s].y, pts[s + 1].y) - radius || z > Mathf.Max(pts[s].y, pts[s + 1].y) + radius) continue;
                    if (ZhongshengWorldBuilder.DistanceToSegment(new Vector2(x, z), pts[s], pts[s + 1]) < radius) return true;
                }
            }
            return false;
        }
    }
}
#endif
