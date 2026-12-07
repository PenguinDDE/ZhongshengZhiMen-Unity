using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Pure-Human Fantasy Hero Model, Equipment & Outfit Manager:
    /// - Supports switching between 6 distinct rigged human fantasy hero models (Quaternius Adventurers/Soldiers/Mage/Commander + Classic Swordsman)!
    /// - Automatically preserves native handcrafted PBR/color palettes on Quaternius fantasy models while still allowing outfit color customization.
    /// - Supports all 6 real 3D weapons aligned cleanly to BOTH Quaternius Hand.R and VRoid J_Bip_R_Hand grips!
    /// </summary>
    public class HeroWardrobeManager : MonoBehaviour
    {
        public static HeroWardrobeManager Instance { get; private set; }

        [Header("Wired by WorldBuilder: Base Human Prefab, 6 Selectable Hero Models & 6 3D Weapons")]
        public GameObject humanPrefab;
        public GameObject[] heroModelPrefabs;
        public GameObject[] weaponPrefabs;

        private GameObject _activeVisualRoot;

        private void Awake() => Instance = this;

        private void Start()
        {
            var existing = transform.Find("Hero_Visual_Root");
            if (existing != null) _activeVisualRoot = existing.gameObject;

            var combat = GetComponent<AAACombatController>();
            if (combat != null && combat.Save != null)
            {
                ApplyHumanLoadout(combat.Save.outfitId, combat.Save.weaponId, false, combat.Save.heroModelId);
            }
        }

        public void SwitchHeroModel(int modelId)
        {
            var combat = GetComponent<AAACombatController>();
            int outfitId = combat != null && combat.Save != null ? combat.Save.outfitId : 0;
            int weaponId = combat != null && combat.Save != null ? combat.Save.weaponId : 0;
            ApplyHumanLoadout(outfitId, weaponId, true, modelId);
            if (combat != null && combat.Save != null)
            {
                string mName = GameCatalog.HeroModelNames[Mathf.Clamp(combat.Save.heroModelId, 0, GameCatalog.HeroModelNames.Length - 1)];
                AAACanvasHUD.Instance?.PushNotification($"✨ 已切换主角人物模型：【{mName}】");
            }
        }

        public void ApplyHumanLoadout(int outfitId, int weaponId, bool playVfx = true, int modelIdOverride = -1)
        {
            outfitId = Mathf.Clamp(outfitId, 0, GameCatalog.Outfits.Length - 1);
            weaponId = Mathf.Clamp(weaponId, 0, GameCatalog.WeaponNames.Length - 1);

            var combat = GetComponent<AAACombatController>();
            int modelId = modelIdOverride >= 0 ? modelIdOverride : (combat != null && combat.Save != null ? combat.Save.heroModelId : 0);
            if (heroModelPrefabs != null && heroModelPrefabs.Length > 0)
                modelId = Mathf.Clamp(modelId, 0, heroModelPrefabs.Length - 1);

            GameObject chosenPrefab = (heroModelPrefabs != null && modelId >= 0 && modelId < heroModelPrefabs.Length && heroModelPrefabs[modelId] != null)
                ? heroModelPrefabs[modelId]
                : humanPrefab;
            if (chosenPrefab == null) return;

            // CRITICAL: Detach & disable old visual hierarchy BEFORE creating & rebinding the new one!
            if (_activeVisualRoot != null)
            {
                _activeVisualRoot.SetActive(false);
                _activeVisualRoot.transform.SetParent(null, false);
                Destroy(_activeVisualRoot);
                _activeVisualRoot = null;
            }
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var ch = transform.GetChild(i);
                if (ch.name == "Hero_Visual_Root")
                {
                    ch.gameObject.SetActive(false);
                    ch.SetParent(null, false);
                    Destroy(ch.gameObject);
                }
            }

            var outfit = GameCatalog.Outfits[outfitId];
            _activeVisualRoot = new GameObject("Hero_Visual_Root");
            _activeVisualRoot.transform.SetParent(transform, false);
            _activeVisualRoot.transform.localPosition = Vector3.zero;
            _activeVisualRoot.transform.localRotation = Quaternion.identity;

            var model = Instantiate(chosenPrefab, _activeVisualRoot.transform);
            model.name = "HumanRigModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one * 1.06f;

            ApplyHumanMaterials(model, new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f), outfit.topColor, outfit.bottomColor, outfitId > 0);

            // Auto-align facing (+Z), normalize height (~1.72m), fix VRoid leg ratio & build Mixamo Humanoid Avatar!
            Animator mocapAnim = HumanAvatarBuilder.SetupHumanoidMocapAnimator(_activeVisualRoot);
            Transform rHand = FindRightHandBone(model.transform);
            if (mocapAnim == null)
            {
                rHand = ProceduralAnimeRigDriver.ApplyNaturalHeroStance(model, true);
            }
            AttachWeaponStatic(rHand, weaponPrefabs, weaponId);

            var rig = GetComponent<ProceduralAnimeRigDriver>();
            if (rig != null) rig.RebindSkeleton(_activeVisualRoot.transform);

            if (combat != null && combat.Save != null)
            {
                combat.Save.heroModelId = modelId;
                combat.Save.outfitId = outfitId;
                combat.Save.weaponId = weaponId;
                combat.Save.race = RaceId.Human;
                GameCatalog.WriteSave(combat.Save);
            }

            if (playVfx)
            {
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.1f, 3.2f, outfit.accentColor * 1.3f, 0.3f);
                AAAAudioEngine.Instance?.PlayChime();
            }
        }

        public static bool IsQuaterniusRig(GameObject root)
        {
            if (root == null) return false;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "CharacterArmature" || t.name == "UpperArm.L") return true;
            }
            return false;
        }

        private static float MeasureWeaponMaxDim(GameObject root)
        {
            if (root == null) return 1.0f;
            float maxD = 0.0f;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Vector3 sz = mf.sharedMesh.bounds.size;
                Vector3 ls = mf.transform.lossyScale;
                float dx = Mathf.Abs(sz.x * ls.x);
                float dy = Mathf.Abs(sz.y * ls.y);
                float dz = Mathf.Abs(sz.z * ls.z);
                maxD = Mathf.Max(maxD, Mathf.Max(dx, Mathf.Max(dy, dz)));
            }
            return maxD > 0.05f ? maxD : 1.0f;
        }

        public static void AttachWeaponStatic(Transform rightHand, GameObject[] weapons, int weaponId)
        {
            if (rightHand == null || weapons == null || weapons.Length == 0) return;
            GameObject wPrefab = weapons[weaponId % weapons.Length];
            if (wPrefab == null) return;

            var w = Instantiate(wPrefab, rightHand);
            w.name = "Equipped_Weapon";

            bool isQuaterniusHand = rightHand.name.Equals("Hand.R", System.StringComparison.OrdinalIgnoreCase);
            // CRITICAL: Quaternius Blender armatures carry 100x cm->m scale on Hand.R -> normalize by lossyScale!
            float invScale = 1f / Mathf.Max(0.01f, rightHand.lossyScale.x);

            int slot = weaponId % weapons.Length;
            float[] targetLengths = { 1.0f, 1.12f, 1.42f, 1.78f, 0.58f, 1.28f };
            float normScale = slot == 0 ? 1.0f : (targetLengths[slot] / MeasureWeaponMaxDim(wPrefab));

            if (isQuaterniusHand)
            {
                // Quaternius Blender Hand.R: +Y runs down fingers, +Z points forward out of palm!
                if (slot == 0) // 玄铁长刀 (SpiritKatana: blade along -X -> +90 Y aligns blade cleanly forward along +Z!)
                {
                    w.transform.localPosition = new Vector3(0.0f, 0.08f, 0.03f) * invScale;
                    w.transform.localRotation = Quaternion.Euler(0f, -90f, 10f);
                    w.transform.localScale = Vector3.one * (0.85f * invScale);
                }
                else
                {
                    w.transform.localPosition = new Vector3(0.0f, 0.08f, 0.03f) * invScale;
                    w.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    w.transform.localScale = Vector3.one * (normScale * invScale);
                }
            }
            else
            {
                // VRoid J_Bip_R_Hand space: -Z points forward out of right fist!
                if (slot == 0)
                {
                    w.transform.localPosition = new Vector3(0.075f, -0.02f, -0.02f);
                    w.transform.localRotation = Quaternion.Euler(0f, -90f, 12f);
                    w.transform.localScale = Vector3.one * 0.80f;
                }
                else
                {
                    float tiltX = slot == 3 ? -80f : slot == 4 ? -88f : -85f;
                    w.transform.localPosition = new Vector3(0.075f, -0.02f, slot == 3 ? 0.0f : -0.02f);
                    w.transform.localRotation = Quaternion.Euler(tiltX, 0f, 0f);
                    w.transform.localScale = Vector3.one * normScale;
                }
            }
            ApplyBOTWToonToProp(w, Color.white);
        }

        public static void ApplyHumanMaterials(GameObject root, Color hairCol, Color eyeCol, Color topCol, Color botCol, bool allowFantasyTint = false)
        {
            if (root == null) return;
            var toonShader = Shader.Find("ZhongshengBOTW/ToonCharacter");
            if (toonShader == null) return;

            bool isQuaternius = IsQuaterniusRig(root);

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                var upgraded = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    string n = src.name.ToLowerInvariant();

                    if (isQuaternius)
                    {
                        // Preserve Quaternius handcrafted fantasy palette while warming chalky NPC skin tints!
                        Color origCol = ExtractColor(src);
                        var m = new Material(toonShader);
                        Texture mainTex = ExtractTexture(src);
                        if (mainTex != null) m.SetTexture("_BaseMap", mainTex);

                        bool isSkinMat = n.Contains("skin") || n.Contains("face") || n.Contains("head") || n.Contains("hand");
                        if (isSkinMat)
                            origCol = Color.Lerp(origCol, new Color(0.95f, 0.78f, 0.66f, 1f), 0.38f);

                        // Optionally tint primary tunic color when player switches armor outfits in [C] or Blacksmith!
                        bool isPrimaryTunic = allowFantasyTint && (n == "green" || n == "lightgreen" || n == "blue" || n == "red" || n == "purple");
                        Color finalCol = isPrimaryTunic ? Color.Lerp(origCol, topCol, 0.72f) : origCol;

                        m.SetColor("_BaseColor", finalCol);
                        m.SetFloat("_ColorMix", mainTex != null ? 0.0f : 1.0f);
                        m.SetColor("_ShadowColor", new Color(0.74f, 0.74f, 0.80f, 1f));
                        m.SetFloat("_RimIntensity", n.Contains("gold") || n.Contains("metal") ? 0.40f : 0.15f);
                        m.SetFloat("_OutlineWidth", (n.Contains("eye") || n.Contains("brow")) ? 0f : 0.0012f);
                        m.SetFloat("_Cutoff", 0.0f);
                        upgraded[i] = m;
                        continue;
                    }

                    // GuoMan / VRoid AnimeRoster material upgrader: preserve high-res handcrafted textures on default outfit!
                    var vm = new Material(toonShader);
                    Texture vTex = ExtractTexture(src);
                    if (vTex != null) vm.SetTexture("_BaseMap", vTex);

                    bool isIris = n.Contains("eyeiris") || n.Contains("iris");
                    bool isSkinOrFace = !isIris && (n.Contains("face") || n.Contains("skin") || n.Contains("eyewhite") || n.Contains("eyehighlight") || n.Contains("eyeextra") || n.Contains("mouth") || n.Contains("brow") || n.Contains("lash"));
                    bool isHair = n.Contains("hair");
                    bool isBottom = n.Contains("bottom") || n.Contains("shoes") || n.Contains("pant") || n.Contains("skirt") || n.Contains("boot");
                    bool isTransparentDetail = n.Contains("eyeline") || n.Contains("eyelash") || n.Contains("eyebrow") || n.Contains("highlight") || n.Contains("brow");

                    if (!allowFantasyTint)
                    {
                        vm.SetColor("_BaseColor", vTex != null ? Color.white : ExtractColor(src));
                        vm.SetFloat("_ColorMix", 0.0f);
                        vm.SetColor("_ShadowColor", isSkinOrFace ? new Color(0.86f, 0.78f, 0.80f, 1f) : new Color(0.74f, 0.76f, 0.84f, 1f));
                        vm.SetFloat("_RimIntensity", isIris ? 0.05f : isSkinOrFace ? 0.14f : 0.24f);
                        vm.SetFloat("_OutlineWidth", (isIris || isTransparentDetail) ? 0f : 0.0010f);
                        vm.SetFloat("_Cutoff", isTransparentDetail ? 0.36f : 0.12f);
                        upgraded[i] = vm;
                        continue;
                    }

                    if (isSkinOrFace)
                    {
                        vm.SetColor("_BaseColor", Color.white);
                        vm.SetFloat("_ColorMix", 0.0f);
                        vm.SetColor("_ShadowColor", new Color(0.86f, 0.78f, 0.80f, 1f));
                        vm.SetFloat("_RimIntensity", 0.14f);
                        vm.SetFloat("_OutlineWidth", isTransparentDetail ? 0f : 0.0010f);
                        vm.SetFloat("_Cutoff", isTransparentDetail ? 0.36f : 0.12f);
                    }
                    else if (isIris)
                    {
                        vm.SetColor("_BaseColor", vTex != null ? Color.white : eyeCol);
                        vm.SetFloat("_ColorMix", vTex != null ? 0.0f : 0.72f);
                        vm.SetColor("_ShadowColor", Color.white);
                        vm.SetFloat("_RimIntensity", 0.05f);
                        vm.SetFloat("_OutlineWidth", 0f);
                        vm.SetFloat("_Cutoff", 0.2f);
                    }
                    else if (isHair)
                    {
                        vm.SetColor("_BaseColor", vTex != null ? Color.white : hairCol);
                        vm.SetFloat("_ColorMix", vTex != null ? 0.0f : 0.85f);
                        vm.SetColor("_ShadowColor", new Color(0.70f, 0.72f, 0.80f, 1f));
                        vm.SetFloat("_RimIntensity", 0.26f);
                        vm.SetFloat("_OutlineWidth", 0.0012f);
                        vm.SetFloat("_Cutoff", 0.24f);
                    }
                    else
                    {
                        vm.SetColor("_BaseColor", isBottom ? botCol : topCol);
                        vm.SetFloat("_ColorMix", 0.45f);
                        vm.SetColor("_ShadowColor", new Color(0.72f, 0.75f, 0.84f, 1f));
                        vm.SetFloat("_RimIntensity", 0.24f);
                        vm.SetFloat("_OutlineWidth", 0.0012f);
                        vm.SetFloat("_Cutoff", 0.12f);
                    }
                    upgraded[i] = vm;
                }
                r.sharedMaterials = upgraded;
            }
        }

        public static void ApplyBOTWToonToProp(GameObject root, Color tint)
        {
            if (root == null) return;
            var toonShader = Shader.Find("ZhongshengBOTW/ToonCharacter");
            if (toonShader == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                var upgraded = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var m = new Material(toonShader);
                    Texture t = ExtractTexture(mats[i]);
                    if (t != null) m.SetTexture("_BaseMap", t);
                    Color baseCol = ExtractColor(mats[i]);
                    m.SetColor("_BaseColor", baseCol * tint);
                    m.SetFloat("_ColorMix", t != null ? 0.0f : 1.0f);
                    m.SetFloat("_OutlineWidth", 0.0014f);
                    m.SetFloat("_Cutoff", 0.0f);
                    upgraded[i] = m;
                }
                r.sharedMaterials = upgraded;
            }
        }

        public static Transform FindRightHandBone(Transform root)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("r_hand") || n == "hand.r" || n.EndsWith("righthand")) return t;
            }
            return null;
        }

        private static Texture ExtractTexture(Material m)
        {
            if (m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture") != null) return m.GetTexture("baseColorTexture");
            if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) return m.GetTexture("_BaseMap");
            if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) return m.GetTexture("_MainTex");
            return m.mainTexture;
        }

        private static Color ExtractColor(Material m)
        {
            if (m.HasProperty("baseColorFactor")) return m.GetColor("baseColorFactor");
            if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            if (m.HasProperty("_Color")) return m.GetColor("_Color");
            return Color.white;
        }
    }
}
