#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V10 High-Craft Intricate Walled Fantasy Hub Town ("众生古镇") directly inside the repaired Monumental Gatehouse:
    /// - MONUMENTAL FORTIFIED STONE GATEHOUSE: Seamless stone piers locked to flanking watchtowers, curved 16-segment
    ///   sculpted barrel-vault stone archway with 13 raised voussoirs + keystone, overhead battlement bridge with
    ///   machicolation corbels, raised heavy iron portcullis, properly hinged iron-bound oak double gates bolted directly
    ///   into the inner gate piers, flanking flaming stone braziers & inner stone wall stairs!
    /// - INTRICATE MULTI-TIER HALF-TIMBER BUILDINGS: Stepped stone plinths, corner stone quoins, timber jettying corbel
    ///   brackets, Tudor diagonal X/V timber braces, dormer windows, smoking stone chimneys, open painted wooden shutters,
    ///   window flowerboxes, exposed roof rafter tails & exact flush triangular gables!
    /// - LIVING STREETSCAPE & REAL 1K PHOTOGRAMMETRY PROPS: Raised stone street curbs, tall wrought-iron arched lamp posts,
    ///   overhead festive pennant garlands, sculpted fountain with gothic statue & 4 corner flowerbeds, 3D Golden Clock &
    ///   Hanging Bell Tower, plus 12 real Poly Haven 1K PBR props (barrels, crates, buckets, baskets, benches, tavern tables,
    ///   apothecary shelves, planters, kite shields, hammers & KayKit ale mugs/shields/spellbooks)!
    /// </summary>
    public static class TownHubBuilder
    {
        private static Material _brickMat, _stoneTrimMat, _darkStoneMat, _plasterMat, _woodMat, _darkTimberMat;
        private static Material _roofSlateMat, _roofTerracottaMat, _windowGlowMat, _emberGlowMat;
        private static Material _ironMat, _goldTrimMat, _clockFaceMat;
        private static Material _awningRedMat, _awningEmeraldMat, _awningGoldMat, _awningBlueMat, _awningCreamMat;
        private static Material _parchmentMat, _fountainWaterMat, _soilMat, _flowerPinkMat, _flowerGoldMat, _flowerBlueMat;

        private const string MeshLibPath = "Assets/Generated/TownMeshes/TownArchMeshes.asset";
        private static Dictionary<string, Mesh> _meshCache;
        private static Object _meshLibRoot;

        // Real 1K PBR Poly Haven + KayKit Town Prop Asset Paths
        private const string PropBarrels   = "Assets/Art/TownProps/wooden_barrels_01/wooden_barrels_01.fbx";
        private const string PropCrate     = "Assets/Art/TownProps/wooden_crate_01/wooden_crate_01.fbx";
        private const string PropBucket    = "Assets/Art/TownProps/wooden_bucket_01/wooden_bucket_01.fbx";
        private const string PropBasket    = "Assets/Art/TownProps/wicker_basket_01/wicker_basket_01.fbx";
        private const string PropPlanter   = "Assets/Art/TownProps/planter_box_01/planter_box_01.fbx";
        private const string PropBench     = "Assets/Art/TownProps/painted_wooden_bench/painted_wooden_bench.fbx";
        private const string PropPicnic    = "Assets/Art/TownProps/wooden_picnic_table/wooden_picnic_table.fbx";
        private const string PropShelves   = "Assets/Art/TownProps/wooden_display_shelves_01/wooden_display_shelves_01.fbx";
        private const string PropHammer    = "Assets/Art/TownProps/wooden_hammer_01/wooden_hammer_01.fbx";
        private const string PropShield    = "Assets/Art/TownProps/kite_shield/kite_shield.fbx";
        private const string PropPot       = "Assets/Art/TownProps/ceramic_pot/ceramic_pot.fbx";
        private const string PropPlantPot  = "Assets/Art/TownProps/potted_plant_02/potted_plant_02.fbx";
        private const string PropLantern   = "Assets/Art/Models/wooden_lantern_01/wooden_lantern_01.fbx";
        private const string PropFirePit   = "Assets/Art/Models/stone_fire_pit/stone_fire_pit.fbx";
        private const string PropStatue    = "Assets/Art/ScannedAAA/Architecture/gothic_statue/gothic_statue.fbx";
        private const string PropFlowerA   = "Assets/Art/ScannedAAA/Foliage/flower_gazania/flower_gazania.fbx";
        private const string PropFlowerB   = "Assets/Art/ScannedAAA/Foliage/flower_ursinia/flower_ursinia.fbx";
        private const string PropShrub     = "Assets/Art/Models/shrub_01/shrub_01.fbx";

        private const string KayKitBase    = "Assets/Art/Characters/KayKit-Character-Pack-Adventures-1.0-main/addons/kaykit_character_pack_adventures/Assets/gltf/";

        public static void BuildWalledHubTown(
            Terrain terrain,
            GameObject maleHeroPrefab, GameObject maleGuardPrefab,
            GameObject femalePrefab, GameObject femaleRangerPrefab,
            GameObject[] weapons)
        {
            BeginMeshLibrary();
            PrepareTownMaterials();

            float baseY = terrain.SampleHeight(new Vector3(0f, 0f, -32f));
            var townRoot = new GameObject("Zhongsheng_Walled_Hub_Town");
            townRoot.transform.position = new Vector3(0f, baseY, 0f);

            // 1. MONUMENTAL FORTIFIED STONE GATEHOUSE + CITY WALLS + 6 WATCHTOWERS + RAMPART STAIRS!
            BuildCityPerimeterWallsAndGatehouse(townRoot.transform);

            // 2. CENTRAL SCULPTED FOUNTAIN PLAZA (0, -32) WITH GOTHIC STATUE, 4 WATER SPOUTS & 4 FLOWERBEDS!
            BuildCentralFountainAndFlowerbeds(townRoot.transform, new Vector3(0f, 0f, -32f));

            // 3. NORTH LANDMARK: GRAND COLONNADE TOWN HALL + 3D GOLDEN CLOCK & HANGING BELL TOWER (0, -56)!
            BuildTownHallAndBellTower(townRoot.transform, new Vector3(0f, 0f, -56f));

            // 4. WEST DISTRICT: INTRICATE BLACKSMITH FORGE (-16.5, -20) & GRAND TIMBER INN (-17.5, -41)
            BuildBlacksmithForge(townRoot.transform, new Vector3(-16.5f, 0f, -20f), weapons);
            BuildTimberInnTavern(townRoot.transform, new Vector3(-17.5f, 0f, -41f));

            // 5. EAST DISTRICT: ALCHEMIST APOTHECARY (+16.5, -20) & ADVENTURER'S GUILD HALL (+17.5, -41)
            BuildAlchemistApothecary(townRoot.transform, new Vector3(16.5f, 0f, -20f));
            BuildGuildHallAndQuestBoard(townRoot.transform, new Vector3(17.5f, 0f, -41f));

            // 6. INTRICATE HALF-TIMBER TOWN HOUSES WITH DORMERS & SHUTTERS flanking the North Square
            BuildHalfTimberHouse(townRoot.transform, "TownHouse_NorthWest", new Vector3(-16.5f, 0f, -55.5f), 22f, 8.2f, 5.4f, 6.4f, _roofTerracottaMat, _awningBlueMat, false, true, true);
            BuildHalfTimberHouse(townRoot.transform, "TownHouse_NorthEast", new Vector3( 16.5f, 0f, -55.5f), -22f, 8.2f, 5.4f, 6.4f, _roofSlateMat, _awningEmeraldMat, false, true, true);

            // 7. STREET CURBS, TALL WROUGHT-IRON LAMP POSTS, FESTIVE GARLANDS, MARKET STALLS & PHOTOGRAMMETRY PROPS!
            BuildMarketStall(townRoot.transform, "MarketStall_West", new Vector3(-9.4f, 0f, -31.5f),  90f, _awningGoldMat, _awningCreamMat);
            BuildMarketStall(townRoot.transform, "MarketStall_East", new Vector3( 9.4f, 0f, -31.5f), -90f, _awningRedMat, _awningCreamMat);
            BuildStreetCurbsLampsGarlandsAndPlanters(townRoot.transform);
            BuildTownWetCobblestonePuddles(terrain, townRoot.transform);

            // 8. 8 LIVING MIXAMO-ANIMATED TOWN NPCs — EACH WITH THEIR EXACT AUTHENTIC MEDIEVAL ROLE MODEL!
            var npcRoot = new GameObject("Town_Living_NPCs");
            npcRoot.transform.SetParent(townRoot.transform, false);

            // V38 Role-Appropriate Town Cast (Cohesive FantasyHumans artisans/guards + Anime Wuxian cameo, ZERO schoolgirl blacksmith!)
            var pBlacksmith = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyBlacksmithPath) ?? maleGuardPrefab;
            var pAlchemist  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyAlchemistPath)  ?? femalePrefab;
            var pCommander  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyCommanderPath)  ?? maleHeroPrefab;
            var pInnkeeper  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyInnkeeperPath)  ?? femaleRangerPrefab;
            var pVillager   = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyVillagerPath)   ?? femalePrefab;
            var pMaleAdv    = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath)    ?? maleHeroPrefab;
            var pFemaleAdv  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyFemaleAdvPath)  ?? femaleRangerPrefab;

            SpawnTownNpc(npcRoot.transform, terrain, pBlacksmith, weapons,
                "铁匠 · 欧冶子", "柏思科城锻造师 · 灵器淬炼", TownNpcRole.Blacksmith,
                "好钢配英雄！出城打怪掉的金币和精铁矿尽管拿来，我给你打最利的神兵！",
                0, 5, -10.4f, -19.0f, 90f, 0f);

            SpawnTownNpc(npcRoot.transform, terrain, pAlchemist, weapons,
                "炼金药师 · 苏婉", "灵药补给师 · 战利品交易", TownNpcRole.Alchemist,
                "旅人你好！备几瓶生命药水（按H喝药）和磨刀石（按V增伤）再出城吧，狼牙兽皮我高价收购哦！",
                0, -1, 10.5f, -20.0f, -90f, 0f);

            SpawnTownNpc(npcRoot.transform, terrain, pCommander, weapons,
                "势力议会 · 秦铁衣", "领地占领 / 红名悬赏", TownNpcRole.GuildMaster,
                "城外荒野区据点与红名通缉者猖獗，击败原生首领占领领地可获双倍灵力回复与战力加成！",
                0, 1, 11.2f, -40.5f, -90f, 0f);

            SpawnTownNpc(npcRoot.transform, terrain, pInnkeeper, weapons,
                "老板娘 · 林素", "城中客栈 · 灵质休整", TownNpcRole.Innkeeper,
                "累了就进旅馆歇歇脚，15金币吃顿热饭把体力灵力全补满，听说蓝溪湖中心岛藏着黄金宝箱呢！",
                0, -1, -11.2f, -40.5f, 90f, 0f);

            SpawnTownNpc(npcRoot.transform, terrain, pCommander, weapons,
                "巡城队长 · 赵虎", "古镇巡防卫兵", TownNpcRole.Guard,
                "新修的众生城门坚如磐石！城内绝对安全，一出城门东边就是狼匪前哨，记得先在铁匠铺强好武器！",
                0, 1, -4.4f, -24.5f, 0f, 7.2f);

            SpawnTownNpc(npcRoot.transform, terrain, pVillager, weapons,
                "镇民 · 阿兰", "集市花农", TownNpcRole.Villager,
                "广场四周种满鲜花，钟楼大钟整点都会映着阳光，东边山坡有座古迹篝火一直熄着呢。",
                0, -1, 3.3f, -24.2f, -30f, 5.2f);

            SpawnTownNpc(npcRoot.transform, terrain, pMaleAdv, weapons,
                "行商 · 沈墨", "四海货商", TownNpcRole.Villager,
                "把野外怪物营地守卫全部清光就能解开黄金宝箱的封印，里面全是金币和精铁矿！",
                0, -1, -3.1f, -39.6f, 45f, 5.6f);

            SpawnTownNpc(npcRoot.transform, terrain, pFemaleAdv, weapons,
                "冒险者 · 林溪", "老练猎手", TownNpcRole.Villager,
                "从北边木栈道跳进蓝溪湖可以一路游泳去湖心岛，水底清澈见底，记得留意空中的金色探索环！",
                0, 0, 5.2f, -44.0f, -135f, 5.5f);

            // V38 Balanced URP Warm Courtyard, Stall Interior, Well Canopy & Bell Tower Bounce Lights
            (Vector3 pos, float intensity, float range, string tag)[] courtyardFills =
            {
                (new Vector3(0f, 6.2f, -31f), 48f, 26f, "V38_CourtyardFill_Plaza"),
                (new Vector3(0f, 3.8f, -32.2f), 95f, 14f, "V38_WellCanopy_WarmGlow"),
                (new Vector3(-11.0f, 2.8f, -22.5f), 78f, 13f, "V38_MarketStall_LeftInterior"),
                (new Vector3(11.0f, 2.8f, -24.5f), 78f, 13f, "V38_MarketStall_RightInterior"),
                (new Vector3(-12.5f, 5.8f, -19.5f), 42f, 22f, "V38_CourtyardFill_MarketLeft"),
                (new Vector3(0f, 3.2f, -43.5f), 58f, 16f, "V38_BellTower_LowerFill"),
                (new Vector3(0f, 13.5f, -47.5f), 95f, 30f, "V38_BellTower_UpperFacade"),
                (new Vector3(0f, 7.5f, -49.5f), 85f, 24f, "V38_BellTower_LowerFacade"),
            };
            foreach (var cf in courtyardFills)
            {
                float gy = terrain != null ? terrain.SampleHeight(cf.pos) + terrain.transform.position.y : 0f;
                var cfGo = new GameObject(cf.tag);
                cfGo.transform.SetParent(npcRoot.transform.parent != null ? npcRoot.transform.parent : npcRoot.transform, true);
                cfGo.transform.position = new Vector3(cf.pos.x, gy + cf.pos.y, cf.pos.z);
                var cfLight = cfGo.AddComponent<Light>();
                cfLight.type = LightType.Point;
                cfLight.color = new Color(1.0f, 0.80f, 0.50f);
                cfLight.intensity = cf.intensity;
                cfLight.range = cf.range;
                cfLight.shadows = LightShadows.None;
            }

            // V38 Wide-Angle Warm Wash SpotLight aimed horizontally/upward at Bell Tower mid-lower brick facade
            float btWashY = terrain != null ? terrain.SampleHeight(new Vector3(0f, 0f, -43.5f)) + terrain.transform.position.y : 0f;
            var btWashGo = new GameObject("V38_BellTower_FacadeWash");
            btWashGo.transform.SetParent(npcRoot.transform.parent != null ? npcRoot.transform.parent : npcRoot.transform, true);
            btWashGo.transform.position = new Vector3(0f, btWashY + 6.5f, -43.5f);
            btWashGo.transform.LookAt(new Vector3(0f, btWashY + 8.0f, -55.5f));
            var btWash = btWashGo.AddComponent<Light>();
            btWash.type = LightType.Spot;
            btWash.spotAngle = 74f;
            btWash.innerSpotAngle = 44f;
            btWash.color = new Color(1.0f, 0.80f, 0.52f);
            btWash.intensity = 220f;
            btWash.range = 24f;
            btWash.shadows = LightShadows.None;

            SaveMeshLibrary();
            Debug.Log("🏰 [V10 众生古镇精密重建完成] 石拱城楼大门（铁栅栏+铰链双开包铁木门+火盆）+ 牛腿木构建筑（百叶窗/花箱/老虎窗/斜撑）+ 3D钟楼 + 喷泉雕像花坛 + 12种写实PBR街景道具！");
        }

        // ==================== PERSISTENT WORLD-UV MESH LIBRARY ====================
        private static void BeginMeshLibrary()
        {
            _meshCache = new Dictionary<string, Mesh>();
            _meshLibRoot = null;
            string dir = Path.GetDirectoryName(MeshLibPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(MeshLibPath)) AssetDatabase.DeleteAsset(MeshLibPath);
        }

        private static void RegisterMeshAsset(string key, Mesh m)
        {
            m.name = key;
            if (_meshLibRoot == null)
            {
                AssetDatabase.CreateAsset(m, MeshLibPath);
                _meshLibRoot = m;
            }
            else
            {
                AssetDatabase.AddObjectToAsset(m, _meshLibRoot);
            }
            _meshCache[key] = m;
        }

        private static void SaveMeshLibrary()
        {
            AssetDatabase.SaveAssets();
        }

        private static Mesh GetOrCreateWorldUvBox(Vector3 size, float uvMeters)
        {
            string key = $"Box_{size.x:F2}_{size.y:F2}_{size.z:F2}_{uvMeters:F2}";
            if (_meshCache.TryGetValue(key, out var cached)) return cached;

            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            float inv = 1f / Mathf.Max(0.2f, uvMeters);
            float ux = size.x * inv, uy = size.y * inv, uz = size.z * inv;

            Vector3[] v =
            {
                new Vector3(-hx, -hy,  hz), new Vector3( hx, -hy,  hz), new Vector3( hx,  hy,  hz), new Vector3(-hx,  hy,  hz),
                new Vector3( hx, -hy, -hz), new Vector3(-hx, -hy, -hz), new Vector3(-hx,  hy, -hz), new Vector3( hx,  hy, -hz),
                new Vector3( hx, -hy,  hz), new Vector3( hx, -hy, -hz), new Vector3( hx,  hy, -hz), new Vector3( hx,  hy,  hz),
                new Vector3(-hx, -hy, -hz), new Vector3(-hx, -hy,  hz), new Vector3(-hx,  hy,  hz), new Vector3(-hx,  hy, -hz),
                new Vector3(-hx,  hy,  hz), new Vector3( hx,  hy,  hz), new Vector3( hx,  hy, -hz), new Vector3(-hx,  hy, -hz),
                new Vector3(-hx, -hy, -hz), new Vector3( hx, -hy, -hz), new Vector3( hx, -hy,  hz), new Vector3(-hx, -hy,  hz),
            };
            Vector3[] n =
            {
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.back,    Vector3.back,    Vector3.back,    Vector3.back,
                Vector3.right,   Vector3.right,   Vector3.right,   Vector3.right,
                Vector3.left,    Vector3.left,    Vector3.left,    Vector3.left,
                Vector3.up,      Vector3.up,      Vector3.up,      Vector3.up,
                Vector3.down,    Vector3.down,    Vector3.down,    Vector3.down,
            };
            Vector2[] uv =
            {
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(uz, 0), new Vector2(uz, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(uz, 0), new Vector2(uz, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uz), new Vector2(0, uz),
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uz), new Vector2(0, uz),
            };
            int[] tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int b = f * 4, t = f * 6;
                tris[t] = b; tris[t + 1] = b + 1; tris[t + 2] = b + 2;
                tris[t + 3] = b; tris[t + 4] = b + 2; tris[t + 5] = b + 3;
            }
            var mesh = new Mesh { vertices = v, normals = n, uv = uv, triangles = tris };
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            RegisterMeshAsset(key, mesh);
            return mesh;
        }

        private static Mesh GetOrCreateGableMesh(float width, float depth, float height, float uvMeters)
        {
            string key = $"Gable_{width:F2}_{depth:F2}_{height:F2}_{uvMeters:F2}";
            if (_meshCache.TryGetValue(key, out var cached)) return cached;

            float hw = width * 0.5f, hd = depth * 0.5f;
            float inv = 1f / Mathf.Max(0.2f, uvMeters);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector2 uva, Vector2 uvb, Vector2 uvc)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(uva); uvs.Add(uvb); uvs.Add(uvc);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }
            AddTri(new Vector3( hw, 0f,  hd), new Vector3( hw, 0f, -hd), new Vector3( hw, height, 0f), new Vector2(0f, 0f), new Vector2(depth * inv, 0f), new Vector2(hd * inv, height * inv));
            AddTri(new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f,  hd), new Vector3(-hw, height, 0f), new Vector2(0f, 0f), new Vector2(depth * inv, 0f), new Vector2(hd * inv, height * inv));

            var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            RegisterMeshAsset(key, mesh);
            return mesh;
        }

        private static Mesh GetOrCreatePyramidMesh(float width, float depth, float height, float uvMeters)
        {
            string key = $"Pyr_{width:F2}_{depth:F2}_{height:F2}_{uvMeters:F2}";
            if (_meshCache.TryGetValue(key, out var cached)) return cached;

            float hw = width * 0.5f, hd = depth * 0.5f;
            float inv = 1f / Mathf.Max(0.2f, uvMeters);
            float slopeLen = Mathf.Sqrt(hw * hw + height * height);
            Vector3 apex = new Vector3(0f, height, 0f);
            Vector3 fl = new Vector3(-hw, 0f,  hd);
            Vector3 fr = new Vector3( hw, 0f,  hd);
            Vector3 br = new Vector3( hw, 0f, -hd);
            Vector3 bl = new Vector3(-hw, 0f, -hd);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void AddFace(Vector3 a, Vector3 b, Vector3 c, float baseW)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(baseW * inv, 0f));
                uvs.Add(new Vector2(baseW * 0.5f * inv, slopeLen * inv));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }
            AddFace(fl, fr, apex, width);
            AddFace(fr, br, apex, depth);
            AddFace(br, bl, apex, width);
            AddFace(bl, fl, apex, depth);

            int bi = verts.Count;
            verts.Add(bl); verts.Add(br); verts.Add(fr); verts.Add(fl);
            uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
            tris.Add(bi); tris.Add(bi + 1); tris.Add(bi + 2);
            tris.Add(bi); tris.Add(bi + 2); tris.Add(bi + 3);

            var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            RegisterMeshAsset(key, mesh);
            return mesh;
        }

        /// <summary>True 3D curved barrel-vault stone spandrel archway (16 segments, 100% outward normals + world UVs!)</summary>
        private static Mesh GetOrCreateStoneArchMesh(float halfSpan, float archRise, float totalHeight, float depth, float uvMeters)
        {
            string key = $"Arch_{halfSpan:F2}_{archRise:F2}_{totalHeight:F2}_{depth:F2}";
            if (_meshCache.TryGetValue(key, out var cached)) return cached;

            const int segs = 16;
            float hz = depth * 0.5f;
            float inv = 1f / Mathf.Max(0.2f, uvMeters);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            float arcAccum = 0f;
            for (int i = 0; i < segs; i++)
            {
                float t0 = Mathf.PI * (1f - (float)i / segs);
                float t1 = Mathf.PI * (1f - (float)(i + 1) / segs);
                float x0 = Mathf.Cos(t0) * halfSpan, y0 = Mathf.Sin(t0) * archRise;
                float x1 = Mathf.Cos(t1) * halfSpan, y1 = Mathf.Sin(t1) * archRise;
                float segLen = Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1));

                Vector3 p0F = new Vector3(x0, y0,  hz), p1F = new Vector3(x1, y1,  hz);
                Vector3 t0F = new Vector3(x0, totalHeight,  hz), t1F = new Vector3(x1, totalHeight,  hz);
                Vector3 p0B = new Vector3(x0, y0, -hz), p1B = new Vector3(x1, y1, -hz);
                Vector3 t0B = new Vector3(x0, totalHeight, -hz), t1B = new Vector3(x1, totalHeight, -hz);

                // Front Spandrel (+Z)
                AddQuad(p0F, p1F, t1F, t0F,
                    new Vector2((x0 + halfSpan) * inv, y0 * inv),
                    new Vector2((x1 + halfSpan) * inv, y1 * inv),
                    new Vector2((x1 + halfSpan) * inv, totalHeight * inv),
                    new Vector2((x0 + halfSpan) * inv, totalHeight * inv));

                // Back Spandrel (-Z)
                AddQuad(p1B, p0B, t0B, t1B,
                    new Vector2((x1 + halfSpan) * inv, y1 * inv),
                    new Vector2((x0 + halfSpan) * inv, y0 * inv),
                    new Vector2((x0 + halfSpan) * inv, totalHeight * inv),
                    new Vector2((x1 + halfSpan) * inv, totalHeight * inv));

                // Underside Curved Barrel-Vault Tunnel Soffit (facing inward/downward!)
                AddQuad(p0F, p0B, p1B, p1F,
                    new Vector2(0f, arcAccum * inv),
                    new Vector2(depth * inv, arcAccum * inv),
                    new Vector2(depth * inv, (arcAccum + segLen) * inv),
                    new Vector2(0f, (arcAccum + segLen) * inv));

                // Top Bridge Deck Surface (+Y)
                AddQuad(t0F, t1F, t1B, t0B,
                    new Vector2((x0 + halfSpan) * inv, 0f),
                    new Vector2((x1 + halfSpan) * inv, 0f),
                    new Vector2((x1 + halfSpan) * inv, depth * inv),
                    new Vector2((x0 + halfSpan) * inv, depth * inv));

                arcAccum += segLen;
            }

            var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            RegisterMeshAsset(key, mesh);
            return mesh;
        }

        // ==================== PBR MATERIALS ====================
        private static void PrepareTownMaterials()
        {
            _brickMat = CreateTownPBRMat("Town_Brick", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.84f, 0.78f, 0.71f), 0.14f, 1.2f);
            _stoneTrimMat = CreateTownPBRMat("Town_StoneTrim", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.68f, 0.66f, 0.63f), 0.20f, 0.85f);
            _darkStoneMat = CreateTownPBRMat("Town_DarkStone", "Assets/Art/Textures/Town/brick_diff.jpg", "Assets/Art/Textures/Town/brick_nor.jpg", new Color(0.46f, 0.45f, 0.44f), 0.22f, 1.0f);
            _plasterMat = CreateTownPBRMat("Town_Plaster", "Assets/Art/Textures/Town/plaster_diff.jpg", "Assets/Art/Textures/Town/plaster_nor.jpg", new Color(0.94f, 0.90f, 0.82f), 0.08f, 0.95f);
            _woodMat = CreateTownPBRMat("Town_DarkWood", "Assets/Art/Textures/Town/wood_diff.jpg", "Assets/Art/Textures/Town/wood_nor.jpg", new Color(0.78f, 0.64f, 0.48f), 0.16f, 1.05f);
            _darkTimberMat = CreateTownPBRMat("Town_DeepTimber", "Assets/Art/Textures/Town/wood_diff.jpg", "Assets/Art/Textures/Town/wood_nor.jpg", new Color(0.64f, 0.50f, 0.38f), 0.18f, 1.15f);
            _roofSlateMat = CreateTownPBRMat("Town_RoofSlate", "Assets/Art/Textures/Town/roof_diff.jpg", "Assets/Art/Textures/Town/roof_nor.jpg", new Color(0.36f, 0.44f, 0.56f), 0.24f, 1.3f);
            _roofTerracottaMat = CreateTownPBRMat("Town_RoofTerra", "Assets/Art/Textures/Town/roof_diff.jpg", "Assets/Art/Textures/Town/roof_nor.jpg", new Color(0.82f, 0.42f, 0.30f), 0.22f, 1.3f);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            _ironMat = CreateSimpleMat("Town_Iron", lit, new Color(0.24f, 0.26f, 0.30f), 0.56f, 0.72f);
            _goldTrimMat = CreateSimpleMat("Town_GoldTrim", lit, new Color(0.96f, 0.78f, 0.34f), 0.54f, 0.28f);
            _goldTrimMat.EnableKeyword("_EMISSION");
            _goldTrimMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            _goldTrimMat.SetColor("_EmissionColor", new Color(0.58f, 0.40f, 0.08f));
            EditorUtility.SetDirty(_goldTrimMat);
            _clockFaceMat = CreateSimpleMat("Town_ClockFace", lit, new Color(0.11f, 0.16f, 0.26f), 0.45f, 0.25f);
            _awningRedMat = CreateSimpleMat("Town_AwningRed", lit, new Color(0.68f, 0.19f, 0.16f), 0.06f, 0f);
            _awningEmeraldMat = CreateSimpleMat("Town_AwningEmerald", lit, new Color(0.17f, 0.46f, 0.34f), 0.06f, 0f);
            _awningGoldMat = CreateSimpleMat("Town_AwningGold", lit, new Color(0.78f, 0.56f, 0.20f), 0.06f, 0f);
            _awningBlueMat = CreateSimpleMat("Town_AwningBlue", lit, new Color(0.22f, 0.34f, 0.48f), 0.08f, 0f);
            _awningCreamMat = CreateSimpleMat("Town_AwningCream", lit, new Color(0.92f, 0.87f, 0.76f), 0.05f, 0f);
            _parchmentMat = CreateSimpleMat("Town_Parchment", lit, new Color(0.94f, 0.88f, 0.72f), 0.05f, 0f);
            _soilMat = CreateSimpleMat("Town_GardenSoil", lit, new Color(0.24f, 0.18f, 0.13f), 0.05f, 0f);
            _flowerPinkMat = CreateSimpleMat("Town_FlowerPink", lit, new Color(0.92f, 0.38f, 0.48f), 0.1f, 0f);
            _flowerGoldMat = CreateSimpleMat("Town_FlowerGold", lit, new Color(0.96f, 0.76f, 0.22f), 0.1f, 0f);
            _flowerBlueMat = CreateSimpleMat("Town_FlowerBlue", lit, new Color(0.32f, 0.58f, 0.92f), 0.1f, 0f);

            _windowGlowMat = new Material(lit) { enableInstancing = true };
            _windowGlowMat.SetColor("_BaseColor", new Color(0.92f, 0.68f, 0.34f));
            _windowGlowMat.SetFloat("_Smoothness", 0.78f);
            _windowGlowMat.EnableKeyword("_EMISSION");
            _windowGlowMat.SetColor("_EmissionColor", new Color(0.75f, 0.46f, 0.15f));
            AssetDatabase.CreateAsset(_windowGlowMat, "Assets/Generated/PBRMats/Town_WarmWindow.mat");

            _emberGlowMat = new Material(lit) { enableInstancing = true };
            _emberGlowMat.SetColor("_BaseColor", new Color(0.95f, 0.32f, 0.06f));
            _emberGlowMat.EnableKeyword("_EMISSION");
            _emberGlowMat.SetColor("_EmissionColor", new Color(1.75f, 0.52f, 0.08f));
            AssetDatabase.CreateAsset(_emberGlowMat, "Assets/Generated/PBRMats/Town_ForgeEmbers.mat");

            Shader waterShader = Shader.Find("ZhongshengBOTW/FountainPoolWater")
                              ?? Shader.Find("ZhongshengBOTW/StylizedWater")
                              ?? Shader.Find("ZhongshengBOTW/RealisticLakeWater");
            if (waterShader != null && waterShader.name == "ZhongshengBOTW/FountainPoolWater")
            {
                _fountainWaterMat = new Material(waterShader) { enableInstancing = true };
                _fountainWaterMat.SetColor("_ShallowColor", new Color(0.18f, 0.64f, 0.68f, 1f));
                _fountainWaterMat.SetColor("_DeepColor", new Color(0.06f, 0.32f, 0.48f, 1f));
                _fountainWaterMat.SetColor("_FoamColor", new Color(0.94f, 0.97f, 1.00f, 1f));
                _fountainWaterMat.SetFloat("_WaveSpeed", 1.15f);
                _fountainWaterMat.SetFloat("_NormalStrength", 0.35f);
                _fountainWaterMat.SetFloat("_ReflectStrength", 0.78f);
                var skyCube = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/ScannedAAA/Sky4K/puresky_4k.hdr");
                if (skyCube != null) _fountainWaterMat.SetTexture("_SkyCube", skyCube);
            }
            else if (waterShader != null && waterShader.name == "ZhongshengBOTW/RealisticLakeWater")
            {
                _fountainWaterMat = new Material(waterShader) { enableInstancing = true };
                _fountainWaterMat.SetColor("_ShallowColor", new Color(0.10f, 0.52f, 0.50f, 1f));
                _fountainWaterMat.SetColor("_MidColor", new Color(0.04f, 0.28f, 0.44f, 1f));
                _fountainWaterMat.SetColor("_DeepColor", new Color(0.02f, 0.14f, 0.28f, 1f));
                _fountainWaterMat.SetColor("_FoamColor", new Color(0.92f, 0.97f, 1.00f, 1f));
                _fountainWaterMat.SetFloat("_DepthFade", 1.8f);
                _fountainWaterMat.SetFloat("_FoamDistance", 0.32f);
                _fountainWaterMat.SetFloat("_WaveSpeed", 1.15f);
                _fountainWaterMat.SetFloat("_NormalStrength", 0.42f);
                _fountainWaterMat.SetFloat("_ReflectStrength", 0.95f);
                var skyCube = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/ScannedAAA/Sky4K/puresky_4k.hdr");
                if (skyCube != null) _fountainWaterMat.SetTexture("_SkyCube", skyCube);
            }
            else if (waterShader != null)
            {
                _fountainWaterMat = new Material(waterShader) { enableInstancing = true };
                _fountainWaterMat.SetColor("_ShallowColor", new Color(0.24f, 0.72f, 0.80f, 0.86f));
                _fountainWaterMat.SetColor("_DeepColor", new Color(0.08f, 0.36f, 0.54f, 0.94f));
                _fountainWaterMat.SetColor("_FoamColor", new Color(0.88f, 0.96f, 1.00f, 1.0f));
                _fountainWaterMat.SetFloat("_WaveSpeed", 1.15f);
            }
            else
            {
                _fountainWaterMat = new Material(lit) { enableInstancing = true };
                _fountainWaterMat.SetColor("_BaseColor", new Color(0.18f, 0.56f, 0.70f, 0.90f));
                _fountainWaterMat.SetFloat("_Smoothness", 0.94f);
                _fountainWaterMat.SetFloat("_Metallic", 0.05f);
            }
            AssetDatabase.CreateAsset(_fountainWaterMat, "Assets/Generated/PBRMats/Town_FountainWater.mat");
        }

        private static Material CreateTownPBRMat(string name, string diffPath, string norPath, Color tint, float smooth, float bumpScale)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            var d = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
            if (d != null) m.SetTexture("_BaseMap", d);
            if (n != null)
            {
                m.SetTexture("_BumpMap", n);
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, $"Assets/Generated/PBRMats/{name}.mat");
            return m;
        }

        private static Material CreateSimpleMat(string name, Shader sh, Color col, float smooth, float metal)
        {
            var m = new Material(sh) { enableInstancing = true };
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            AssetDatabase.CreateAsset(m, $"Assets/Generated/PBRMats/{name}.mat");
            return m;
        }

        // ==================== 1. MONUMENTAL FORTIFIED GATEHOUSE & CITY WALLS ====================
        private static void BuildCityPerimeterWallsAndGatehouse(Transform parent)
        {
            var walls = new GameObject("Town_Stone_Walls_And_Gatehouse");
            walls.transform.SetParent(parent, false);

            // Front Curtain Walls flanking the Gatehouse Watchtowers (X = -30..-9.5 and +9.5..+30)
            AddUvBox(walls.transform, "Wall_FrontLeft",  new Vector3(-19.8f, 2.55f, -6.2f), new Vector3(21.2f, 5.2f, 1.7f), _brickMat, 2.5f, true);
            AddUvBox(walls.transform, "Wall_FrontRight", new Vector3( 19.8f, 2.55f, -6.2f), new Vector3(21.2f, 5.2f, 1.7f), _brickMat, 2.5f, true);
            AddUvBox(walls.transform, "Plinth_FL", new Vector3(-19.8f, 0.35f, -6.2f), new Vector3(21.2f, 0.7f, 2.05f), _darkStoneMat, 2.2f, false, false);
            AddUvBox(walls.transform, "Plinth_FR", new Vector3( 19.8f, 0.35f, -6.2f), new Vector3(21.2f, 0.7f, 2.05f), _darkStoneMat, 2.2f, false, false);
            AddUvBox(walls.transform, "Coping_FL", new Vector3(-19.8f, 5.22f, -6.2f), new Vector3(21.4f, 0.28f, 2.05f), _stoneTrimMat, 2.2f, true, false);
            AddUvBox(walls.transform, "Coping_FR", new Vector3( 19.8f, 5.22f, -6.2f), new Vector3(21.4f, 0.28f, 2.05f), _stoneTrimMat, 2.2f, true, false);

            // Stone Buttresses along front curtain walls for fortress relief!
            foreach (float bx in new[] { -14.5f, -22.5f, 14.5f, 22.5f })
            {
                AddUvBox(walls.transform, $"Buttress_{bx}", new Vector3(bx, 2.3f, -5.25f), new Vector3(1.1f, 4.6f, 0.75f), _stoneTrimMat, 2.0f, true, true);
                AddUvBox(walls.transform, $"ButtressCap_{bx}", new Vector3(bx, 4.7f, -5.20f), new Vector3(1.22f, 0.24f, 0.85f), _darkStoneMat, 1.8f, false, false);
            }

            // West, East, and North City Perimeter Walls
            AddUvBox(walls.transform, "Wall_West",  new Vector3(-30.0f, 2.55f, -35.5f), new Vector3(1.7f, 5.2f, 59f), _brickMat, 2.5f, true);
            AddUvBox(walls.transform, "Wall_East",  new Vector3( 30.0f, 2.55f, -35.5f), new Vector3(1.7f, 5.2f, 59f), _brickMat, 2.5f, true);
            AddUvBox(walls.transform, "Wall_North", new Vector3(  0.0f, 2.55f, -65.0f), new Vector3(61f, 5.2f, 1.7f), _brickMat, 2.5f, true);
            AddUvBox(walls.transform, "Coping_W", new Vector3(-30.0f, 5.22f, -35.5f), new Vector3(2.05f, 0.28f, 59.2f), _stoneTrimMat, 2.2f, true, false);
            AddUvBox(walls.transform, "Coping_E", new Vector3( 30.0f, 5.22f, -35.5f), new Vector3(2.05f, 0.28f, 59.2f), _stoneTrimMat, 2.2f, true, false);
            AddUvBox(walls.transform, "Coping_N", new Vector3(  0.0f, 5.22f, -65.0f), new Vector3(61.2f, 0.28f, 2.05f), _stoneTrimMat, 2.2f, true, false);

            // Crenellations / Merlons along front & side walls
            for (int i = 0; i < 6; i++)
            {
                float bx = 11.2f + i * 3.1f;
                AddUvBox(walls.transform, $"Merlon_L_{i}", new Vector3(-bx, 5.75f, -6.2f), new Vector3(1.45f, 0.90f, 1.85f), _brickMat, 2.2f, true, false);
                AddUvBox(walls.transform, $"Merlon_R_{i}", new Vector3( bx, 5.75f, -6.2f), new Vector3(1.45f, 0.90f, 1.85f), _brickMat, 2.2f, true, false);
            }
            for (int i = 0; i < 10; i++)
            {
                float bz = -11.0f - i * 5.4f;
                AddUvBox(walls.transform, $"Merlon_W_{i}", new Vector3(-30.0f, 5.75f, bz), new Vector3(1.85f, 0.90f, 1.8f), _brickMat, 2.2f, true, false);
                AddUvBox(walls.transform, $"Merlon_E_{i}", new Vector3( 30.0f, 5.75f, bz), new Vector3(1.85f, 0.90f, 1.8f), _brickMat, 2.2f, true, false);
            }

            // Inner Stone Rampart Stairs climbing up the front walls from inside the city!
            BuildRampartStairs(walls.transform, new Vector3(-18.5f, 0f, -7.85f), 1f);
            BuildRampartStairs(walls.transform, new Vector3( 18.5f, 0f, -7.85f), -1f);

            // MONUMENTAL FORTIFIED STONE GATEHOUSE SPANNING BETWEEN THE TWO GATEHOUSE WATCHTOWERS!
            BuildMonumentalGatehouse(walls.transform, new Vector3(0f, 0f, -6.2f));

            // 2 Gatehouse Watchtowers + 4 Corner Watchtowers with Corner Stone Quoins & 4-Sided Slate Spires!
            Vector3[] towers =
            {
                new Vector3(-7.6f, 0f, -6.2f), new Vector3( 7.6f, 0f, -6.2f),
                new Vector3(-30.0f, 0f, -6.2f), new Vector3( 30.0f, 0f, -6.2f),
                new Vector3(-30.0f, 0f, -65.0f), new Vector3( 30.0f, 0f, -65.0f)
            };
            for (int i = 0; i < towers.Length; i++)
            {
                bool gateTower = i < 2;
                float h = gateTower ? 15.8f : 13.8f;
                var tw = new GameObject($"Watchtower_{i}");
                tw.transform.SetParent(walls.transform, false);
                tw.transform.localPosition = towers[i];

                string towerAsset = gateTower
                    ? $"{MasterModelLibrary.Modular}/PointyTower.glb"
                    : (i % 2 == 0 ? $"{MasterModelLibrary.Modular}/LargeTower.glb" : $"{MasterModelLibrary.Modular}/LargeSquareTowerBricks.glb");
                MasterModelLibrary.PlaceFittedModel(
                    towerAsset, tw.transform, Vector3.zero, (i < 4 ? 0f : 180f),
                    h, 5.2f, 0.1f,
                    addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f,
                    tintOverride: new Color(0.84f, 0.77f, 0.69f));

                if (gateTower)
                {
                    MasterModelLibrary.PlaceFittedModel(
                        $"{MasterModelLibrary.Modular}/Banner.glb", tw.transform,
                        new Vector3(0f, 3.8f, 2.35f), 0f,
                        2.8f, 1.4f, 0f,
                        addCollider: false, useMeshCollider: false, castShadow: false, lodCullRelH: 0.015f);
                }

                var ez = tw.AddComponent<GrassExclusionZone>();
                ez.radius = 4.4f;
            }
        }

        /// <summary>
        /// REPAIRED MONUMENTAL FORTIFIED CITY GATEHOUSE:
        /// Locked seamlessly into the two Gatehouse Watchtowers (X = -5.65 to +5.65), featuring:
        /// - Twin massive stone gate piers with stepped plinths & stone impost capitals
        /// - True 16-segment curved barrel-vault stone archway + 13 raised stone voussoirs + carved keystone
        /// - Overhead stone gatehouse bridge with machicolation corbels, battlements, crest relief & banners
        /// - Raised forged-iron portcullis (with plenty of clear headroom!)
        /// - Massive Iron-Bound Oak Double City Gates hinged DIRECTLY into the inner stone piers (zero gap!)
        /// - Flanking roaring fire braziers on stone pedestals!
        /// </summary>
        private static void BuildMonumentalGatehouse(Transform parent, Vector3 pos)
        {
            var gh = new GameObject("Monumental_City_Gatehouse");
            gh.transform.SetParent(parent, false);
            gh.transform.localPosition = pos;

            const float pierOuterX = 5.65f;
            const float halfSpan   = 3.25f; // Clear 6.5m wide grand arched roadway!
            const float pierWidth  = pierOuterX - halfSpan; // 2.40m solid masonry pier on each side!
            const float pierCenterX = halfSpan + pierWidth * 0.5f; // ±4.45m
            const float tunnelDepth = 3.65f;
            const float springY     = 3.05f;
            const float archRise    = 2.15f; // Arch crown at Y = 5.20m
            const float bridgeTopY  = 6.45f;

            // 1. Solid Left & Right Stone Gate Piers locked flush to both Watchtowers!
            foreach (float side in new[] { -1f, 1f })
            {
                string tag = side < 0 ? "L" : "R";
                float cx = side * pierCenterX;
                AddUvBox(gh.transform, $"GatePier_{tag}", new Vector3(cx, bridgeTopY * 0.5f, 0f), new Vector3(pierWidth, bridgeTopY, tunnelDepth), _brickMat, 2.3f, true, true);
                // Stepped outer/inner plinth base + impost molding where the arch springs!
                AddUvBox(gh.transform, $"GatePlinth_{tag}", new Vector3(cx, 0.42f, 0f), new Vector3(pierWidth + 0.24f, 0.84f, tunnelDepth + 0.36f), _darkStoneMat, 2.0f, false, false);
                AddUvBox(gh.transform, $"GateImpost_{tag}", new Vector3(cx, springY, 0f), new Vector3(pierWidth + 0.26f, 0.32f, tunnelDepth + 0.32f), _stoneTrimMat, 2.0f, false, false);
                // Front decorative chamfered stone pilaster framing the grand archway
                AddUvBox(gh.transform, $"GatePilasterF_{tag}", new Vector3(side * (halfSpan + 0.52f), bridgeTopY * 0.5f,  tunnelDepth * 0.5f + 0.14f), new Vector3(0.76f, bridgeTopY - 0.1f, 0.32f), _stoneTrimMat, 2.0f, false, false);
                AddUvBox(gh.transform, $"GatePilasterB_{tag}", new Vector3(side * (halfSpan + 0.52f), bridgeTopY * 0.5f, -tunnelDepth * 0.5f - 0.14f), new Vector3(0.76f, bridgeTopY - 0.1f, 0.32f), _stoneTrimMat, 2.0f, false, false);
            }

            // 2. True Curved Barrel-Vault Stone Spandrel Archway spanning X = -3.25..+3.25!
            var archGo = new GameObject("StoneBarrelVaultArch");
            archGo.transform.SetParent(gh.transform, false);
            archGo.transform.localPosition = new Vector3(0f, springY, 0f);
            var mf = archGo.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateStoneArchMesh(halfSpan, archRise, bridgeTopY - springY, tunnelDepth, 2.3f);
            var mr = archGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _brickMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            // Solid overhead arch collider (starts above 5.25m so players walk/jump freely underneath!)
            var archCol = archGo.AddComponent<BoxCollider>();
            archCol.center = new Vector3(0f, archRise + 0.65f, 0f);
            archCol.size = new Vector3(halfSpan * 2f, 1.3f, tunnelDepth);

            // 3. 13 Sculpted Raised Stone Voussoirs + Protruding Carved Keystone on Front & Back Faces!
            const int voussoirs = 13;
            for (int i = 0; i < voussoirs; i++)
            {
                float frac = (i + 0.5f) / voussoirs;
                float theta = Mathf.PI * (1f - frac);
                float vx = Mathf.Cos(theta) * (halfSpan + 0.14f);
                float vy = springY + Mathf.Sin(theta) * (archRise + 0.14f);
                bool isKeystone = (i == voussoirs / 2);
                float angleDeg = (theta - Mathf.PI * 0.5f) * Mathf.Rad2Deg;
                Vector3 vSize = isKeystone ? new Vector3(0.68f, 0.96f, 0.42f) : new Vector3(0.56f, 0.62f, 0.28f);
                Material vMat = isKeystone ? _stoneTrimMat : ((i % 2 == 0) ? _stoneTrimMat : _darkStoneMat);

                foreach (float zSign in new[] { 1f, -1f })
                {
                    var vGo = AddUvBox(gh.transform, $"Voussoir_{i}_{zSign}", new Vector3(vx, vy, zSign * (tunnelDepth * 0.5f + 0.08f)), vSize, vMat, 1.6f, false, false);
                    vGo.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                }
            }

            // 4. Overhead Gatehouse Battlement Bridge, Stone Machicolation Corbels, Parapet & Gilded Crest!
            AddUvBox(gh.transform, "BridgeCornice", new Vector3(0f, bridgeTopY + 0.16f, 0f), new Vector3(11.6f, 0.34f, tunnelDepth + 0.58f), _stoneTrimMat, 2.2f, true, true);
            for (int c = -4; c <= 4; c++)
            {
                AddUvBox(gh.transform, $"BridgeCorbelF_{c}", new Vector3(c * 1.15f, bridgeTopY - 0.16f,  tunnelDepth * 0.5f + 0.18f), new Vector3(0.32f, 0.52f, 0.38f), _darkStoneMat, 1.2f, false, false);
                AddUvBox(gh.transform, $"BridgeCorbelB_{c}", new Vector3(c * 1.15f, bridgeTopY - 0.16f, -tunnelDepth * 0.5f - 0.18f), new Vector3(0.32f, 0.52f, 0.38f), _darkStoneMat, 1.2f, false, false);
            }
            // Upper Bridge Parapet Wall + Crenellations + Central Ornate Gable Crest!
            AddUvBox(gh.transform, "BridgeParapetF", new Vector3(0f, bridgeTopY + 0.82f,  tunnelDepth * 0.5f + 0.04f), new Vector3(11.4f, 1.05f, 0.48f), _brickMat, 2.2f, true, true);
            AddUvBox(gh.transform, "BridgeParapetB", new Vector3(0f, bridgeTopY + 0.82f, -tunnelDepth * 0.5f - 0.04f), new Vector3(11.4f, 1.05f, 0.48f), _brickMat, 2.2f, true, true);
            for (int m = -4; m <= 4; m++)
            {
                if (Mathf.Abs(m) <= 1) continue; // Center reserved for grand Town Crest Arch!
                AddUvBox(gh.transform, $"BridgeMerlonF_{m}", new Vector3(m * 1.25f, bridgeTopY + 1.62f,  tunnelDepth * 0.5f + 0.04f), new Vector3(0.75f, 0.62f, 0.54f), _stoneTrimMat, 1.8f, true, false);
                AddUvBox(gh.transform, $"BridgeMerlonB_{m}", new Vector3(m * 1.25f, bridgeTopY + 1.62f, -tunnelDepth * 0.5f - 0.04f), new Vector3(0.75f, 0.62f, 0.54f), _stoneTrimMat, 1.8f, true, false);
            }
            // Grand Central Gatehouse Crest Pediment ("众生之门" Monumental Plaque!)
            AddUvBox(gh.transform, "GateCrestStone", new Vector3(0f, bridgeTopY + 1.48f, tunnelDepth * 0.5f + 0.10f), new Vector3(3.6f, 1.65f, 0.56f), _stoneTrimMat, 2.0f, true, true);
            AddUvBox(gh.transform, "GateCrestCap",   new Vector3(0f, bridgeTopY + 2.38f, tunnelDepth * 0.5f + 0.12f), new Vector3(3.95f, 0.24f, 0.70f), _darkStoneMat, 2.0f, false, false);
            AddUvBox(gh.transform, "GateCrestPlaque",new Vector3(0f, bridgeTopY + 1.48f, tunnelDepth * 0.5f + 0.40f), new Vector3(2.85f, 1.05f, 0.12f), _darkTimberMat, 1.5f, false, false);
            AddUvBox(gh.transform, "GateCrestGoldBorder", new Vector3(0f, bridgeTopY + 1.48f, tunnelDepth * 0.5f + 0.45f), new Vector3(2.55f, 0.78f, 0.06f), _awningRedMat, 1.2f, false, false);
            AddUvBox(gh.transform, "GateCrestEmblemH", new Vector3(0f, bridgeTopY + 1.48f, tunnelDepth * 0.5f + 0.51f), new Vector3(1.85f, 0.18f, 0.06f), _goldTrimMat, 1.0f, false, false);
            AddUvBox(gh.transform, "GateCrestDiamond", new Vector3(0f, bridgeTopY + 1.48f, tunnelDepth * 0.5f + 0.53f), new Vector3(0.56f, 0.56f, 0.08f), _goldTrimMat, 1.0f, false, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // 5. Raised Forged-Iron Portcullis tucked cleanly in the upper archway slot (Y = 3.75..5.30m — plenty of clearance!)
            var portcullis = new GameObject("Raised_Iron_Portcullis");
            portcullis.transform.SetParent(gh.transform, false);
            portcullis.transform.localPosition = new Vector3(0f, 4.42f, 1.15f);
            for (int b = -5; b <= 5; b++)
            {
                float bx = b * 0.58f;
                AddUvBox(portcullis.transform, $"PortBarV_{b}", new Vector3(bx, 0f, 0f), new Vector3(0.10f, 1.55f, 0.10f), _ironMat, 1f, false, false);
                // Forged iron bottom spike tip
                AddUvBox(portcullis.transform, $"PortSpike_{b}", new Vector3(bx, -0.86f, 0f), new Vector3(0.08f, 0.22f, 0.08f), _ironMat, 1f, false, false).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            AddUvBox(portcullis.transform, "PortRailBot", new Vector3(0f, -0.62f, 0f), new Vector3(6.35f, 0.13f, 0.14f), _ironMat, 1f, false, false);
            AddUvBox(portcullis.transform, "PortRailMid", new Vector3(0f, -0.05f, 0f), new Vector3(6.35f, 0.13f, 0.14f), _ironMat, 1f, false, false);
            AddUvBox(portcullis.transform, "PortRailTop", new Vector3(0f,  0.52f, 0f), new Vector3(6.35f, 0.13f, 0.14f), _ironMat, 1f, false, false);

            // 6. MASSIVE IRON-BOUND OAK DOUBLE CITY GATES — HINGED DIRECTLY INTO LEFT & RIGHT STONE PIERS (ZERO GAP!)
            BuildHingedOakCityGateLeaf(gh.transform, "CityGateLeaf_Left",  new Vector3(-halfSpan + 0.05f, 0f, -0.35f), +1f,  84f);
            BuildHingedOakCityGateLeaf(gh.transform, "CityGateLeaf_Right", new Vector3( halfSpan - 0.05f, 0f, -0.35f), -1f, -84f);

            // 7. Flanking Monumental Stone Brazier Pedestals with Forged-Iron Cauldron Bowls, Glowing Ember Beds & Fire Sparks!
            var emberMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            emberMat.SetColor("_BaseColor", new Color(1.0f, 0.46f, 0.10f));
            emberMat.EnableKeyword("_EMISSION");
            emberMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            emberMat.SetColor("_EmissionColor", new Color(3.2f, 1.25f, 0.22f));
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 bPos = new Vector3(side * 4.55f, 0f, 2.55f);
                AddUvBox(gh.transform, $"BrazierPlinth_{side}", bPos + new Vector3(0f, 0.55f, 0f), new Vector3(1.45f, 1.10f, 1.45f), _stoneTrimMat, 1.8f, true, true);
                AddUvBox(gh.transform, $"BrazierCap_{side}",    bPos + new Vector3(0f, 1.16f, 0f), new Vector3(1.64f, 0.16f, 1.64f), _darkStoneMat, 1.8f, true, false);
                MasterModelLibrary.PlaceFittedModel(
                    $"{MasterModelLibrary.Village}/Cauldron.glb", gh.transform, bPos + new Vector3(0f, 1.24f, 0f), side < 0 ? 22f : -22f,
                    0.72f, 1.18f, 0.02f,
                    addCollider: false, useMeshCollider: false, castShadow: true, lodCullRelH: 0.01f);
                var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ember.name = $"BrazierEmberBed_{side}";
                UnityEngine.Object.DestroyImmediate(ember.GetComponent<Collider>());
                ember.transform.SetParent(gh.transform, false);
                ember.transform.localPosition = bPos + new Vector3(0f, 1.72f, 0f);
                ember.transform.localScale = new Vector3(0.72f, 0.24f, 0.72f);
                var emr = ember.GetComponent<MeshRenderer>();
                emr.sharedMaterial = emberMat;
                emr.shadowCastingMode = ShadowCastingMode.Off;
                AddForgeFireSparks(gh.transform, bPos + new Vector3(0f, 1.85f, 0f), 1.45f);
                var blazeGo = new GameObject($"BrazierGlowLight_{side}");
                blazeGo.transform.SetParent(gh.transform, false);
                blazeGo.transform.localPosition = bPos + new Vector3(0f, 2.25f, 0f);
                var blazeLight = blazeGo.AddComponent<Light>();
                blazeLight.type = LightType.Point;
                blazeLight.color = new Color(1.0f, 0.64f, 0.28f);
                blazeLight.intensity = 2.2f;
                blazeLight.range = 9.5f;
                blazeLight.shadows = LightShadows.None;
            }
        }

        private static void BuildHingedOakCityGateLeaf(Transform parent, string name, Vector3 hingeWorldLocalPos, float extendDirX, float openYawDeg)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = hingeWorldLocalPos;
            pivot.transform.localRotation = Quaternion.Euler(0f, openYawDeg, 0f);

            const float leafW = 3.05f;
            const float leafH = 4.65f;
            float cx = extendDirX * (leafW * 0.5f);

            var doorModel = MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.PolyHaven}/large_castle_door/large_castle_door_1k.fbx",
                pivot.transform, new Vector3(cx, 0f, 0f), 0f,
                leafH, leafW, 0.05f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.01f);
            if (doorModel == null)
            {
                AddUvBox(pivot.transform, "OakCore", new Vector3(cx, leafH * 0.5f, 0f), new Vector3(leafW, leafH, 0.26f), _darkTimberMat, 1.6f, true, true);
            }
        }

        private static void BuildRampartStairs(Transform parent, Vector3 basePos, float climbDirX)
        {
            var st = new GameObject($"RampartStairs_{climbDirX}");
            st.transform.SetParent(parent, false);
            st.transform.localPosition = basePos;
            const int steps = 10;
            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * 0.44f;
                float x = climbDirX * (i * 0.62f);
                AddUvBox(st.transform, $"Step_{i}", new Vector3(x, h * 0.5f, 0f), new Vector3(0.68f, h, 1.55f), _stoneTrimMat, 2.0f, true, false);
            }
            // Continuous sloped stair walk ramp so CharacterController climbs smoothly onto the landing!
            var walkRamp = new GameObject("StairWalkRamp");
            walkRamp.transform.SetParent(st.transform, false);
            float run = steps * 0.62f;
            float rise = steps * 0.44f;
            walkRamp.transform.localPosition = new Vector3(climbDirX * (run * 0.45f), rise * 0.5f + 0.08f, 0f);
            walkRamp.transform.localRotation = Quaternion.Euler(0f, 0f, climbDirX * Mathf.Atan2(rise, run) * Mathf.Rad2Deg);
            var wbc = walkRamp.AddComponent<BoxCollider>();
            wbc.size = new Vector3(Mathf.Sqrt(run * run + rise * rise) + 0.4f, 0.24f, 1.55f);

            // Top landing platform
            AddUvBox(st.transform, "Landing", new Vector3(climbDirX * (steps * 0.62f + 0.7f), 2.25f, 0f), new Vector3(1.8f, 4.5f, 1.65f), _brickMat, 2.2f, true, false);
        }

        private static void AddCornerQuoins(Transform parent, float w, float d, float yStart, float yEnd, int count)
        {
            float hw = w * 0.5f, hd = d * 0.5f;
            float step = (yEnd - yStart) / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                float y = yStart + (i + 0.5f) * step;
                bool wideX = (i % 2 == 0);
                float qx = wideX ? 0.58f : 0.36f;
                float qz = wideX ? 0.36f : 0.58f;
                float qh = step * 0.72f;
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        AddUvBox(parent, "Quoin", new Vector3(sx * (hw - qx * 0.42f), y, sz * (hd - qz * 0.42f)), new Vector3(qx, qh, qz), _stoneTrimMat, 1.5f, false, false);
            }
        }

        // ==================== 2. SCULPTED FOUNTAIN PLAZA & 4 FLOWERBEDS ====================
        private static void BuildCentralFountainAndFlowerbeds(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Town_Central_Fountain");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            // Stone plaza dais + CC0 Village Well centerpiece + Gothic Statue!
            AddUvBox(go.transform, "DaisLower", new Vector3(0f, 0.10f, 0f), new Vector3(7.8f, 0.20f, 7.8f), _darkStoneMat, 2.2f, true, false);
            AddUvBox(go.transform, "DaisUpper", new Vector3(0f, 0.26f, 0f), new Vector3(6.8f, 0.16f, 6.8f), _stoneTrimMat, 2.2f, true, false);
            AddUvBox(go.transform, "FountainWater", new Vector3(0f, 0.36f, 0f), new Vector3(4.6f, 0.06f, 4.6f), _fountainWaterMat, 2.0f, false, false);

            MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.Village}/Well.glb",
                go.transform, new Vector3(0f, 0.34f, 0f), 0f,
                4.2f, 3.8f, 0.12f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.01f);
            PlaceTownProp(PropStatue, go.transform, new Vector3(0f, 0.36f, 2.95f), Quaternion.identity, 1.35f, true);
            // Canon Cat Spirit Sanctuary Statue facing the main gate avenue at the fountain edge!
            AddUvBox(go.transform, "CatSpiritPlinth", new Vector3(-2.65f, 0.42f, 2.55f), new Vector3(1.15f, 0.44f, 1.15f), _darkStoneMat, 1.4f, true, false);
            PlaceFittedCatStatueOnPlinth(go.transform, "Assets/Art/ScannedAAA/Architecture/concrete_cat_statue/concrete_cat_statue.fbx",
                new Vector3(-2.65f, 0.64f, 2.55f), 25f, 1.42f);

            // Sunlit sparkling water spray mist!
            var mistGo = new GameObject("FountainSpray");
            mistGo.transform.SetParent(go.transform, false);
            mistGo.transform.localPosition = new Vector3(0f, 3.10f, 0f);
            mistGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = mistGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.45f; main.startSpeed = 2.1f; main.startSize = 0.13f;
            main.startColor = new Color(0.84f, 0.96f, 1.0f, 0.72f);
            main.gravityModifier = 0.92f; main.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = 20f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 32f; sh.radius = 0.24f;
            var pr = mistGo.GetComponent<ParticleSystemRenderer>();
            pr.material = AmbientAtmosphereFX.SoftParticleMaterial(Shader.Find("Universal Render Pipeline/Particles/Unlit"), new Color(0.86f, 0.97f, 1f, 0.65f), ZhongshengWorldBuilder.EnsureSoftDotTexture());

            // 4 Lush Flowerbeds with stylized CC0 flowers & flowering bushes
            foreach (float sx in new[] { -4.7f, 4.7f })
            {
                foreach (float sz in new[] { -4.7f, 4.7f })
                {
                    var bed = new GameObject("PlazaFlowerbed");
                    bed.transform.SetParent(go.transform, false);
                    bed.transform.localPosition = new Vector3(sx, 0f, sz);
                    PlaceTownProp(PropPlanter, bed.transform, Vector3.zero, Quaternion.Euler(0f, (sx + sz) * 18f, 0f), 1.45f, true);
                    MasterModelLibrary.PlaceFittedModel("Assets/Art/ScannedAAA/Foliage/shrub_02/shrub_02.fbx", bed.transform, new Vector3(0f, 0.42f, 0f), 25f, 0.85f, 1.25f, 0.05f, false, false, false, 0.012f);
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.NatureFbx}/Flower_1_Clump.fbx", bed.transform, new Vector3(-0.48f, 0f, 0.48f), 15f, 0.65f, 0.8f, 0.02f, false, false, false, 0.015f);
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.NatureFbx}/Flower_3_Clump.fbx", bed.transform, new Vector3( 0.48f, 0f,-0.45f), 85f, 0.65f, 0.8f, 0.02f, false, false, false, 0.015f);
                }
            }

            // 4 Village Wooden Benches facing the Plaza!
            Vector3[] bSpots = { new Vector3(-5.1f, 0f, 0f), new Vector3(5.1f, 0f, 0f), new Vector3(0f, 0f, 5.1f), new Vector3(0f, 0f, -5.1f) };
            float[] bYaws = { 90f, -90f, 180f, 0f };
            for (int i = 0; i < 4; i++)
            {
                MasterModelLibrary.PlaceFittedModel(
                    i % 2 == 0 ? $"{MasterModelLibrary.Village}/Bench_1.glb" : $"{MasterModelLibrary.Village}/Bench_2.glb",
                    go.transform, bSpots[i], bYaws[i],
                    0.95f, 2.2f, 0.02f,
                    addCollider: true, useMeshCollider: false, castShadow: false, lodCullRelH: 0.015f);
            }

            var ez = go.AddComponent<GrassExclusionZone>();
            ez.radius = 7.2f;
        }

        // ==================== 3. TOWN HALL & BELL TOWER (CLOCK/BELL LANDMARK AT 0, -56) ====================
        private static void BuildTownHallAndBellTower(Transform parent, Vector3 pos)
        {
            var go = new GameObject("TownHall_And_BellTower");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            // Grand CC0 Bell Tower centered strictly on (0, -56) so V23 Test 3B roof raycast hits ~townY+20.5m!
            var btGo = MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.Village}/Bell_Tower.glb",
                go.transform, Vector3.zero, 0f,
                20.5f, 7.2f, 0.1f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);
            if (btGo != null)
            {
                foreach (var r in btGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        if (m.HasProperty("_BaseColor"))
                        {
                            Color bc = m.GetColor("_BaseColor");
                            m.SetColor("_BaseColor", new Color(Mathf.Min(1f, bc.r * 1.32f), Mathf.Min(1f, bc.g * 1.32f), Mathf.Min(1f, bc.b * 1.32f), bc.a));
                        }
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.EnableKeyword("_EMISSION");
                            m.SetColor("_EmissionColor", new Color(0.05f, 0.038f, 0.022f));
                        }
                    }
                }
            }

            // Civic Hall flanking behind/beside the Bell Tower!
            MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.RTS}/TownCenter_SecondAge_Level3.glb",
                go.transform, new Vector3(0f, 0f, -4.5f), 0f,
                11.5f, 15.5f, 0.12f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/Banner.glb", go.transform, new Vector3(-3.6f, 2.5f, 3.2f), 0f, 2.8f, 1.4f, 0f, false, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/Banner.glb", go.transform, new Vector3( 3.6f, 2.5f, 3.2f), 0f, 2.8f, 1.4f, 0f, false, false, false, 0.015f);
            PlaceTownProp(PropStatue, go.transform, new Vector3(-3.8f, 0f, 4.2f), Quaternion.Euler(0f, 15f, 0f), 1.55f, true);
            PlaceTownProp(PropStatue, go.transform, new Vector3( 3.8f, 0f, 4.2f), Quaternion.Euler(0f, -15f, 0f), 1.55f, true);
        }

        private static void Build3DClockFace(Transform parent, Vector3 localPos, float radius)
        {
            var ck = new GameObject("TownClockFace");
            ck.transform.SetParent(parent, false);
            ck.transform.localPosition = localPos;
            // Outer octagonal/square ornate gold bezel + dark navy dial
            AddUvBox(ck.transform, "ClockOuterFrame", new Vector3(0f, 0f, -0.02f), new Vector3(radius * 2.12f, radius * 2.12f, 0.14f), _goldTrimMat, 1f, false, false);
            AddUvBox(ck.transform, "ClockOuterDia",   new Vector3(0f, 0f, -0.02f), new Vector3(radius * 2.06f, radius * 2.06f, 0.13f), _goldTrimMat, 1f, false, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            AddUvBox(ck.transform, "ClockDial",       new Vector3(0f, 0f,  0.04f), new Vector3(radius * 1.84f, radius * 1.84f, 0.08f), _clockFaceMat, 1f, false, false);
            // 12 Golden Hour Ticks
            for (int h = 0; h < 12; h++)
            {
                float ang = h * 30f * Mathf.Deg2Rad;
                bool major = (h % 3 == 0);
                var tick = AddUvBox(ck.transform, $"Tick_{h}", new Vector3(Mathf.Sin(ang) * radius * 0.74f, Mathf.Cos(ang) * radius * 0.74f, 0.10f), new Vector3(major ? 0.13f : 0.07f, major ? 0.26f : 0.16f, 0.05f), _goldTrimMat, 1f, false, false);
                tick.transform.localRotation = Quaternion.Euler(0f, 0f, -h * 30f);
            }
            // Golden Hour & Minute Hands (set to 10:10 iconic watchmaker pose!)
            var hHand = AddUvBox(ck.transform, "HourHand",   new Vector3(-0.22f, 0.14f, 0.13f), new Vector3(0.11f, radius * 0.52f, 0.05f), _goldTrimMat, 1f, false, false);
            hHand.transform.localRotation = Quaternion.Euler(0f, 0f, 58f);
            var mHand = AddUvBox(ck.transform, "MinuteHand", new Vector3( 0.28f, 0.22f, 0.14f), new Vector3(0.08f, radius * 0.72f, 0.05f), _goldTrimMat, 1f, false, false);
            mHand.transform.localRotation = Quaternion.Euler(0f, 0f, -52f);
            AddUvBox(ck.transform, "CenterPin", new Vector3(0f, 0f, 0.15f), new Vector3(0.20f, 0.20f, 0.08f), _goldTrimMat, 1f, false, false);
        }

        // ==================== 4. BLACKSMITH FORGE (CC0 BLACKSMITH.GLB + ANVIL/WEAPONS/PROPS) ====================
        private static void BuildBlacksmithForge(Transform parent, Vector3 pos, GameObject[] weapons)
        {
            var go = new GameObject("Building_Blacksmith_Forge");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.Village}/Blacksmith.glb",
                go.transform, Vector3.zero, 0f,
                8.4f, 11.8f, 0.1f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Barrel.glb", go.transform, new Vector3(4.2f, 0f, 4.2f), 25f, 1.0f, 1.2f, 0.02f, true, false, false, 0.015f);
            PlaceTownProp(PropCrate, go.transform, new Vector3(-4.2f, 0f, 4.3f), Quaternion.Euler(0f, -14f, 0f), 1.0f, true);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.PolyHaven}/Lantern_01/Lantern_01_1k.fbx", go.transform, new Vector3(2.8f, 0f, 4.4f), 0f, 0.72f, 0.8f, 0f, false, false, false, 0.015f);
            PlaceTownProp(PropHammer, go.transform, new Vector3(-1.2f, 0.95f, 4.6f), Quaternion.Euler(0f, 35f, 90f), 1.35f, false);
            PlaceTownProp(PropBucket, go.transform, new Vector3(-0.35f, 0f, 4.8f), Quaternion.Euler(0f, 20f, 0f), 1.35f, true);
            PlaceTownProp(PropBarrels, go.transform, new Vector3(4.9f, 0f, 3.6f), Quaternion.Euler(0f, 15f, 0f), 1.05f, true);
            AddForgeFireSparks(go.transform, new Vector3(-2.4f, 1.4f, 3.8f), 1.0f);

            var ez = go.AddComponent<GrassExclusionZone>();
            ez.radius = 6.5f;
        }

        // ==================== 5. ALCHEMIST APOTHECARY (CC0 HOUSE_3 + CAULDRON/FLOWERS) ====================
        private static void BuildAlchemistApothecary(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Building_Alchemist_Apothecary");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.Village}/House_3.glb",
                go.transform, Vector3.zero, 0f,
                8.2f, 11.2f, 0.1f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Cauldron.glb", go.transform, new Vector3(-2.4f, 0f, 4.4f), 18f, 0.95f, 1.2f, 0.02f, true, false, true, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/Lamp01.glb",   go.transform, new Vector3(3.1f, 0f, 4.6f), -25f, 1.65f, 1.4f, 0.02f, true, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.NatureFbx}/Flower_2_Clump.fbx", go.transform, new Vector3(3.5f, 0f, 4.9f), 30f, 0.65f, 0.9f, 0.02f, false, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.NatureFbx}/Flower_4_Clump.fbx", go.transform, new Vector3(-3.6f, 0f, 4.7f), 12f, 0.65f, 0.9f, 0.02f, false, false, false, 0.015f);
            PlaceTownProp(PropPot,    go.transform, new Vector3(2.4f, 0f, 4.3f), Quaternion.identity, 1.55f, true);
            PlaceTownProp(PropBasket, go.transform, new Vector3(-1.6f, 0f, 4.9f), Quaternion.Euler(0f, 45f, 0f), 1.2f, true);

            var ez = go.AddComponent<GrassExclusionZone>();
            ez.radius = 6.2f;
        }

        // ==================== 6. ADVENTURER'S GUILD HALL (CC0 RTS BARRACKS + BANNERS/SIGNPOST) ====================
        private static void BuildGuildHallAndQuestBoard(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Building_Adventurers_Guild");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.RTS}/Barracks_SecondAge_Level3.glb",
                go.transform, Vector3.zero, 0f,
                9.0f, 12.2f, 0.1f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/SignPost.glb",    go.transform, new Vector3(3.75f, 0f, 4.85f), -18f, 2.6f, 1.8f, 0.02f, true, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/Banner.glb",  go.transform, new Vector3(-2.6f, 2.2f, 3.8f), 0f, 2.4f, 1.2f, 0f, false, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Crate.glb",   go.transform, new Vector3(-3.8f, 0f, 4.5f), 18f, 1.0f, 1.3f, 0.02f, true, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Barrel.glb",  go.transform, new Vector3(-4.5f, 0f, 5.2f), -20f, 1.0f, 1.2f, 0.02f, true, false, false, 0.015f);

            var ez = go.AddComponent<GrassExclusionZone>();
            ez.radius = 6.5f;
        }

        // ==================== 7. GRAND TIMBER INN / TAVERN (CC0 VILLAGE INN + DINNER TABLE) ====================
        private static void BuildTimberInnTavern(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Building_Grand_Timber_Inn");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.Village}/Inn.glb",
                go.transform, Vector3.zero, 0f,
                9.2f, 12.2f, 0.1f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/Table_Dinner.glb", go.transform, new Vector3(-2.15f, 0f, 4.75f), 6f, 0.95f, 2.6f, 0.02f, true, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/SignPost.glb",     go.transform, new Vector3(3.2f, 0f, 5.1f), 22f, 2.4f, 1.6f, 0.02f, true, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Barrel.glb",    go.transform, new Vector3(3.9f, 0f, 4.5f), 35f, 1.05f, 1.3f, 0.02f, true, false, false, 0.015f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.NatureFbx}/Flower_5_Clump.fbx", go.transform, new Vector3(2.2f, 0f, 5.2f), 0f, 0.65f, 0.9f, 0.02f, false, false, false, 0.015f);

            var ez = go.AddComponent<GrassExclusionZone>();
            ez.radius = 6.5f;
        }

        // ==================== CC0 HALF-TIMBER HOUSE SELECTOR ====================
        private static void BuildHalfTimberHouse(
            Transform parent, string name, Vector3 pos, float yaw,
            float width, float height, float depth, Material roofMat, Material shutterMat,
            bool grandDoor = false, bool addDormers = false, bool addChimney = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            string[] variants =
            {
                $"{MasterModelLibrary.Village}/House_1.glb",
                $"{MasterModelLibrary.Village}/House_2.glb",
                $"{MasterModelLibrary.Village}/House_4.glb",
                $"{MasterModelLibrary.RTS}/Houses_SecondAge_1_Level3.glb",
                $"{MasterModelLibrary.RTS}/Houses_SecondAge_2_Level3.glb",
                $"{MasterModelLibrary.RTS}/Houses_SecondAge_3_Level3.glb",
                $"{MasterModelLibrary.RTS}/TowerHouse_SecondAge.glb"
            };
            int idx = Mathf.Abs((name ?? "").GetHashCode()) % variants.Length;
            float maxFootprint = Mathf.Max(width, depth) * 1.18f;
            float targetH = Mathf.Max(height * 1.48f, 7.6f);

            MasterModelLibrary.PlaceFittedModel(
                variants[idx], go.transform, Vector3.zero, 0f,
                targetH, maxFootprint, 0.1f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.008f);

            var ez = go.AddComponent<GrassExclusionZone>();
            ez.radius = Mathf.Max(width, depth) * 0.72f;
        }

        private static void AddPitchedRoofWithExactGable(Transform parent, Vector3 basePos, float wallWidth, float wallDepth, float ridgeHeight, Material roofMat, bool addDormers)
        {
            var rGo = new GameObject("PitchedRoof");
            rGo.transform.SetParent(parent, false);
            rGo.transform.localPosition = basePos;

            float roofW = wallWidth + 1.25f;
            float overhangD = 0.85f;
            float halfWallD = wallDepth * 0.5f;
            float halfRoofD = halfWallD + overhangD;
            float pitchRad = Mathf.Atan2(ridgeHeight, halfWallD);
            float pitchDeg = pitchRad * Mathf.Rad2Deg;

            float eaveDrop = overhangD * Mathf.Tan(pitchRad);
            float totalRise = ridgeHeight + eaveDrop;
            float slopeLen = Mathf.Sqrt(halfRoofD * halfRoofD + totalRise * totalRise) + 0.14f;
            float centerY = (ridgeHeight - eaveDrop) * 0.5f + 0.12f;
            float centerZ = halfRoofD * 0.5f;

            var front = AddUvBox(rGo.transform, "RoofSlopeFront", new Vector3(0f, centerY,  centerZ), new Vector3(roofW, 0.24f, slopeLen), roofMat, 2.1f, true, true);
            front.transform.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f);
            var back = AddUvBox(rGo.transform, "RoofSlopeBack",   new Vector3(0f, centerY, -centerZ), new Vector3(roofW, 0.24f, slopeLen), roofMat, 2.1f, true, true);
            back.transform.localRotation = Quaternion.Euler(-pitchDeg, 0f, 0f);

            // Solid Ridge Beam + Decorative Golden/Iron Roof Ridge Finials!
            AddUvBox(rGo.transform, "RidgeBeam", new Vector3(0f, ridgeHeight + 0.18f, 0f), new Vector3(roofW + 0.28f, 0.30f, 0.34f), _darkTimberMat, 1.8f, false, false);
            AddUvBox(rGo.transform, "EaveFasciaF", new Vector3(0f, -eaveDrop + 0.04f,  halfRoofD), new Vector3(roofW + 0.06f, 0.20f, 0.14f), _darkTimberMat, 1.8f, false, false);
            AddUvBox(rGo.transform, "EaveFasciaB", new Vector3(0f, -eaveDrop + 0.04f, -halfRoofD), new Vector3(roofW + 0.06f, 0.20f, 0.14f), _darkTimberMat, 1.8f, false, false);

            // Exposed Wooden Rafter Tails along front eaves (intricate roof craftsmanship!)
            int rafters = Mathf.Max(5, Mathf.RoundToInt(roofW / 1.45f));
            for (int i = 0; i < rafters; i++)
            {
                float rx = Mathf.Lerp(-roofW * 0.45f, roofW * 0.45f, (i + 0.5f) / rafters);
                AddUvBox(rGo.transform, $"Rafter_{i}", new Vector3(rx, -eaveDrop - 0.06f, halfRoofD - 0.22f), new Vector3(0.14f, 0.16f, 0.65f), _darkTimberMat, 1.2f, false, false);
            }

            // Exact Flush Triangular Gable Prism + Gable King-Post + Collar Tie!
            var gableGo = new GameObject("ExactGablePrism");
            gableGo.transform.SetParent(rGo.transform, false);
            var mf = gableGo.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateGableMesh(wallWidth - 0.04f, wallDepth - 0.08f, ridgeHeight - 0.04f, 2.6f);
            var mr = gableGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _plasterMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            var gmc = gableGo.AddComponent<MeshCollider>();
            gmc.sharedMesh = mf.sharedMesh;

            foreach (float sx in new[] { -1f, 1f })
            {
                float gx = sx * (wallWidth * 0.5f + 0.02f);
                AddUvBox(rGo.transform, "GableKingPost",  new Vector3(gx, ridgeHeight * 0.44f, 0f), new Vector3(0.14f, ridgeHeight * 0.88f, 0.20f), _darkTimberMat, 1.6f, false, false);
                AddUvBox(rGo.transform, "GableCollarTie", new Vector3(gx, ridgeHeight * 0.42f, 0f), new Vector3(0.14f, 0.18f, wallDepth * 0.54f), _darkTimberMat, 1.6f, false, false);
            }

            // Pitched Roof Dormer Windows (老虎窗) on Front Roof Slope!
            if (addDormers && wallWidth >= 7.5f)
            {
                float[] dOffsets = wallWidth >= 10f ? new[] { -wallWidth * 0.26f, wallWidth * 0.26f } : new[] { 0f };
                foreach (float dx in dOffsets)
                {
                    var dm = new GameObject("RoofDormer");
                    dm.transform.SetParent(rGo.transform, false);
                    dm.transform.localPosition = new Vector3(dx, ridgeHeight * 0.46f, halfWallD * 0.58f);
                    AddUvBox(dm.transform, "DormerBody", new Vector3(0f, 0f, -0.35f), new Vector3(1.55f, 1.38f, 1.85f), _plasterMat, 2.0f, true, false);
                    AddUvBox(dm.transform, "DormerGlass", new Vector3(0f, 0.02f, 0.58f), new Vector3(0.92f, 0.88f, 0.08f), _windowGlowMat, 1f, false, false);
                    AddUvBox(dm.transform, "DormerFrame", new Vector3(0f, 0.02f, 0.61f), new Vector3(1.06f, 0.10f, 0.10f), _darkTimberMat, 1f, false, false);
                    AddUvBox(dm.transform, "DormerMulV",  new Vector3(0f, 0.02f, 0.61f), new Vector3(0.08f, 0.90f, 0.10f), _darkTimberMat, 1f, false, false);
                    // Mini pitched gable roof over the dormer!
                    var drL = AddUvBox(dm.transform, "DormerRoofL", new Vector3(-0.52f, 0.92f, -0.25f), new Vector3(1.18f, 0.14f, 2.25f), roofMat, 1.6f, true, false);
                    drL.transform.localRotation = Quaternion.Euler(0f, 0f, 32f);
                    var drR = AddUvBox(dm.transform, "DormerRoofR", new Vector3( 0.52f, 0.92f, -0.25f), new Vector3(1.18f, 0.14f, 2.25f), roofMat, 1.6f, true, false);
                    drR.transform.localRotation = Quaternion.Euler(0f, 0f, -32f);
                }
            }
        }

        private static void AddPyramidSpire(Transform parent, Vector3 basePos, float width, float depth, float height, Material roofMat)
        {
            var go = new GameObject("PyramidSpireRoof");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = basePos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreatePyramidMesh(width, depth, height, 2.1f);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = roofMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
        }

        private static GameObject AddDiagonalBrace(Transform parent, Vector3 pos, float length, float rotZ, Material mat)
        {
            var b = AddUvBox(parent, "TimberBrace", pos, new Vector3(0.16f, length, 0.15f), mat, 1.2f, false, false);
            b.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            return b;
        }

        // ==================== ORNATE SHUTTERED WINDOWS, DOORS, SIGNS & BANNERS ====================
        private static void AddOrnateWindow(Transform parent, Vector3 localPos, float yaw, float w, float h, Material shutterMat, bool addFlowerbox)
        {
            var win = new GameObject("OrnateWindow");
            win.transform.SetParent(parent, false);
            win.transform.localPosition = localPos;
            win.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            AddUvBox(win.transform, "Glass", Vector3.zero, new Vector3(w - 0.14f, h - 0.14f, 0.06f), _windowGlowMat, 1.0f, false, false);
            float t = 0.12f;
            AddUvBox(win.transform, "FrameTop", new Vector3(0f,  h * 0.5f, 0.05f), new Vector3(w + 0.20f, t + 0.05f, 0.18f), _darkTimberMat, 1.5f, false, false);
            AddUvBox(win.transform, "FrameBot", new Vector3(0f, -h * 0.5f, 0.08f), new Vector3(w + 0.28f, t + 0.04f, 0.24f), _darkTimberMat, 1.5f, false, false);
            AddUvBox(win.transform, "FrameL",   new Vector3(-w * 0.5f, 0f, 0.04f), new Vector3(t, h, 0.14f), _darkTimberMat, 1.5f, false, false);
            AddUvBox(win.transform, "FrameR",   new Vector3( w * 0.5f, 0f, 0.04f), new Vector3(t, h, 0.14f), _darkTimberMat, 1.5f, false, false);
            AddUvBox(win.transform, "MullionV", new Vector3(0f, 0f, 0.06f), new Vector3(0.08f, h - 0.12f, 0.09f), _darkTimberMat, 1.5f, false, false);
            AddUvBox(win.transform, "MullionH", new Vector3(0f, 0.08f, 0.06f), new Vector3(w - 0.12f, 0.08f, 0.09f), _darkTimberMat, 1.5f, false, false);

            // Open Hinged Painted Wooden Shutters on both sides!
            float shW = w * 0.36f;
            AddUvBox(win.transform, "ShutterL", new Vector3(-w * 0.5f - shW * 0.5f - 0.05f, 0f, 0.06f), new Vector3(shW, h - 0.08f, 0.08f), shutterMat, 1.2f, false, false);
            AddUvBox(win.transform, "ShutterR", new Vector3( w * 0.5f + shW * 0.5f + 0.05f, 0f, 0.06f), new Vector3(shW, h - 0.08f, 0.08f), shutterMat, 1.2f, false, false);

            // Blooming Wooden Window Flower-Box underneath the sill!
            if (addFlowerbox)
            {
                AddUvBox(win.transform, "FlowerBox", new Vector3(0f, -h * 0.5f - 0.18f, 0.20f), new Vector3(w + 0.12f, 0.24f, 0.28f), _woodMat, 1.2f, false, false);
                AddUvBox(win.transform, "FlowerGreen", new Vector3(0f, -h * 0.5f - 0.03f, 0.20f), new Vector3(w, 0.14f, 0.22f), _awningEmeraldMat, 1f, false, false);
                AddUvBox(win.transform, "Bloom1", new Vector3(-w * 0.28f, -h * 0.5f + 0.06f, 0.22f), new Vector3(0.18f, 0.14f, 0.16f), _flowerPinkMat, 1f, false, false);
                AddUvBox(win.transform, "Bloom2", new Vector3( 0f,        -h * 0.5f + 0.08f, 0.24f), new Vector3(0.20f, 0.15f, 0.16f), _flowerGoldMat, 1f, false, false);
                AddUvBox(win.transform, "Bloom3", new Vector3( w * 0.28f, -h * 0.5f + 0.06f, 0.22f), new Vector3(0.18f, 0.14f, 0.16f), _flowerBlueMat, 1f, false, false);
            }
        }

        private static void AddTimberDoor(Transform parent, Vector3 baseLocalPos, float w, float h)
        {
            var d = new GameObject("TimberDoor");
            d.transform.SetParent(parent, false);
            d.transform.localPosition = baseLocalPos;
            AddUvBox(d.transform, "Step", new Vector3(0f, 0.10f, 0.24f), new Vector3(w + 0.54f, 0.20f, 0.60f), _stoneTrimMat, 1.6f, false, false);
            AddUvBox(d.transform, "Leaf", new Vector3(0f, h * 0.5f + 0.08f, 0.04f), new Vector3(w, h, 0.14f), _darkTimberMat, 1.6f, false, false);
            AddUvBox(d.transform, "Lintel", new Vector3(0f, h + 0.20f, 0.11f), new Vector3(w + 0.46f, 0.26f, 0.28f), _stoneTrimMat, 1.6f, false, false);
            AddUvBox(d.transform, "JambL", new Vector3(-w * 0.5f - 0.10f, h * 0.5f + 0.08f, 0.10f), new Vector3(0.20f, h + 0.14f, 0.24f), _stoneTrimMat, 1.6f, false, false);
            AddUvBox(d.transform, "JambR", new Vector3( w * 0.5f + 0.10f, h * 0.5f + 0.08f, 0.10f), new Vector3(0.20f, h + 0.14f, 0.24f), _stoneTrimMat, 1.6f, false, false);
            AddUvBox(d.transform, "CenterSeam", new Vector3(0f, h * 0.5f + 0.08f, 0.12f), new Vector3(0.06f, h - 0.1f, 0.05f), _ironMat, 1.0f, false, false);
            AddUvBox(d.transform, "IronStrapTop", new Vector3(0f, h * 0.72f, 0.12f), new Vector3(w - 0.16f, 0.09f, 0.05f), _ironMat, 1.0f, false, false);
            AddUvBox(d.transform, "IronStrapBot", new Vector3(0f, h * 0.28f, 0.12f), new Vector3(w - 0.16f, 0.09f, 0.05f), _ironMat, 1.0f, false, false);
            AddUvBox(d.transform, "HandleL", new Vector3(-0.16f, h * 0.48f, 0.15f), new Vector3(0.08f, 0.24f, 0.08f), _goldTrimMat, 1.0f, false, false);
            AddUvBox(d.transform, "HandleR", new Vector3( 0.16f, h * 0.48f, 0.15f), new Vector3(0.08f, 0.24f, 0.08f), _goldTrimMat, 1.0f, false, false);
        }

        private static void AddSlopedPorchRoof(Transform parent, Vector3 localPos, float width, float depth, float pitchDeg, Material roofMat)
        {
            var pr = AddUvBox(parent, "SlopedPorchRoof", localPos, new Vector3(width, 0.18f, depth), roofMat, 2.0f, true, true);
            pr.transform.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f);
        }

        private static void AddFramedSignboard(Transform parent, Vector3 localPos, float w, float h, Material panelMat, Material emblemMat)
        {
            var sg = new GameObject("FramedSignboard");
            sg.transform.SetParent(parent, false);
            sg.transform.localPosition = localPos;
            AddUvBox(sg.transform, "SignBorder", Vector3.zero, new Vector3(w + 0.20f, h + 0.20f, 0.10f), _darkTimberMat, 1.5f, false, false);
            AddUvBox(sg.transform, "SignFace",   new Vector3(0f, 0f, 0.04f), new Vector3(w, h, 0.06f), panelMat, 1.5f, false, false);
            AddUvBox(sg.transform, "SignEmblem", new Vector3(0f, 0f, 0.09f), new Vector3(w * 0.56f, h * 0.26f, 0.05f), emblemMat, 1.0f, false, false);
            AddUvBox(sg.transform, "SignDiamond",new Vector3(0f, 0f, 0.09f), new Vector3(h * 0.46f, h * 0.46f, 0.06f), emblemMat, 1.0f, false, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        private static void AddHangingBanner(Transform parent, Vector3 localPos, float yaw, float w, float h, Material clothMat, Material trimMat)
        {
            var bn = new GameObject("HangingBanner");
            bn.transform.SetParent(parent, false);
            bn.transform.localPosition = localPos;
            bn.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            AddUvBox(bn.transform, "BannerRod",    new Vector3(0f, h * 0.5f + 0.08f, 0f), new Vector3(w + 0.36f, 0.12f, 0.12f), _darkTimberMat, 1.0f, false, false);
            AddUvBox(bn.transform, "BannerCloth",  Vector3.zero, new Vector3(w, h, 0.06f), clothMat, 1.5f, false, false);
            AddUvBox(bn.transform, "BannerStripe", new Vector3(0f, 0f, 0.04f), new Vector3(w * 0.26f, h * 0.82f, 0.04f), trimMat, 1.0f, false, false);
            AddUvBox(bn.transform, "BannerBottom", new Vector3(0f, -h * 0.46f, 0.03f), new Vector3(w, 0.14f, 0.06f), trimMat, 1.0f, false, false);
        }

        // ==================== 8. MARKET STALLS, CURBS, TALL LAMP POSTS & FESTIVE GARLANDS ====================
        private static void BuildMarketStall(Transform parent, string name, Vector3 pos, float yaw, Material colorMat, Material stripeMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            bool isWest = name.Contains("West");
            string stallAsset = isWest ? $"{MasterModelLibrary.Village}/MarketStand_1.glb" : $"{MasterModelLibrary.Village}/MarketStand_2.glb";
            MasterModelLibrary.PlaceFittedModel(
                stallAsset, go.transform, Vector3.zero, 0f,
                3.7f, 4.4f, 0.04f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.012f);

            PlaceTownProp(PropCrate, go.transform, new Vector3(2.3f, 0f, 0.2f), Quaternion.Euler(0f, 18f, 0f), 0.95f, true);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Barrel.glb", go.transform, new Vector3(-2.3f, 0f, 0.2f), -25f, 0.95f, 1.1f, 0.02f, true, false, false, 0.015f);
            PlaceTownProp(PropBasket, go.transform, new Vector3(-0.9f, 0f, 1.4f), Quaternion.Euler(0f, 25f, 0f), 1.0f, true);
            PlaceTownProp(PropPot,    go.transform, new Vector3( 1.0f, 0f, 1.4f), Quaternion.identity, 1.2f, true);

            var ez = go.AddComponent<GrassExclusionZone>();
            ez.radius = 2.9f;

            var stallLamp = new GameObject("StallAwningWarmLight");
            stallLamp.transform.SetParent(go.transform, false);
            stallLamp.transform.localPosition = new Vector3(0f, 2.95f, 0.75f);
            var sl = stallLamp.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.color = new Color(1.0f, 0.78f, 0.44f);
            sl.intensity = 55f;
            sl.range = 14f;
            sl.shadows = LightShadows.None;
        }

        private static void BuildStreetCurbsLampsGarlandsAndPlanters(Transform parent)
        {
            // 1. Raised Stone Sidewalk Curbs lining Main Avenue (X = ±6.4m)
            foreach (float side in new[] { -6.45f, 6.45f })
            {
                AddUvBox(parent, $"CurbSouth_{side}", new Vector3(side, 0.10f, -17.5f), new Vector3(0.42f, 0.20f, 13.5f), _stoneTrimMat, 1.8f, false, false);
                AddUvBox(parent, $"CurbNorth_{side}", new Vector3(side, 0.10f, -45.5f), new Vector3(0.42f, 0.20f, 12.0f), _stoneTrimMat, 1.8f, false, false);
            }

            // 2. 8 CC0 Ornate Street Lamps lining the Avenue!
            Vector3[] lampSpots =
            {
                new Vector3(-6.4f, 0f, -13.5f), new Vector3(6.4f, 0f, -13.5f),
                new Vector3(-6.4f, 0f, -24.0f), new Vector3(6.4f, 0f, -24.0f),
                new Vector3(-6.8f, 0f, -39.5f), new Vector3(6.8f, 0f, -39.5f),
                new Vector3(-6.4f, 0f, -49.5f), new Vector3(6.4f, 0f, -49.5f)
            };
            for (int i = 0; i < lampSpots.Length; i++)
            {
                float dirToRoad = lampSpots[i].x > 0 ? -90f : 90f;
                AddUvBox(parent, $"TownLampPlinth_{i}", lampSpots[i] + new Vector3(0f, 0.46f, 0f), new Vector3(0.46f, 0.92f, 0.46f), _darkStoneMat, 1.2f, true, false);
                MasterModelLibrary.PlaceFittedModel(
                    PropLantern, parent, lampSpots[i] + new Vector3(0f, 0.92f, 0f), dirToRoad,
                    0.88f, 0.62f, 0.02f,
                    addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.015f);
                if (i % 2 == 0)
                {
                    var lg = new GameObject($"TownLampGlow_{i}");
                    lg.transform.SetParent(parent, false);
                    lg.transform.localPosition = lampSpots[i] + new Vector3(0f, 1.48f, 0f);
                    var pt = lg.AddComponent<Light>();
                    pt.type = LightType.Point;
                    pt.color = new Color(1.0f, 0.76f, 0.42f);
                    pt.intensity = 1.85f;
                    pt.range = 11f;
                    pt.shadows = LightShadows.None;
                }
            }

            // 3. 3 Festive Overhead Pennant Garlands
            BuildFestivePennantGarland(parent, new Vector3(-11.0f, 6.85f, -18.5f), new Vector3(11.0f, 6.85f, -18.5f), 0.85f);
            BuildFestivePennantGarland(parent, new Vector3(-11.5f, 7.05f, -26.5f), new Vector3(11.5f, 7.05f, -26.5f), 0.90f);
            BuildFestivePennantGarland(parent, new Vector3(-11.5f, 7.20f, -43.0f), new Vector3(11.5f, 7.20f, -43.0f), 0.95f);

            // 4. Street Planter Boxes & Stylized CC0 Flowers flanking the Inner Gate Avenue!
            foreach (float side in new[] { -6.6f, 6.6f })
            {
                PlaceTownProp(PropPlanter, parent, new Vector3(side, 0f, -11.2f), Quaternion.Euler(0f, 90f, 0f), 1.25f, true);
                MasterModelLibrary.PlaceFittedModel("Assets/Art/ScannedAAA/Foliage/shrub_02/shrub_02.fbx", parent, new Vector3(side, 0.42f, -11.2f), 15f, 0.80f, 1.15f, 0.04f, false, false, false, 0.015f);
                PlaceTownProp(PropPlanter, parent, new Vector3(side, 0f, -51.8f), Quaternion.Euler(0f, 90f, 0f), 1.25f, true);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.NatureFbx}/Flower_4_Clump.fbx", parent, new Vector3(side, 0.42f, -51.8f), 45f, 0.72f, 1.0f, 0.02f, false, false, false, 0.015f);
            }
        }

        private static Mesh GetOrCreatePennantTriMesh(float w, float h)
        {
            string key = $"Pennant_{w:F2}_{h:F2}";
            if (_meshCache.TryGetValue(key, out var cached)) return cached;
            float hw = w * 0.5f;
            // Double-sided crisp triangular medieval festival bunting pennant!
            Vector3[] v =
            {
                new Vector3(-hw, 0f,  0.01f), new Vector3(hw, 0f,  0.01f), new Vector3(0f, -h,  0.01f),
                new Vector3( hw, 0f, -0.01f), new Vector3(-hw, 0f, -0.01f), new Vector3(0f, -h, -0.01f)
            };
            Vector2[] uv =
            {
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 0),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 0)
            };
            int[] tris = { 0, 2, 1, 3, 5, 4 };
            var m = new Mesh { vertices = v, uv = uv, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            RegisterMeshAsset(key, m);
            return m;
        }

        private static void BuildFestivePennantGarland(Transform parent, Vector3 start, Vector3 end, float sag)
        {
            var g = new GameObject("FestivePennantGarland");
            g.transform.SetParent(parent, false);
            Material[] mats = { _awningRedMat, _awningGoldMat, _awningBlueMat, _awningEmeraldMat };
            const int flags = 19;
            Mesh triMesh = GetOrCreatePennantTriMesh(0.32f, 0.44f);
            Vector3 prev = start;
            for (int i = 1; i <= flags + 1; i++)
            {
                float t = (float)i / (flags + 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sag;
                Vector3 mid = (prev + p) * 0.5f;
                Vector3 dir = p - prev;
                var rope = AddUvBox(g.transform, $"Rope_{i}", mid, new Vector3(0.03f, 0.03f, dir.magnitude), _darkTimberMat, 1f, false, false);
                rope.transform.localRotation = Quaternion.LookRotation(dir);
                if (i <= flags)
                {
                    var fl = new GameObject($"Pennant_{i}");
                    fl.transform.SetParent(g.transform, false);
                    fl.transform.localPosition = p;
                    fl.AddComponent<MeshFilter>().sharedMesh = triMesh;
                    var mr = fl.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mats[i % mats.Length];
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
                prev = p;
            }
        }

        // ==================== HELPERS (PROPS, FIRE, UV BOXES, NPCs) ====================
        private static GameObject PlaceFittedCatStatueOnPlinth(Transform parent, string assetPath, Vector3 localBasePos, float yawDeg, float targetHeight)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(parent, false);
            const float preRotX = -90f;
            inst.transform.localPosition = localBasePos;
            inst.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(preRotX, 0f, 0f);
            inst.transform.localScale = Vector3.one;

            PhotogrammetryAssetPostprocessor.ApplyPhotogrammetryURPMaterials(inst, assetPath, false);

            // Concrete cat statue FBX exports Z-up at ~0.0025m native height; rotate upright (-90 X) and sit cleanly on plinth top
            bool hasLb = MasterModelLibrary.TryComputeHierarchyLocalBounds(prefab, out Bounds lb, preRotX);
            float rawH = hasLb && lb.size.y > 0.0002f ? lb.size.y : 0.00250f;
            float sFactor = Mathf.Clamp(targetHeight / rawH, 0.05f, 2000f);
            inst.transform.localScale = Vector3.one * sFactor;
            float minY = hasLb ? lb.min.y : 0f;
            inst.transform.localPosition = new Vector3(localBasePos.x, localBasePos.y - minY * sFactor, localBasePos.z);

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                if (r != null) r.shadowCastingMode = ShadowCastingMode.On;
            }

            if (rends.Length > 0 && inst.GetComponent<LODGroup>() == null)
            {
                var lg = inst.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.006f, rends) });
                lg.RecalculateBounds();
            }

            if (inst.GetComponent<Collider>() == null)
            {
                if (MasterModelLibrary.TryComputeHierarchyLocalBounds(prefab, out Bounds rawLb, 0f))
                {
                    var bc = inst.AddComponent<BoxCollider>();
                    bc.center = rawLb.center;
                    bc.size = new Vector3(
                        Mathf.Max(0.0005f, rawLb.size.x),
                        Mathf.Max(0.0005f, rawLb.size.y),
                        Mathf.Max(0.0005f, rawLb.size.z));
                }
                else
                {
                    ZhongshengWorldBuilder.AddBoundsBoxCollider(inst);
                }
            }

            Debug.Log($"🐱 [CatStatue-Fit] rotX={preRotX:F0} rawH={rawH:F5} scale={sFactor:F1} minY={minY:F5}");
            return inst;
        }

        private static GameObject PlaceTownProp(string assetPath, Transform parent, Vector3 localPos, Quaternion localRot, float scale, bool addCollider, bool isFoliage = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one * scale;

            // Strip loose broken planks/staves from Poly Haven wooden_barrels_01 so only clean intact oak barrels remain!
            if (assetPath.Contains("wooden_barrels_01"))
            {
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var toRemove = new List<GameObject>();
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string n = r.name.ToLowerInvariant();
                    if (n.Contains("plank") || n.Contains("stave") || n.Contains("lid") || n.Contains("broken") || n.Contains("hoop") || r.bounds.size.y < 0.36f)
                    {
                        toRemove.Add(r.gameObject);
                    }
                }
                foreach (var rm in toRemove) Object.DestroyImmediate(rm);
            }

            PhotogrammetryAssetPostprocessor.ApplyPhotogrammetryURPMaterials(inst, assetPath, isFoliage);
            var rends = inst.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
                r.shadowCastingMode = ShadowCastingMode.Off; // Ultra-fast GPU performance for small town clutter!

            // Add automatic LOD distance culling so distant small town props cost ZERO GPU draw calls outside the city!
            if (rends.Length > 0 && inst.GetComponent<LODGroup>() == null)
            {
                var lg = inst.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.025f, rends) });
                lg.RecalculateBounds();
            }

            if (addCollider)
            {
                ZhongshengWorldBuilder.AddBoundsBoxCollider(inst);
            }
            return inst;
        }

        private static GameObject PlaceKayKitProp(string gltfFile, Transform parent, Vector3 localPos, Quaternion localRot, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitBase + gltfFile);
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one * scale;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
            return inst;
        }

        private static void AddForgeFireSparks(Transform parent, Vector3 pos, float sizeScale = 1f)
        {
            var spGo = new GameObject("FireFlameSparks");
            spGo.transform.SetParent(parent, false);
            spGo.transform.localPosition = pos;
            spGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = spGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.15f;
            main.startSpeed = 1.15f * sizeScale;
            main.startSize = 0.14f * sizeScale;
            main.startColor = new Color(1.0f, 0.54f, 0.12f, 0.92f);
            main.maxParticles = 24;
            var em = ps.emission; em.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.65f * sizeScale, 0.65f * sizeScale, 0.1f);
            var pr = spGo.GetComponent<ParticleSystemRenderer>();
            pr.material = AmbientAtmosphereFX.SoftParticleMaterial(Shader.Find("Universal Render Pipeline/Particles/Unlit"), new Color(1.0f, 0.58f, 0.14f, 0.95f), ZhongshengWorldBuilder.EnsureSoftDotTexture());
        }

        private static GameObject AddUvBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, float uvMeters, bool keepCollider, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateWorldUvBox(size, uvMeters);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (keepCollider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
            }
            return go;
        }

        public static void SpawnTownNpc(
            Transform parent, Terrain terrain, GameObject prefab, GameObject[] weapons,
            string npcName, string roleTitle, TownNpcRole role, string greeting,
            int outfitId, int weaponId, float x, float z, float yaw, float patrolRadius)
        {
            if (prefab == null) return;
            float y = terrain.SampleHeight(new Vector3(x, 0f, z));
            var go = new GameObject($"TownNPC_{npcName}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var visRoot = new GameObject("Hero_Visual_Root");
            visRoot.transform.SetParent(go.transform, false);

            bool isAnimeChar = prefab.name.StartsWith("Char_", System.StringComparison.Ordinal);
            bool isRealisticWarrior = prefab.name.IndexOf("RealisticWarrior", System.StringComparison.OrdinalIgnoreCase) >= 0;

            GameObject model;
            if (isRealisticWarrior)
            {
                model = MasterModelLibrary.SpawnRiggedMonsterVisual(
                    visRoot.transform, MasterModelLibrary.RealisticWarriorPath, 1.86f, npcName.GetHashCode());
                if (model == null)
                {
                    model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    model.transform.SetParent(visRoot.transform, false);
                }
            }
            else
            {
                model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                model.name = "HumanRigModel";
                model.transform.SetParent(visRoot.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                model.transform.localScale = Vector3.one * 1.06f;

                var outfit = GameCatalog.Outfits[Mathf.Clamp(outfitId, 0, GameCatalog.Outfits.Length - 1)];
                if (role == TownNpcRole.Blacksmith)
                {
                    foreach (Transform ch in model.GetComponentsInChildren<Transform>(true))
                        if (ch.name.ToLowerInvariant().Contains("backpack")) ch.gameObject.SetActive(false);
                }
                HeroWardrobeManager.ApplyHumanMaterials(
                    model,
                    new Color(0.14f, 0.14f, 0.16f),
                    new Color(0.24f, 0.30f, 0.38f),
                    outfit.topColor,
                    outfit.bottomColor,
                    !isAnimeChar && role == TownNpcRole.Blacksmith);

                var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
                Animator mocap = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visRoot, ctrl);
                if (mocap != null && mocap.avatar != null && mocap.avatar.isValid)
                {
                    if (!System.IO.Directory.Exists("Assets/Generated/Avatars"))
                        System.IO.Directory.CreateDirectory("Assets/Generated/Avatars");
                    string avPath = $"Assets/Generated/Avatars/{prefab.name}_HumanAvatar.asset";
                    var savedAv = AssetDatabase.LoadAssetAtPath<Avatar>(avPath);
                    if (savedAv == null)
                    {
                        AssetDatabase.CreateAsset(mocap.avatar, avPath);
                        savedAv = mocap.avatar;
                    }
                    else
                    {
                        Object.DestroyImmediate(mocap.avatar);
                    }
                    mocap.avatar = savedAv;
                    MasterModelLibrary.BakeEditModeIdlePose(mocap, Mathf.Abs(npcName.GetHashCode() % 100) * 0.01f);
                }

                if (weaponId >= 0 && weapons != null)
                {
                    Transform rHand = HeroWardrobeManager.FindRightHandBone(model.transform);
                    HeroWardrobeManager.AttachWeaponStatic(rHand, weapons, weaponId);
                }
            }

            go.AddComponent<ProceduralAnimeRigDriver>();
            var npc = go.AddComponent<TownNpcAgent>();
            npc.npcName = npcName;
            npc.roleTitle = roleTitle;
            npc.role = role;
            npc.greeting = greeting;
            npc.patrolRadius = patrolRadius;
            npc.patrolSpeed = role == TownNpcRole.Guard ? 2.4f : 1.7f;

            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.88f, 0f);
            cap.radius = 0.35f;
            cap.height = 1.72f;
        }

        private static void BuildTownWetCobblestonePuddles(Terrain terrain, Transform parent)
        {
            if (terrain == null || parent == null) return;
            const string matDir = "Assets/Generated/PBRMats";
            if (!System.IO.Directory.Exists(matDir)) System.IO.Directory.CreateDirectory(matDir);

            string maskPath = $"{matDir}/V39_WetPuddleMask.png";
            var maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            if (maskTex == null)
            {
                const int S = 128;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
                var px = new Color[S * S];
                for (int py = 0; py < S; py++)
                {
                    for (int pxIdx = 0; pxIdx < S; pxIdx++)
                    {
                        float u = (pxIdx + 0.5f) / S * 2f - 1f;
                        float v = (py + 0.5f) / S * 2f - 1f;
                        float n = Mathf.PerlinNoise(pxIdx * 0.085f + 4.1f, py * 0.085f + 9.3f) - 0.5f;
                        float r = Mathf.Sqrt(u * u + v * v) + n * 0.28f;
                        float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.32f, 0.94f, r));
                        px[py * S + pxIdx] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(px);
                tex.Apply(true);
                System.IO.File.WriteAllBytes(maskPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceUpdate);
                var ti = AssetImporter.GetAtPath(maskPath) as TextureImporter;
                if (ti != null)
                {
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.sRGBTexture = false;
                    ti.SaveAndReimport();
                }
                maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            }

            string matPath = $"{matDir}/V39_WetCobblePuddle.mat";
            var puddleMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (puddleMat == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                puddleMat = new Material(lit) { enableInstancing = true };
                AssetDatabase.CreateAsset(puddleMat, matPath);
            }
            puddleMat.SetFloat("_Surface", 1f);
            puddleMat.SetFloat("_Blend", 0f);
            puddleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            puddleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            puddleMat.SetInt("_ZWrite", 0);
            puddleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            puddleMat.renderQueue = 2990;
            if (maskTex != null) puddleMat.SetTexture("_BaseMap", maskTex);
            var terrLayers = terrain.terrainData != null ? terrain.terrainData.terrainLayers : null;
            if (terrLayers != null && terrLayers.Length > 1 && terrLayers[1] != null && terrLayers[1].normalMapTexture != null)
            {
                puddleMat.SetTexture("_BumpMap", terrLayers[1].normalMapTexture);
                puddleMat.SetFloat("_BumpScale", 1.6f);
                puddleMat.SetTextureScale("_BumpMap", new Vector2(2.2f, 2.2f));
                puddleMat.EnableKeyword("_NORMALMAP");
            }
            puddleMat.SetColor("_BaseColor", new Color(0.03f, 0.04f, 0.05f, 0.56f));
            puddleMat.SetFloat("_Smoothness", 0.66f);
            puddleMat.SetFloat("_Metallic", 0.02f);
            puddleMat.SetFloat("_SpecularHighlights", 0f);
            puddleMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            puddleMat.enableInstancing = true;
            EditorUtility.SetDirty(puddleMat);

            var root = new GameObject("Town_WetCobblePuddles");
            root.transform.SetParent(parent, false);

            var puddles = new (float x, float z, float rx, float rz, float yaw)[]
            {
                // TownHub central square & well avenue (shot7, shot8)
                (-3.2f, -16.5f, 2.8f, 2.2f,  18f),
                ( 3.6f, -19.2f, 3.1f, 2.4f, -24f),
                (-6.5f, -26.0f, 2.5f, 3.0f,  42f),
                ( 6.2f, -25.5f, 2.9f, 2.3f, -15f),
                ( 0.5f, -23.0f, 3.4f, 2.6f,  10f),
                (-5.2f, -37.5f, 2.7f, 2.2f, -32f),
                ( 5.8f, -36.8f, 3.0f, 2.5f,  28f),
                (-1.8f, -42.0f, 3.2f, 2.4f,  -8f),
                // City Gate approach & plaza (v36_shot1, v26_shot6)
                (-2.5f,  -4.5f, 3.3f, 2.4f,  14f),
                ( 2.8f,  -6.5f, 2.9f, 2.3f, -22f),
                ( 0.2f,   2.5f, 3.6f, 2.8f,   6f),
                (-3.8f,   7.2f, 2.6f, 2.1f,  35f),
                ( 3.5f,   8.8f, 3.0f, 2.5f, -18f),
                // Combat avenue (v36_shot2, v36_shot3)
                (-1.2f,  15.2f, 3.2f, 2.4f,  22f),
                ( 1.8f,  17.5f, 3.5f, 2.6f, -14f),
                (-0.4f,  21.0f, 3.0f, 2.3f,   9f),
                ( 2.6f,  13.8f, 2.4f, 2.1f, -30f),
                (-2.8f,  18.5f, 2.7f, 2.2f,  40f),
            };

            const int N = 6;
            float tBaseY = terrain.transform.position.y;
            for (int pIdx = 0; pIdx < puddles.Length; pIdx++)
            {
                var p = puddles[pIdx];
                var go = new GameObject($"WetWaterPuddle_{pIdx}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = Vector3.zero;

                var mesh = new Mesh { name = $"WetWaterPuddleMesh_{pIdx}" };
                var verts = new Vector3[(N + 1) * (N + 1)];
                var uvs = new Vector2[(N + 1) * (N + 1)];
                var norms = new Vector3[(N + 1) * (N + 1)];
                var tris = new int[N * N * 6];

                Quaternion rot = Quaternion.Euler(0f, p.yaw, 0f);
                for (int gz = 0; gz <= N; gz++)
                {
                    float vz = (float)gz / N;
                    for (int gx = 0; gx <= N; gx++)
                    {
                        float vx = (float)gx / N;
                        Vector3 local = rot * new Vector3((vx * 2f - 1f) * p.rx, 0f, (vz * 2f - 1f) * p.rz);
                        float wx = p.x + local.x;
                        float wz = p.z + local.z;
                        float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + tBaseY + 0.018f;
                        int vi = gz * (N + 1) + gx;
                        verts[vi] = new Vector3(wx, wy, wz);
                        uvs[vi] = new Vector2(vx, vz);
                        norms[vi] = Vector3.up;
                    }
                }
                int ti = 0;
                for (int gz = 0; gz < N; gz++)
                {
                    for (int gx = 0; gx < N; gx++)
                    {
                        int a = gz * (N + 1) + gx;
                        int b = a + 1;
                        int c = a + (N + 1);
                        int d = c + 1;
                        tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                        tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                    }
                }
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.normals = norms;
                mesh.triangles = tris;
                mesh.RecalculateBounds();

                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = puddleMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }
    }
}
#endif
