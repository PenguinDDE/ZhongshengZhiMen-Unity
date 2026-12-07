using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public enum ArrowType
    {
        Normal = 0,
        Fire = 1,
        Ice = 2,
        Shock = 3,
        Water = 4,
        Bomb = 5
    }

    /// <summary>
    /// Full BOTW-Style Archery System:
    /// - [Z] toggles Bow Stance; in Bow Stance hold RMB to Aim, hold LMB to Draw, release LMB to loose!
    /// - [U] or MouseWheel while aiming switches 6 Elemental Arrows (Normal / Fire / Ice / Shock / Water / Bomb).
    /// - BOTW Air Bullet-Time: aiming while airborne/gliding slows Time.timeScale to 0.25x & drains stamina.
    /// - Parabolic gravity flight, raycast sweep anti-tunneling, 2.0x Headshot crit, and full BOTWChemistryEngine reactions!
    /// </summary>
    public class BOTWArcherySystem : MonoBehaviour
    {
        public bool isBowMode = false;
        public bool isAiming = false;
        public bool isDrawing = false;
        public bool touchAimHeld = false;
        public bool isAirBulletTime = false;
        public float drawCharge = 0f;
        public ArrowType currentArrow = ArrowType.Normal;
        public int[] arrowCounts = { 999, 25, 25, 25, 20, 15 };

        private AAACombatController _player;
        private Camera _cam;
        private float _fireCooldown = 0f;
        private GUIStyle _pillStyle;
        private Texture2D _whiteTex;
        private GameObject _bowVisualRoot;

        public static readonly string[] ArrowNames = { "普通灵箭", "火焰箭", "寒冰箭", "雷电箭", "水流箭", "爆裂箭" };
        public static readonly Color[] ArrowColors =
        {
            new Color(0.92f, 0.96f, 0.98f, 1f),
            new Color(1.00f, 0.45f, 0.14f, 1f),
            new Color(0.45f, 0.88f, 1.00f, 1f),
            new Color(0.32f, 0.95f, 0.92f, 1f),
            new Color(0.20f, 0.72f, 1.00f, 1f),
            new Color(1.00f, 0.65f, 0.15f, 1f)
        };

        private void Awake()
        {
            _player = GetComponent<AAACombatController>();
        }

        private void OnDisable() => ExitBulletTime();
        private void OnDestroy() => ExitBulletTime();

        public void ToggleBowMode()
        {
            isBowMode = !isBowMode;
            touchAimHeld = false;
            isAiming = false;
            isDrawing = false;
            drawCharge = 0f;
            SyncBowVisual();
            AAACanvasHUD.Instance?.PushNotification(isBowMode
                ? $"切换弓箭架势 · 当前: {ArrowNames[(int)currentArrow]} ([U/滚轮]切箭 / 右键瞄准 / 左键蓄力)"
                : "收弓切回灵剑架势");
        }

        public void BeginTouchAim()
        {
            if (_player == null) _player = GetComponent<AAACombatController>();
            isBowMode = true;
            touchAimHeld = true;
            isDrawing = true;
            drawCharge = Mathf.Max(drawCharge, 0.08f);
            SyncBowVisual();
        }

        public void ReleaseTouchAim()
        {
            if (!touchAimHeld) return;
            touchAimHeld = false;
            isDrawing = false;
            isAiming = false;
            FireArrow(Mathf.Max(0.25f, drawCharge));
            drawCharge = 0f;
        }

        private void SyncBowVisual()
        {
            if (_bowVisualRoot == null && isBowMode && Application.isPlaying)
            {
                _bowVisualRoot = new GameObject("BOTW_PlayerBowProp");
                _bowVisualRoot.transform.SetParent(transform, false);
                _bowVisualRoot.transform.localPosition = new Vector3(-0.34f, 1.18f, 0.28f);
                _bowVisualRoot.transform.localRotation = Quaternion.Euler(12f, -15f, 18f);

                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                Material woodMat = lit != null ? new Material(lit) { color = new Color(0.42f, 0.26f, 0.14f, 1f) } : null;
                Material stringMat = lit != null ? new Material(lit) { color = new Color(0.85f, 0.88f, 0.92f, 1f) } : null;

                var upperLimb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(upperLimb.GetComponent<Collider>());
                upperLimb.transform.SetParent(_bowVisualRoot.transform, false);
                upperLimb.transform.localPosition = new Vector3(0f, 0.26f, -0.06f);
                upperLimb.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
                upperLimb.transform.localScale = new Vector3(0.045f, 0.56f, 0.055f);

                var lowerLimb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(lowerLimb.GetComponent<Collider>());
                lowerLimb.transform.SetParent(_bowVisualRoot.transform, false);
                lowerLimb.transform.localPosition = new Vector3(0f, -0.26f, -0.06f);
                lowerLimb.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
                lowerLimb.transform.localScale = new Vector3(0.045f, 0.56f, 0.055f);

                var bowString = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(bowString.GetComponent<Collider>());
                bowString.transform.SetParent(_bowVisualRoot.transform, false);
                bowString.transform.localPosition = new Vector3(0f, 0f, -0.18f);
                bowString.transform.localScale = new Vector3(0.012f, 0.48f, 0.012f);

                if (woodMat != null)
                {
                    upperLimb.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                    lowerLimb.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                }
                if (stringMat != null)
                    bowString.GetComponent<MeshRenderer>().sharedMaterial = stringMat;
            }
            if (_bowVisualRoot != null)
                _bowVisualRoot.SetActive(isBowMode);
        }

        public void SetArrowType(ArrowType type)
        {
            currentArrow = type;
            AAACanvasHUD.Instance?.PushNotification($"箭矢切换：{ArrowNames[(int)type]} ({arrowCounts[(int)type]})");
        }

        public void CycleArrowType(int step = 1)
        {
            int n = ArrowNames.Length;
            int idx = (((int)currentArrow + step) % n + n) % n;
            SetArrowType((ArrowType)idx);
        }

        public void AddArrows(ArrowType type, int amount)
        {
            int idx = (int)type;
            if (idx >= 0 && idx < arrowCounts.Length)
                arrowCounts[idx] = Mathf.Min(999, arrowCounts[idx] + Mathf.Max(0, amount));
        }

        private void Update()
        {
            if (_player == null) _player = GetComponent<AAACombatController>();
            if (_player == null || !_player.hasEnteredWorld || _player.isDowned)
            {
                isAiming = false;
                isDrawing = false;
                ExitBulletTime();
                return;
            }
            if (AAACanvasHUD.Instance != null && AAACanvasHUD.Instance.IsAnyModalOpen)
            {
                isAiming = false;
                isDrawing = false;
                ExitBulletTime();
                return;
            }

            if (_cam == null) _cam = Camera.main;
            float udt = Time.unscaledDeltaTime;
            _fireCooldown = Mathf.Max(0f, _fireCooldown - udt);

            if ((Input.GetKeyDown(KeyCode.Z) && !_player.isDevFlying) || Input.GetKeyDown(KeyCode.K))
            {
                ToggleBowMode();
            }

            if (Input.GetKeyDown(KeyCode.U))
            {
                CycleArrowType(1);
            }

            if (isBowMode)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (isAiming && Mathf.Abs(scroll) > 0.01f)
                    CycleArrowType(scroll > 0f ? 1 : -1);

                bool wantAim = (Input.GetMouseButton(1) || touchAimHeld) && !_player.isSwimming && !_player.isClimbing;
                isAiming = wantAim;

                if (isAiming && _fireCooldown <= 0f)
                {
                    if (touchAimHeld)
                    {
                        isDrawing = true;
                        drawCharge = Mathf.Min(1f, Mathf.Max(0.08f, drawCharge) + udt / 0.65f);
                    }
                    else
                    {
                        if (Input.GetMouseButtonDown(0))
                        {
                            isDrawing = true;
                            drawCharge = 0.05f;
                        }
                        if (isDrawing && Input.GetMouseButton(0))
                        {
                            drawCharge = Mathf.Min(1f, drawCharge + udt / 0.65f);
                        }
                        if (isDrawing && Input.GetMouseButtonUp(0))
                        {
                            isDrawing = false;
                            FireArrow(drawCharge);
                            drawCharge = 0f;
                        }
                    }
                }
                else
                {
                    isDrawing = false;
                    drawCharge = 0f;
                }
            }
            else
            {
                touchAimHeld = false;
                isAiming = false;
                isDrawing = false;
                drawCharge = 0f;
            }
            SyncBowVisual();

            // BOTW Air Bullet-Time while aiming mid-air!
            bool canBulletTime = isAiming && !_player.IsGrounded && !_player.isSwimming && !_player.isClimbing
                              && !_player.isDevFlying && _player.stamina > 4f;
            if (canBulletTime)
            {
                isAirBulletTime = true;
                Time.timeScale = 0.25f;
                Time.fixedDeltaTime = 0.02f * 0.25f;
                _player.stamina = Mathf.Max(0f, _player.stamina - 16f * udt);
                if (_player.stamina <= 1f) ExitBulletTime();
            }
            else if (isAirBulletTime)
            {
                ExitBulletTime();
            }
        }

        public void ExitBulletTime()
        {
            if (isAirBulletTime)
            {
                isAirBulletTime = false;
                if (Time.timeScale < 0.99f)
                {
                    Time.timeScale = 1f;
                    Time.fixedDeltaTime = 0.02f;
                }
            }
        }

        public BOTWArrowProjectile FireArrow(float charge, Vector3? overrideOrigin = null, Vector3? overrideDir = null)
        {
            int idx = (int)currentArrow;
            ArrowType firedType = currentArrow;
            if (firedType != ArrowType.Normal)
            {
                if (arrowCounts[idx] <= 0)
                {
                    firedType = ArrowType.Normal;
                    AAACanvasHUD.Instance?.PushNotification("特殊箭矢已耗尽，自动改用普通灵箭！");
                }
                else
                {
                    arrowCounts[idx]--;
                }
            }

            _fireCooldown = 0.24f;
            if (_cam == null) _cam = Camera.main;

            Vector3 origin = overrideOrigin ?? (transform.position + Vector3.up * 1.48f + transform.forward * 0.55f);
            Vector3 dir;
            if (overrideDir.HasValue)
            {
                dir = overrideDir.Value.normalized;
            }
            else if (_cam != null)
            {
                Ray aimRay = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                Vector3 targetPt = aimRay.GetPoint(65f);
                if (Physics.Raycast(aimRay, out RaycastHit hit, 85f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider != null && !hit.collider.transform.IsChildOf(transform))
                        targetPt = hit.point;
                }
                dir = (targetPt - origin).normalized;
            }
            else
            {
                dir = transform.forward;
            }

            float speed = Mathf.Lerp(32f, 74f, Mathf.Clamp01(charge));
            float baseDmg = 32f + (_player != null && _player.Save != null ? GameCatalog.GetDerivedAttack(_player.Save) * 1.15f : 22f);
            float dmg = baseDmg * Mathf.Lerp(0.65f, 1.55f, Mathf.Clamp01(charge));

            var go = new GameObject($"BOTW_Arrow_{firedType}");
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(dir);

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(shaft.GetComponent<Collider>());
            shaft.transform.SetParent(go.transform, false);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shaft.transform.localScale = new Vector3(0.035f, 0.42f, 0.035f);

            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(tip.GetComponent<Collider>());
            tip.transform.SetParent(go.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.44f);
            tip.transform.localScale = Vector3.one * (firedType == ArrowType.Normal ? 0.08f : 0.14f);

            Color col = ArrowColors[(int)firedType];
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh != null)
            {
                var mat = new Material(sh) { color = col * (firedType == ArrowType.Normal ? 1.2f : 2.4f) };
                shaft.GetComponent<MeshRenderer>().sharedMaterial = mat;
                tip.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.22f;
            tr.startWidth = 0.06f;
            tr.endWidth = 0.005f;
            if (sh != null) tr.material = new Material(sh) { color = col * 1.6f };

            var proj = go.AddComponent<BOTWArrowProjectile>();
            proj.Init(_player != null ? _player.gameObject : gameObject, firedType, dir * speed, dmg);
            AAAAudioEngine.Instance?.PlaySlash(1);
            return proj;
        }

        public static BOTWElement ArrowToElement(ArrowType t)
        {
            switch (t)
            {
                case ArrowType.Fire:  return BOTWElement.Fire;
                case ArrowType.Ice:   return BOTWElement.Ice;
                case ArrowType.Shock: return BOTWElement.Shock;
                case ArrowType.Water: return BOTWElement.Water;
                case ArrowType.Bomb:  return BOTWElement.Bomb;
                default:              return BOTWElement.None;
            }
        }

        // Legacy OnGUI reticle removed — archery reticle & quiver now render natively via AAACanvasHUD!
    }

    public class BOTWArrowProjectile : MonoBehaviour
    {
        public ArrowType arrowType;
        public Vector3 velocity;
        public float damage;
        public bool stuck;
        private GameObject _owner;
        private float _life = 8f;
        private const float Gravity = 13.5f;

        public void Init(GameObject owner, ArrowType type, Vector3 vel, float dmg)
        {
            _owner = owner;
            arrowType = type;
            velocity = vel;
            damage = dmg;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f) { Destroy(gameObject); return; }
            if (stuck) return;

            float dt = Time.deltaTime;
            Vector3 nextVel = velocity + Vector3.down * (Gravity * dt);
            Vector3 step = (velocity + nextVel) * (0.5f * dt);
            float dist = step.magnitude;
            if (dist > 0.001f)
            {
                if (Physics.Raycast(transform.position, step / dist, out RaycastHit hit, dist + 0.15f, ~0, QueryTriggerInteraction.Collide))
                {
                    if (hit.collider != null && (_owner == null || !hit.collider.transform.IsChildOf(_owner.transform)))
                    {
                        OnImpact(hit.collider, hit.point);
                        return;
                    }
                }
                transform.position += step;
                if (nextVel.sqrMagnitude > 0.1f)
                    transform.rotation = Quaternion.LookRotation(nextVel);
            }
            velocity = nextVel;

            if (transform.position.y <= GameCatalog.WaterLevel + 0.05f && arrowType != ArrowType.Normal)
            {
                OnImpact(null, new Vector3(transform.position.x, GameCatalog.WaterLevel, transform.position.z));
            }
        }

        public void OnImpact(Collider col, Vector3 hitPoint)
        {
            stuck = true;
            _life = 4.5f;
            transform.position = hitPoint;
            if (col != null && col.transform != null)
                transform.SetParent(col.transform, true);

            var targetPuzzle = col != null ? col.GetComponentInParent<BOTWArcheryPuzzleTarget>() : null;
            if (targetPuzzle != null)
            {
                targetPuzzle.OnArrowHit(BOTWArcherySystem.ArrowToElement(arrowType));
            }

            var collectible = col != null ? col.GetComponentInParent<CollectibleItemNode>() : null;
            if (collectible != null)
            {
                collectible.TryHarvestFromProjectile();
            }

            var barrel = col != null ? col.GetComponentInParent<ExplosiveBarrel>() : null;
            if (barrel != null)
            {
                barrel.Ignite(0.06f);
            }

            var brazier = col != null ? col.GetComponentInParent<SpiritBrazier>() : null;
            if (brazier != null && arrowType == ArrowType.Fire && !brazier.isIgnited)
            {
                brazier.SetIgnited(true);
            }

            var enemy = col != null ? col.GetComponentInParent<AAAEnemyAgent>() : null;
            if (enemy != null && !enemy.isDead && !enemy.isDowned && enemy.faction != "player")
            {
                float headThreshold = col != null ? (col.bounds.max.y - col.bounds.size.y * 0.22f) : (enemy.transform.position.y + 1.32f);
                bool isHeadshot = hitPoint.y >= headThreshold;
                float dealt = enemy.TakeDamage(isHeadshot ? damage * 2.0f : damage, "player", velocity.normalized);
                if (dealt > 0f)
                {
                    AAACanvasHUD.Instance?.SpawnDamageNumber(
                        enemy.transform.position + Vector3.up * 2.2f,
                        Mathf.RoundToInt(dealt),
                        isHeadshot,
                        isHeadshot ? "精准爆头! " : "",
                        isHeadshot ? new Color(1.0f, 0.85f, 0.25f) : Color.white);
                    AAAAudioEngine.Instance?.PlayHit(isHeadshot);
                }
            }

            BOTWElement elem = BOTWArcherySystem.ArrowToElement(arrowType);
            if (elem != BOTWElement.None)
            {
                BOTWChemistryEngine.EnsureInstance()?.TriggerElementAt(hitPoint, elem, 4.4f, damage * 0.75f, _owner, velocity.normalized);
            }
        }
    }
}
