using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Real Dynamic Open-World Day/Night Atmospheric Lighting System.
    /// Smoothly transitions Dawn -> Crisp Anime Noon -> Golden Hour Sunset -> Firefly Night!
    /// Press [T] anytime to cycle time-of-day and watch god-rays, shadows, and lanterns react live!
    /// </summary>
    public class DynamicAtmosphereSystem : MonoBehaviour
    {
        public static DynamicAtmosphereSystem Instance { get; private set; }

        [Range(0f, 24f)]
        public float timeOfDay = 16.85f; // Golden hour sunset warmth with sculptural 4K skybox clouds & clean shadows!
        public float minutesPerGameHour = 3.5f;
        public bool freezeTime = false;
        public Light sunLight;
        public readonly List<Light> nightLanterns = new List<Light>();

        private float _applyTimer = 0f;
        private Volume _globalVol;
        private Bloom _volBloom;
        private ColorAdjustments _volColorAdj;
        private SplitToning _volSplitToning;
        private bool _volCached = false;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (sunLight == null) sunLight = RenderSettings.sun;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Point) nightLanterns.Add(l);
            }
            EnsureVolumeCached();
            ApplyAtmosphere();
        }

        private void EnsureVolumeCached()
        {
            if (_volCached) return;
            _volCached = true;
            _globalVol = FindFirstObjectByType<Volume>();
            if (_globalVol != null && _globalVol.profile != null)
            {
                _globalVol.profile.TryGet(out _volBloom);
                _globalVol.profile.TryGet(out _volColorAdj);
                _globalVol.profile.TryGet(out _volSplitToning);
            }
        }

        public void SetTimeOfDay(float hour)
        {
            timeOfDay = Mathf.Repeat(hour, 24f);
            ApplyAtmosphere();
            AAACanvasHUD.Instance?.PushNotification($"❖ 开发者模式 · 天色已切换至：{GetTimeLabel()}");
        }

        public void FastForwardTime(float hours)
        {
            timeOfDay = (timeOfDay + hours) % 24f;
            ApplyAtmosphere();
        }

        public void ToggleDayNight()
        {
            FastForwardTime(4.0f);
            AAACanvasHUD.Instance?.PushNotification($"天色流转：{GetTimeLabel()}");
        }

        public string GetTimeLabel()
        {
            int h = Mathf.FloorToInt(timeOfDay);
            int m = Mathf.FloorToInt((timeOfDay - h) * 60f);
            string phase = timeOfDay < 6.5f ? "灵夜" : timeOfDay < 10f ? "晨曦" : timeOfDay < 16f ? "晴昼" : timeOfDay < 19.2f ? "暮金" : "星夜";
            return $"{phase} {h:00}:{m:00}";
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                FastForwardTime(3.0f);
            }

            if (!freezeTime)
            {
                float hoursPerSec = 1f / Mathf.Max(10f, minutesPerGameHour * 60f);
                timeOfDay = (timeOfDay + Time.deltaTime * hoursPerSec) % 24f;
            }

            _applyTimer -= Time.unscaledDeltaTime;
            if (_applyTimer <= 0f)
            {
                _applyTimer = 0.10f; // 10 Hz zero-overhead atmosphere & postFX sync!
                ApplyAtmosphere();
            }
        }

        public void ApplyAtmosphere()
        {
            EnsureVolumeCached();

            // Sun angle: sunrise 6:00, zenith 12:00, sunset 18:00
            float sunAngle = ((timeOfDay - 6f) / 12f) * 180f;
            float dayFactor = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.Deg2Rad * Mathf.Clamp(sunAngle, 0f, 180f))), 0.62f);
            float goldenFactor = Mathf.Clamp01(1f - Mathf.Abs(dayFactor - 0.38f) * 2.7f) * Mathf.Clamp01(dayFactor * 3.5f);

            if (sunLight != null)
            {
                float yaw = Mathf.Lerp(-60f, -24f, Mathf.InverseLerp(6f, 18f, timeOfDay));
                sunLight.transform.rotation = Quaternion.Euler(Mathf.Clamp(sunAngle > 90f ? 180f - sunAngle : sunAngle, 18f, 62f), yaw, 0f);
                Color noonCol = new Color(1.0f, 0.95f, 0.86f);
                Color goldCol = new Color(1.0f, 0.76f, 0.44f);
                Color moonCol = new Color(0.50f, 0.68f, 0.96f);

                Color c = Color.Lerp(moonCol, noonCol, dayFactor);
                c = Color.Lerp(c, goldCol, goldenFactor * 0.72f);
                sunLight.color = c;
                sunLight.intensity = Mathf.Lerp(0.75f, 2.15f, dayFactor);
                sunLight.shadowStrength = Mathf.Lerp(0.50f, 0.70f, dayFactor);
            }

            // Luminous GuoMan aerial perspective haze & balanced sky-blue indirect fill!
            Color fogDay = new Color(0.76f, 0.86f, 0.96f);
            Color fogGold = new Color(0.92f, 0.78f, 0.62f);
            Color fogNight = new Color(0.14f, 0.20f, 0.32f);
            Color fogCol = Color.Lerp(fogNight, fogDay, dayFactor);
            fogCol = Color.Lerp(fogCol, fogGold, goldenFactor * 0.68f);
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = Mathf.Lerp(0.00075f, 0.00024f, dayFactor);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.18f, 0.26f, 0.44f), new Color(0.48f, 0.64f, 0.90f), dayFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.18f, 0.22f, 0.32f), new Color(0.76f, 0.72f, 0.66f), dayFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.12f, 0.14f, 0.18f), new Color(0.44f, 0.40f, 0.36f), dayFactor);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.55f, 1.06f, dayFactor);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.45f, 1.0f, dayFactor);

            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(0.38f, 0.98f, dayFactor));
            }

            if (_volBloom != null)
            {
                _volBloom.intensity.value = Mathf.Lerp(0.30f, 0.26f, dayFactor) + goldenFactor * 0.06f;
            }
            if (_volColorAdj != null)
            {
                _volColorAdj.postExposure.value = Mathf.Lerp(0.02f, 0.04f, dayFactor);
            }
            if (_volSplitToning != null)
            {
                Color hi = Color.Lerp(new Color(0.84f, 0.90f, 1.0f), new Color(1.0f, 0.96f, 0.86f), dayFactor);
                hi = Color.Lerp(hi, new Color(1.0f, 0.84f, 0.62f), goldenFactor * 0.65f);
                _volSplitToning.highlights.value = hi;
            }

            // Automatically light up warm sanctuary lanterns at dusk & night (respects distance culling!)
            float lanternIntensity = Mathf.Lerp(4.2f, 0.65f, dayFactor) * (0.94f + Mathf.Sin(Time.time * 5.2f) * 0.06f);
            for (int i = 0; i < nightLanterns.Count; i++)
            {
                var l = nightLanterns[i];
                if (l != null && l.enabled) l.intensity = lanternIntensity;
            }
        }
    }
}
