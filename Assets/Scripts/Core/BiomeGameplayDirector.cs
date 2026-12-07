using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V37 Biome-Specific Environmental Gameplay Director:
    /// Gives every region distinct BOTW-style survival & traversal mechanics:
    /// - Volcanic (CrimsonCaldera / ObsidianHighlands / SunkenColossus): Extreme Heat + Thermal Updrafts
    /// - Glacier / Snow (SnowPeaks / GlacierCrown / AbyssalGlacier): Freezing Cold (mitigated by campfires/buffs)
    /// - Ancient Forest / Sakura (GiantForest / BlossomValley): Spirit Canopy (+35% Stamina & Spirit regen)
    /// - Wind Canyon / Sword Peaks / Dragonspine: Updraft Winds (glide lift & -50% glide stamina drain)
    /// - Mirror Sea / Celestial Sea / LanxiLake: Hydro Resonance (swift swim & lightning conduction)
    /// </summary>
    public class BiomeGameplayDirector : MonoBehaviour
    {
        public static BiomeGameplayDirector Instance { get; private set; }

        public BiomeId CurrentBiome { get; private set; } = BiomeId.GatePlaza;
        public string ActiveBiomeEffectTag { get; private set; } = "";
        public float SpiritRegenBonus { get; private set; } = 1f;
        public float GlideLiftBonus { get; private set; } = 0f;
        public bool IsHydroResonance { get; private set; } = false;

        private float _evalTimer;
        private float _hazardTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("BiomeGameplayDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<BiomeGameplayDirector>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            var ctrl = AAACombatController.Instance;
            if (ctrl == null || !ctrl.hasEnteredWorld) return;

            _evalTimer -= Time.deltaTime;
            if (_evalTimer <= 0f)
            {
                _evalTimer = 0.25f;
                CurrentBiome = GameCatalog.GetBiome(ctrl.transform.position);
                UpdateBiomeEffectState(CurrentBiome);
            }

            // Active Spirit Canopy regeneration boost
            if (SpiritRegenBonus > 1.01f && ctrl.spiritEnergy < ctrl.maxSpiritEnergy)
                ctrl.spiritEnergy = Mathf.Min(ctrl.maxSpiritEnergy, ctrl.spiritEnergy + 4.5f * (SpiritRegenBonus - 1f) * Time.deltaTime);

            // Active Wind Canyon / Dragonspine / Sword Peaks glide updraft lift
            if (GlideLiftBonus > 0.01f && ctrl.isGliding)
                ctrl.transform.position += Vector3.up * (GlideLiftBonus * Time.deltaTime);

            // Volcanic Extreme Heat / Glacier Freezing Cold survival tick
            // Mitigated by food buff, nearby lit SpiritBrazier (in cold), or swimming/water (in heat)
            bool isVolcanic = CurrentBiome == BiomeId.CrimsonCaldera || CurrentBiome == BiomeId.ObsidianHighlands || CurrentBiome == BiomeId.SunkenColossus;
            bool isGlacial  = CurrentBiome == BiomeId.AbyssalGlacier || CurrentBiome == BiomeId.GlacierCrown || CurrentBiome == BiomeId.SnowPeaks;
            if ((isVolcanic || isGlacial) && !ctrl.isDowned && !ctrl.devGodMode)
            {
                bool protectedByFood = ctrl.defBuffLeft > 0.5f || ctrl.staminaBuffLeft > 0.5f;
                bool warmedByFire = false;
                if (isGlacial)
                {
                    var braziers = SpiritBrazier.All;
                    for (int i = 0; i < braziers.Count; i++)
                    {
                        if (braziers[i] != null && braziers[i].isIgnited && Vector3.Distance(braziers[i].transform.position, ctrl.transform.position) < 14f)
                        {
                            warmedByFire = true;
                            break;
                        }
                    }
                }
                bool cooledByWater = isVolcanic && ctrl.transform.position.y < GameCatalog.WaterLevel + 0.8f;

                if (!protectedByFood && !warmedByFire && !cooledByWater)
                {
                    _hazardTimer += Time.deltaTime;
                    if (_hazardTimer >= 2.5f)
                    {
                        _hazardTimer = 0f;
                        ctrl.hp = Mathf.Max(1f, ctrl.hp - 3f);
                        AAACanvasHUD.Instance?.PushNotification(isVolcanic
                            ? "⚠ 火山灼热！HP 持续流失（食用防御/耐力料理或靠近水源降温）"
                            : "⚠ 极寒霜域！HP 持续流失（靠近点燃的篝火取暖或食用御寒料理）");
                    }
                }
                else
                {
                    _hazardTimer = 0f;
                }
            }
            else
            {
                _hazardTimer = 0f;
            }
        }

        private void UpdateBiomeEffectState(BiomeId b)
        {
            SpiritRegenBonus = 1f;
            GlideLiftBonus = 0f;
            IsHydroResonance = false;
            switch (b)
            {
                case BiomeId.GiantForest:
                case BiomeId.BlossomValley:
                    SpiritRegenBonus = 1.35f;
                    ActiveBiomeEffectTag = "灵森庇护 (+35%回灵)";
                    break;
                case BiomeId.EmeraldCanyon:
                case BiomeId.JadeSwordPeaks:
                case BiomeId.Dragonspine:
                    GlideLiftBonus = 1.4f;
                    ActiveBiomeEffectTag = "御风气流 (滑翔浮升)";
                    break;
                case BiomeId.CrimsonCaldera:
                case BiomeId.ObsidianHighlands:
                case BiomeId.SunkenColossus:
                    GlideLiftBonus = 1.1f;
                    ActiveBiomeEffectTag = "灼热裂谷 (热风/防暑增益)";
                    break;
                case BiomeId.SnowPeaks:
                case BiomeId.GlacierCrown:
                case BiomeId.AbyssalGlacier:
                    ActiveBiomeEffectTag = "极寒霜域 (需料理御寒)";
                    break;
                case BiomeId.LanxiLake:
                case BiomeId.MirrorSea:
                case BiomeId.CelestialSea:
                    IsHydroResonance = true;
                    ActiveBiomeEffectTag = "水灵共振 (游速+35%/导电增幅)";
                    break;
                default:
                    ActiveBiomeEffectTag = "";
                    break;
            }
        }
    }
}
