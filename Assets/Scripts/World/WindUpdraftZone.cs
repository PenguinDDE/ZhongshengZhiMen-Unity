using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V17 Breath-of-the-Wild Style Thermal Wind Updraft Column:
    /// Swirling emerald-white wind currents placed across plains, hills & lookout ridges!
    /// Step or jump inside to rocket 30m skyward with auto-glider unfurl and soar through sky ring courses!
    /// </summary>
    public class WindUpdraftZone : MonoBehaviour
    {
        public static readonly List<WindUpdraftZone> All = new List<WindUpdraftZone>();

        public string updraftName = "旷野上升气流";
        public float radius = 4.2f;
        public float columnHeight = 32f;
        public float liftVelocity = 19.5f;

        private float _soundCooldown;
        private Transform _swirlVisual;

        private void Awake()
        {
            _swirlVisual = transform.Find("SwirlRings");
        }

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Update()
        {
            var player = AAACombatController.Instance;
            if (player == null || !player.hasEnteredWorld) return;
            Vector3 p = player.transform.position;
            Vector3 o = transform.position;
            float dx = p.x - o.x, dz = p.z - o.z;
            float hSqr = dx * dx + dz * dz;
            if (hSqr > 14400f) return; // Fast early-out beyond 120m across 10.5km2 continent!

            float dt = Time.deltaTime;
            if (_swirlVisual != null) _swirlVisual.Rotate(0f, 135f * dt, 0f);
            if (_soundCooldown > 0f) _soundCooldown -= dt;
            if (player.isDowned || player.isDevFlying) return;

            float dy = p.y - o.y;
            if (dy < -1.5f || dy > columnHeight) return;

            if (hSqr <= radius * radius)
            {
                player.ApplyWindUpdraftImpulse(liftVelocity);
                if (_soundCooldown <= 0f)
                {
                    _soundCooldown = 1.6f;
                    AAAAudioEngine.Instance?.PlaySkill();
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(new Vector3(o.x, p.y + 0.3f, o.z), 5.2f, new Color(0.35f, 1.9f, 1.15f), 0.38f);
                    AAACanvasHUD.Instance?.PushNotification($"▸ 乘上【{updraftName}】直冲云霄！御风滑翔穿越空中风环吧！");
                }
            }
        }
    }
}
