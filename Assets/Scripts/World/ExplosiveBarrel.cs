using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V17 Breath-of-the-Wild Style Explosive Fire Barrel:
    /// Placed inside bandit camps & outposts! Strike with any sword slash, E skill, or ranged Spirit Blade
    /// to trigger a 0.18s fuse flash followed by a massive 11.5m chain-reaction blast (240 AoE dmg + stun + shake)!
    /// </summary>
    public class ExplosiveBarrel : MonoBehaviour
    {
        public static readonly List<ExplosiveBarrel> All = new List<ExplosiveBarrel>();

        public float blastRadius = 11.5f;
        public float blastDamage = 240f;
        public bool isIgnited;
        public bool isExploded;
        public Vector3 WorldPos { get; private set; }

        private float _fuseTimer;
        private float _respawnTimer;
        private Vector3 _baseScale;
        private Renderer[] _rends;
        private Collider[] _cols;

        private void Awake()
        {
            WorldPos = transform.position;
            if (!All.Contains(this)) All.Add(this);
            _baseScale = transform.localScale;
            _rends = GetComponentsInChildren<Renderer>(true);
            _cols = GetComponentsInChildren<Collider>(true);
            enabled = false; // Zero-CPU when standing idle across 280+ barrels!
        }

        private void OnDestroy() { All.Remove(this); }

        public void Ignite(float delay = 0.16f)
        {
            if (isIgnited || isExploded) return;
            isIgnited = true;
            _fuseTimer = Mathf.Max(0.05f, delay);
            enabled = true;
            CombatVFXSystem.Instance?.SpawnHitSparks(transform.position + Vector3.up * 0.7f, new Color(2.4f, 0.7f, 0.15f), 14);
            AAAAudioEngine.Instance?.PlayHit(false);
        }

        private void Update()
        {
            if (isExploded)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    isExploded = false;
                    isIgnited = false;
                    transform.localScale = _baseScale;
                    SetVisible(true);
                    enabled = false;
                }
                return;
            }

            if (!isIgnited) return;

            _fuseTimer -= Time.deltaTime;
            float pulse = 1f + Mathf.Sin(Time.time * 48f) * 0.14f;
            transform.localScale = _baseScale * pulse;

            if (_fuseTimer <= 0f) Detonate();
        }

        private void Detonate()
        {
            isExploded = true;
            isIgnited = false;
            _respawnTimer = 180f;
            SetVisible(false);

            Vector3 center = transform.position + Vector3.up * 0.5f;
            BOTWChemistryEngine.EnsureInstance()?.TriggerElementAt(center, BOTWElement.Fire, 6.5f, 45f, null);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(center, blastRadius, new Color(2.8f, 0.75f, 0.12f), 0.55f);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(center + Vector3.up * 0.6f, blastRadius * 0.62f, new Color(2.8f, 1.85f, 0.35f), 0.42f);
            CombatVFXSystem.Instance?.SpawnHitSparks(center, new Color(2.8f, 0.95f, 0.18f), 42);
            AAAAudioEngine.Instance?.PlayBossRoar();

            var player = AAACombatController.Instance;
            int hitCount = 0;

            var enemies = AAAEnemyAgent.AllAgents;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                float d = Vector3.Distance(center, e.transform.position);
                if (d <= blastRadius)
                {
                    float falloff = Mathf.Lerp(1.0f, 0.55f, d / blastRadius);
                    float dmg = (player != null && player.devOneHitKill) ? 99999f : blastDamage * falloff;
                    float dealt = e.TakeDamage(dmg, "player", (e.transform.position - center).normalized * 2.2f);
                    e.ApplyStun(1.8f);
                    if (dealt > 0f)
                    {
                        hitCount++;
                        AAACanvasHUD.Instance?.SpawnDamageNumber(e.transform.position + Vector3.up * 2.3f, Mathf.RoundToInt(dealt), true);
                    }
                }
            }

            // Chain-react any neighboring barrels within 10m!
            for (int i = 0; i < All.Count; i++)
            {
                var other = All[i];
                if (other == null || other == this || other.isExploded || other.isIgnited) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= 100f)
                    other.Ignite(0.14f);
            }

            if (player != null)
            {
                float pDist = Vector3.Distance(center, player.transform.position);
                if (pDist < 28f) player.AddCameraShake(Mathf.Lerp(0.68f, 0.15f, pDist / 28f));
                if (hitCount > 0)
                    AAACanvasHUD.Instance?.PushNotification($"✦ 烈焰炸药桶轰鸣引爆！瞬间炸伤并眩晕 {hitCount} 名敌人！");
            }
        }

        private void SetVisible(bool vis)
        {
            if (_rends != null) for (int i = 0; i < _rends.Length; i++) if (_rends[i] != null) _rends[i].enabled = vis;
            if (_cols != null) for (int i = 0; i < _cols.Length; i++) if (_cols[i] != null) _cols[i].enabled = vis;
        }
    }
}
