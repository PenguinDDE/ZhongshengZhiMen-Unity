using UnityEngine;

namespace ZhongshengZhiMen
{
    public class SpiritBladeProjectile : MonoBehaviour
    {
        public Vector3 velocity;
        public float damage;
        public float life = 1.6f;
        public float aoeRadius = 0f;
        public float stunSec = 0f;
        public Color color = Color.cyan;
        public AAACombatController owner;

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            transform.position += velocity * dt;
            transform.Rotate(0f, 0f, 420f * dt);

            var barrels = ExplosiveBarrel.All;
            for (int i = 0; i < barrels.Count; i++)
            {
                var b = barrels[i];
                if (b == null || b.isExploded) continue;
                if ((transform.position - (b.transform.position + Vector3.up * 0.7f)).sqrMagnitude <= 4.0f)
                {
                    b.Ignite(0.08f);
                    Destroy(gameObject);
                    return;
                }
            }

            var enemies = AAAEnemyAgent.AllAgents;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;

                float hitR = e.role == BotRole.WorldBoss ? 3.2f : 1.5f;
                if (Vector3.Distance(transform.position, e.transform.position + Vector3.up * 1.2f) <= hitR)
                {
                    if (aoeRadius > 0.1f && owner != null)
                    {
                        owner.DealAoEDamage(transform.position, aoeRadius, damage, stunSec, color, false);
                    }
                    else
                    {
                        bool crit = Random.value < 0.25f;
                        float finalD = e.TakeDamage(crit ? damage * 1.55f : damage, "player", velocity.normalized);
                        if (stunSec > 0f) e.ApplyStun(stunSec);
                        CombatVFXSystem.Instance?.SpawnHitSparks(transform.position, color, crit ? 28 : 16);
                        AAACanvasHUD.Instance?.SpawnDamageNumber(e.transform.position + Vector3.up * 2.1f, Mathf.RoundToInt(finalD), crit);
                        AAACanvasHUD.Instance?.RegisterCombatHit(crit);
                        AAAAudioEngine.Instance?.PlayHit(crit);
                    }
                    Destroy(gameObject);
                    return;
                }
            }

            if (life <= 0f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            var r = GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null) Destroy(r.sharedMaterial);
        }
    }
}
