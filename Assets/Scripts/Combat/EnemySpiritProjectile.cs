using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Parryable Elemental Spirit Orb fired by RangedCasters & World Bosses:
    /// Players can time [R] (Spirit Parry) within 2.4m to deflect it straight back at the caster for 2.2x damage + massive Poise break!
    /// </summary>
    public class EnemySpiritProjectile : MonoBehaviour
    {
        public AAAEnemyAgent Owner { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float Damage { get; private set; }
        public ElementAuraId Aura { get; private set; }
        public Color OrbColor { get; private set; }
        public bool IsParryable { get; private set; } = true;
        public bool IsDeflected { get; private set; }

        private float _life;
        private MeshRenderer _meshRend;
        private TrailRenderer _trail;
        private Material _mat;
        private bool _deflectConsumedDamage;

        public static EnemySpiritProjectile Spawn(AAAEnemyAgent owner, Vector3 origin, Vector3 targetPos, float speed, float damage, ElementAuraId aura, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "EnemySpiritProjectile";
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.44f;

            var proj = go.AddComponent<EnemySpiritProjectile>();
            proj.Initialize(owner, targetPos, speed, damage, aura, color);
            return proj;
        }

        public void Initialize(AAAEnemyAgent owner, Vector3 targetPos, float speed, float damage, ElementAuraId aura, Color color)
        {
            Owner = owner;
            Damage = damage;
            Aura = aura;
            OrbColor = color;
            IsParryable = true;
            IsDeflected = false;
            _life = 4.5f;

            Vector3 dir = (targetPos - transform.position);
            dir.y = Mathf.Clamp(dir.y, -2.5f, 3.0f);
            if (dir.sqrMagnitude < 0.01f) dir = owner != null ? owner.transform.forward : Vector3.forward;
            Velocity = dir.normalized * speed;

            _meshRend = GetComponent<MeshRenderer>();
            if (_meshRend != null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                _mat = new Material(unlit) { color = color * 2.5f };
                _meshRend.material = _mat;
                _meshRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.24f;
            _trail.startWidth = 0.34f;
            _trail.endWidth = 0.04f;
            _trail.material = _mat;
            _trail.startColor = color;
            _trail.endColor = new Color(color.r, color.g, color.b, 0f);
        }

        public bool DeflectBack(Vector3 reflectorPos, AAACombatController player)
        {
            if (IsDeflected || !IsParryable) return false;
            IsDeflected = true;
            IsParryable = false;
            _life = 3.2f;

            Vector3 aimPoint = Owner != null && !Owner.isDead
                ? Owner.transform.position + Vector3.up * 1.25f
                : reflectorPos + (player != null ? player.transform.forward * 14f : Vector3.forward * 14f);

            float newSpeed = Mathf.Max(22f, Velocity.magnitude * 1.85f);
            Vector3 backDir = (aimPoint - transform.position).normalized;
            Velocity = backDir * newSpeed;
            Damage *= 2.2f;
            transform.localScale = Vector3.one * 0.58f;

            Color parryCol = new Color(0.45f, 1.0f, 0.92f);
            if (_mat != null) _mat.color = parryCol * 3.0f;
            if (_trail != null)
            {
                _trail.startColor = parryCol;
                _trail.startWidth = 0.48f;
            }
            CombatVFXSystem.Instance?.SpawnParrySparkBurst(transform.position, parryCol);
            return true;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (IsDeflected && Owner != null && !Owner.isDead)
            {
                Vector3 toOwner = (Owner.transform.position + Vector3.up * 1.2f) - transform.position;
                float spd = Velocity.magnitude;
                Velocity = Vector3.Slerp(Velocity.normalized, toOwner.normalized, Time.deltaTime * 12f).normalized * spd;
            }

            transform.position += Velocity * Time.deltaTime;

            if (!IsDeflected)
            {
                var player = AAACombatController.Instance;
                if (player != null && player.hasEnteredWorld && !player.isDowned)
                {
                    Vector3 pCenter = player.transform.position + Vector3.up * 1.0f;
                    float distSqr = (transform.position - pCenter).sqrMagnitude;

                    if (player.IsParryActive && distSqr <= 5.76f) // 2.4m deflect window
                    {
                        if (player.OnParryProjectile(this)) return;
                    }

                    if (player.IsDodging && distSqr <= 2.56f) // Perfect dodge cleanly through incoming orb!
                    {
                        player.TriggerPerfectDodge(Owner);
                        CombatVFXSystem.Instance?.SpawnPerfectDodgeAfterimage(player.transform.position, player.transform.forward);
                        Destroy(gameObject);
                        return;
                    }

                    if (distSqr <= 0.95f)
                    {
                        player.TakeDamage(Damage, Owner != null ? Owner.agentName : "灵力弹丸");
                        CombatVFXSystem.Instance?.SpawnHitSparks(transform.position, OrbColor);
                        Destroy(gameObject);
                    }
                }
            }
            else if (!_deflectConsumedDamage)
            {
                if (Owner != null && !Owner.isDead)
                {
                    Vector3 eCenter = Owner.transform.position + Vector3.up * 1.2f;
                    if ((transform.position - eCenter).sqrMagnitude <= 2.25f)
                    {
                        _deflectConsumedDamage = true;
                        float raw = Damage;
                        float dealt = Owner.TakeDamage(raw, "player", Velocity.normalized * 6.5f);
                        int shown = Mathf.RoundToInt(Mathf.Max(raw, dealt));
                        Owner.ApplyPoiseDamage(55f, transform.position);
                        AAACanvasHUD.Instance?.SpawnDamageNumber(Owner.transform.position + Vector3.up * 2.2f, shown, true, "弹反返伤 ", new Color(0.45f, 1.0f, 0.92f));
                        CombatVFXSystem.Instance?.SpawnShockwaveRing(eCenter, 4.2f, new Color(0.45f, 1.0f, 0.92f), 0.35f);
                        Destroy(gameObject);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
