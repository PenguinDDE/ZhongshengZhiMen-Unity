using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V22 Lightweight Camera-Following Ambient Micro-Particle System for 《众生之门》:
    /// - Zero-GC single ParticleSystem following the player across the 10.5 km² continent!
    /// - Automatically adapts particle emission rate, drift, size & color by Biome + Time-of-Day:
    ///   Sakura petals in BlossomValley/GatePlaza, snow flurries in SnowPeaks/GlacierCrown,
    ///   volcanic embers in ObsidianHighlands/SunkenColossus, sunlit pollen by day, and fireflies at night!
    /// </summary>
    public class AmbientAtmosphereFX : MonoBehaviour
    {
        public static AmbientAtmosphereFX Instance { get; private set; }

        private ParticleSystem _ps;
        private ParticleSystemRenderer _rend;
        private Material _mat;
        private Texture2D _softDotTex;
        private ParticleSystem.MainModule _main;
        private ParticleSystem.EmissionModule _emission;
        private float _refreshTimer = 0f;
        private bool _qualityEnabled = true;
        private BiomeId _lastBiome = (BiomeId)(-1);
        private bool _lastNight = false;

        private void Awake()
        {
            Instance = this;
            BuildParticleEmitter();
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
            if (_softDotTex != null) Destroy(_softDotTex);
        }

        private void BuildParticleEmitter()
        {
            var go = new GameObject("Zhongsheng_AmbientMotes");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            _main = _ps.main;
            _main.loop = true;
            _main.simulationSpace = ParticleSystemSimulationSpace.World;
            _main.maxParticles = 140;
            _main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            _main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            _main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            _main.gravityModifier = 0.0f;
            _main.startColor = new Color(1.0f, 0.94f, 0.76f, 0.72f);

            _emission = _ps.emission;
            _emission.rateOverTime = 16f;

            var shape = _ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 12f, 36f);

            var vel = _ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.9f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.25f, 0.35f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.6f);

            var colOverLife = _ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            _softDotTex = BuildSoftRadialDotTexture(64);
            _rend = go.GetComponent<ParticleSystemRenderer>();
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (sh != null)
            {
                _mat = new Material(sh);
                _mat.SetFloat("_Surface", 1f);
                _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _mat.SetInt("_ZWrite", 0);
                _mat.renderQueue = 3000;
                _mat.color = Color.white;
                if (_softDotTex != null)
                {
                    if (_mat.HasProperty("_BaseMap")) _mat.SetTexture("_BaseMap", _softDotTex);
                    _mat.mainTexture = _softDotTex;
                }
                _rend.sharedMaterial = _mat;
            }
            _rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _rend.receiveShadows = false;
        }

        private static Texture2D _sharedSoftDot;

        // URP 粒子着色器默认不透明、贴图纯白，直接 new 出来的材质会把每个粒子画成实心方块。
        // 统一走这里：换成柔边圆点贴图并改为半透明。编辑器生成器要存进场景或资产，传入已存盘的贴图。
        public static Material SoftParticleMaterial(Shader shader, Color color, Texture2D dot = null)
        {
            var m = new Material(shader) { color = color };
            if (dot == null)
            {
                if (_sharedSoftDot == null) _sharedSoftDot = BuildSoftRadialDotTexture(64);
                dot = _sharedSoftDot;
            }
            MakeSoftTransparent(m, dot);
            return m;
        }

        public static void MakeSoftTransparent(Material m, Texture2D dot)
        {
            m.SetTexture("_BaseMap", dot);
            m.SetFloat("_Surface", 1f);   // URP 17 粒子着色器按 _Surface 决定是否输出 alpha
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        public static Texture2D BuildSoftRadialDotTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return tex;
        }

        public void SetQualityEnabled(bool enableFx, int tier)
        {
            _qualityEnabled = enableFx && tier >= 1;
            if (_ps == null) return;
            if (!_qualityEnabled)
            {
                _ps.Pause(true);
                _ps.Clear();
            }
            else
            {
                if (!_ps.isPlaying) _ps.Play();
                ApplyBiomeStyle(_lastBiome, _lastNight, true);
            }
        }

        private void Update()
        {
            if (_ps == null || !_qualityEnabled) return;

            Vector3 anchor = Vector3.zero;
            if (AAACombatController.Instance != null && AAACombatController.Instance.hasEnteredWorld)
                anchor = AAACombatController.Instance.transform.position;
            else if (Camera.main != null)
                anchor = Camera.main.transform.position;

            _ps.transform.position = anchor + Vector3.up * 4.5f;

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0.75f;

            BiomeId biome = GameCatalog.GetBiome(anchor);
            float tod = DynamicAtmosphereSystem.Instance != null ? DynamicAtmosphereSystem.Instance.timeOfDay : 15.6f;
            bool isNight = tod < 6.2f || tod >= 19.0f;

            if (biome != _lastBiome || isNight != _lastNight)
            {
                ApplyBiomeStyle(biome, isNight, false);
            }
        }

        private void ApplyBiomeStyle(BiomeId biome, bool isNight, bool force)
        {
            _lastBiome = biome;
            _lastNight = isNight;
            if (_ps == null) return;

            int tier = PerformanceQualityDirector.Instance != null ? PerformanceQualityDirector.Instance.CurrentTier : 2;
            float tierMult = tier <= 1 ? 0.5f : tier == 2 ? 0.85f : 1.15f;

            var vel = _ps.velocityOverLifetime;
            if (biome == BiomeId.SnowPeaks || biome == BiomeId.GlacierCrown)
            {
                _main.startColor = new Color(0.92f, 0.96f, 1.0f, 0.82f);
                _main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.17f);
                vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 1.2f);
                vel.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.1f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
                _emission.rateOverTime = 28f * tierMult;
            }
            else if (biome == BiomeId.ObsidianHighlands || biome == BiomeId.SunkenColossus)
            {
                _main.startColor = new Color(1.85f, 0.65f, 0.20f, 0.88f); // Subtle warm HDR embers
                _main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
                vel.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                _emission.rateOverTime = 20f * tierMult;
            }
            else if (isNight)
            {
                _main.startColor = new Color(1.1f, 1.85f, 0.65f, 0.88f); // Bioluminescent fireflies
                _main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
                vel.x = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.20f, 0.45f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);
                _emission.rateOverTime = 22f * tierMult;
            }
            else if (biome == BiomeId.BlossomValley || biome == BiomeId.GatePlaza || biome == BiomeId.TownHub)
            {
                _main.startColor = new Color(0.98f, 0.78f, 0.84f, 0.80f); // Drifting sakura petals
                _main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.18f);
                vel.x = new ParticleSystem.MinMaxCurve(0.3f, 1.4f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.75f, -0.25f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.6f);
                _emission.rateOverTime = 20f * tierMult;
            }
            else
            {
                _main.startColor = new Color(1.0f, 0.96f, 0.78f, 0.58f); // Warm sunlit forest pollen motes
                _main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
                vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.6f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.25f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.5f);
                _emission.rateOverTime = 14f * tierMult;
            }
        }
    }
}
