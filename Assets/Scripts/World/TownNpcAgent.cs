using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public enum TownNpcRole
    {
        Blacksmith,   // 铁匠：购买武器防具 + 强化锻造
        Alchemist,    // 炼金药师：购买生命药水/磨刀石 + 收购怪物素材
        GuildMaster,  // 冒险者公会赏金官：接取与交付赏金任务
        Innkeeper,    // 旅馆老板娘：休整回满血耐 + 昼夜切换 + 传闻
        Villager,     // 镇民：漫步与对话
        Guard         // 城防卫兵：巡逻守城
    }

    /// <summary>
    /// Living Hub-Town NPC Controller:
    /// - Zero-alloc static registry TownNpcAgent.All (ZERO FindObjectsByType!)
    /// - Shopkeepers stand warmly at their storefront & turn smoothly toward the player when approached
    /// - Villagers & patrolling guards stroll naturally along town paths using real Mixamo Mocap!
    /// </summary>
    public class TownNpcAgent : MonoBehaviour
    {
        public static readonly List<TownNpcAgent> All = new List<TownNpcAgent>();

        public string npcName = "镇民";
        public string roleTitle = "居民";
        public TownNpcRole role = TownNpcRole.Villager;
        public string greeting = "欢迎来到众生古镇！";
        public float patrolRadius = 0f;
        public float patrolSpeed = 2.0f;

        private Vector3 _homePos;
        private Quaternion _homeRot;
        private Vector3 _patrolTarget;
        private float _pauseTimer = 2f;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Start()
        {
            _homePos = transform.position;
            _homeRot = transform.rotation;
            _patrolTarget = _homePos;
        }

        public string GetInteractPrompt() => role switch
        {
            TownNpcRole.Blacksmith => $"[F] 铁匠铺 · {npcName}（买武器 / 买防具 / 强化锻造）",
            TownNpcRole.Alchemist => $"[F] 炼金药房 · {npcName}（买药水 / 卖战利品换金币）",
            TownNpcRole.GuildMaster => $"[F] 冒险者公会 · {npcName}（领悬赏任务与金币赏金）",
            TownNpcRole.Innkeeper => $"[F] 众生旅馆 · {npcName}（休整回满 / 切换昼夜）",
            _ => $"[F] 与 {npcName}（{roleTitle}）交谈"
        };

        private void Update()
        {
            var player = AAACombatController.Instance;
            if (player == null || !player.hasEnteredWorld) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float sqrDist = toPlayer.sqrMagnitude;

            // Face player warmly when nearby!
            if (sqrDist < 22f && sqrDist > 0.25f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), Time.deltaTime * 5.5f);
                return;
            }

            // Patrol / stroll gently for Villagers & Patrol Guards
            if (patrolRadius > 0.5f && sqrDist < 3600f)
            {
                if (_pauseTimer > 0f)
                {
                    _pauseTimer -= Time.deltaTime;
                    if (_pauseTimer <= 0f)
                    {
                        Vector2 rnd = Random.insideUnitCircle * patrolRadius;
                        _patrolTarget = _homePos + new Vector3(rnd.x, 0f, rnd.y);
                    }
                    return;
                }

                Vector3 toDst = _patrolTarget - transform.position;
                toDst.y = 0f;
                if (toDst.sqrMagnitude < 0.35f)
                {
                    _pauseTimer = Random.Range(2.2f, 5.0f);
                }
                else
                {
                    Vector3 dir = toDst.normalized;
                    if (Physics.Raycast(transform.position + Vector3.up * 0.9f, dir, out RaycastHit hit, 0.95f, ~0, QueryTriggerInteraction.Ignore)
                        && hit.collider != null
                        && Mathf.Abs(hit.normal.y) < 0.55f
                        && hit.collider.GetComponentInParent<TownNpcAgent>() == null
                        && hit.collider.GetComponentInParent<AAACombatController>() == null)
                    {
                        _pauseTimer = 0.65f;
                        Vector2 rnd = Random.insideUnitCircle * patrolRadius;
                        _patrolTarget = _homePos + new Vector3(rnd.x, 0f, rnd.y);
                        return;
                    }
                    Vector3 next = transform.position + dir * patrolSpeed * Time.deltaTime;
                    if (Terrain.activeTerrain != null)
                        next.y = Terrain.activeTerrain.SampleHeight(next) + Terrain.activeTerrain.transform.position.y;
                    transform.position = next;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
                }
            }
            else if (sqrDist < 2500f)
            {
                // Shopkeepers smoothly face forward at their stall when player walks away
                transform.rotation = Quaternion.Slerp(transform.rotation, _homeRot, Time.deltaTime * 3.5f);
            }
        }
    }
}
