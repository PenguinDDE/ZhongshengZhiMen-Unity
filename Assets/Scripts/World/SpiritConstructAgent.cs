using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// 《罗小黑战记》造物系（坛九/画虎/酒仙）核心具象化造物：
    /// 真实独立作战的 3D 金珀「灵体剑傀分身」与「玄金灵炮」！
    /// 自动索敌、高速游弋、挥出金色剑气斩击或发射高能灵能束，替主角分担火力并协同收割。
    /// </summary>
    public class SpiritConstructAgent : MonoBehaviour
    {
        public static readonly List<SpiritConstructAgent> All = new List<SpiritConstructAgent>();

        public bool isTurret = false;
        public float lifetime = 18f;
        public float attackDamage = 32f;
        public float moveSpeed = 11.5f;
        public Color constructColor = new Color(1.0f, 0.72f, 0.22f);

        private float _attackCd = 0.25f;
        private Transform _orbitRing;
        private Transform _bladeVis;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public static SpiritConstructAgent SpawnConstruct(Vector3 pos, bool turret, float dmg, float duration, Color col)
        {
            var root = new GameObject(turret ? "Zaowu_SpiritTurret" : "Zaowu_SpiritClone");
            root.transform.position = pos;

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var coreMat = new Material(lit) { color = col };
            coreMat.EnableKeyword("_EMISSION");
            coreMat.SetColor("_EmissionColor", col * 1.9f);
            var ringMat = new Material(unlit) { color = col * 2.5f };

            // Geometric sculpted floating spirit construct silhouette (distinct from humans!)
            var body = GameObject.CreatePrimitive(turret ? PrimitiveType.Cylinder : PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, turret ? 1.55f : 1.15f, 0f);
            body.transform.localScale = turret ? new Vector3(0.65f, 1.45f, 0.65f) : new Vector3(0.46f, 0.72f, 0.46f);
            body.GetComponent<Renderer>().material = coreMat;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, turret ? 3.25f : 2.08f, 0f);
            head.transform.localScale = Vector3.one * (turret ? 0.85f : 0.48f);
            head.GetComponent<Renderer>().material = ringMat;

            // Orbiting golden construct halo ring
            var ringGo = new GameObject("ConstructRing");
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, turret ? 2.4f : 1.35f, 0f);
            var lr = ringGo.AddComponent<LineRenderer>();
            lr.loop = true; lr.useWorldSpace = false; lr.positionCount = 24;
            lr.startWidth = 0.08f; lr.endWidth = 0.08f;
            float rRad = turret ? 1.45f : 0.85f;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * rRad, 0f, Mathf.Sin(a) * rRad));
            }
            lr.material = ringMat;

            // Construct spirit blade beside body
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(blade.GetComponent<Collider>());
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = new Vector3(0.58f, 1.25f, 0.35f);
            blade.transform.localRotation = Quaternion.Euler(22f, 0f, -15f);
            blade.transform.localScale = new Vector3(0.10f, 0.14f, turret ? 1.65f : 1.35f);
            blade.GetComponent<Renderer>().material = ringMat;

            var agent = root.AddComponent<SpiritConstructAgent>();
            agent.isTurret = turret;
            agent.attackDamage = dmg;
            agent.lifetime = duration;
            agent.constructColor = col;
            agent._orbitRing = ringGo.transform;
            agent._bladeVis = blade.transform;

            CombatVFXSystem.Instance?.SpawnShockwaveRing(pos + Vector3.up * 0.25f, 4.2f, col, 0.35f);
            return agent;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            lifetime -= dt;
            if (lifetime <= 0f)
            {
                CombatVFXSystem.Instance?.SpawnHitSparks(transform.position + Vector3.up * 1.2f, constructColor, 14);
                Destroy(gameObject);
                return;
            }

            if (_orbitRing != null) _orbitRing.Rotate(0f, 150f * dt, 35f * dt);
            if (_bladeVis != null) _bladeVis.localPosition = new Vector3(0.58f, 1.25f + Mathf.Sin(Time.time * 5.2f) * 0.12f, 0.35f);

            _attackCd -= dt;
            var player = AAACombatController.Instance;
            AAAEnemyAgent target = FindNearestHostile(isTurret ? 26f : 24f);

            if (target != null)
            {
                Vector3 toT = target.transform.position - transform.position;
                toT.y = 0f;
                float dist = toT.magnitude;
                if (dist > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toT.normalized), dt * 12f);

                if (isTurret)
                {
                    if (_attackCd <= 0f)
                    {
                        _attackCd = 0.85f;
                        FireEnergyBeam(target);
                    }
                }
                else
                {
                    if (dist > 2.6f)
                    {
                        Vector3 next = transform.position + toT.normalized * (moveSpeed * dt);
                        transform.position = AAAEnemyAgent.SnapToTerrain(next);
                    }
                    else if (_attackCd <= 0f)
                    {
                        _attackCd = 0.72f;
                        float dealt = target.TakeDamage(attackDamage, "player", toT.normalized);
                        CombatVFXSystem.Instance?.SpawnSlashArc(transform.position + Vector3.up * 1.25f, transform.rotation, Random.Range(-35f, 35f), 0.95f, constructColor, 0.22f);
                        CombatVFXSystem.Instance?.SpawnHitSparks(target.transform.position + Vector3.up * 1.1f, constructColor, 12);
                        if (dealt > 0f) AAACanvasHUD.Instance?.SpawnDamageNumber(target.transform.position + Vector3.up * 2.1f, Mathf.RoundToInt(dealt), false);
                        AAAAudioEngine.Instance?.PlaySlash(1);
                    }
                }
            }
            else if (!isTurret && player != null)
            {
                Vector3 followPos = player.transform.position - player.transform.forward * 2.2f + player.transform.right * 1.6f;
                Vector3 toP = followPos - transform.position;
                toP.y = 0f;
                if (toP.magnitude > 2.4f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP.normalized), dt * 9f);
                    transform.position = AAAEnemyAgent.SnapToTerrain(transform.position + toP.normalized * (moveSpeed * 0.88f * dt));
                }
            }
        }

        private void FireEnergyBeam(AAAEnemyAgent target)
        {
            Vector3 start = transform.position + Vector3.up * 2.8f;
            Vector3 end = target.transform.position + Vector3.up * 1.2f;
            CombatVFXSystem.Instance?.SpawnSpiritBeam(start, end, constructColor, 0.24f);
            float dealt = target.TakeDamage(attackDamage * 1.25f, "player", (end - start).normalized);
            CombatVFXSystem.Instance?.SpawnHitSparks(end, constructColor, 16);
            if (dealt > 0f) AAACanvasHUD.Instance?.SpawnDamageNumber(end + Vector3.up * 0.9f, Mathf.RoundToInt(dealt), true);
            AAAAudioEngine.Instance?.PlaySkill();
        }

        private AAAEnemyAgent FindNearestHostile(float maxDist)
        {
            AAAEnemyAgent best = null;
            float bestD = maxDist;
            var list = AAAEnemyAgent.AllAgents;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || e.isDead || e.isDowned || e.faction == "player" || e.IsCharmed) continue;
                float d = Vector3.Distance(transform.position, e.transform.position);
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }
    }
}
