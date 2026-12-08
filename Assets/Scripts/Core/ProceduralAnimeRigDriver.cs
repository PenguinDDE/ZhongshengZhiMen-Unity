using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Hybrid AAA Humanoid Animation Driver:
    /// 1. ON LAND (Idle / Walk / Jog / Sprint / Jump / Sword Slash): Uses 100% REAL Mixamo Motion-Capture
    ///    Humanoid AnimationClips retargeted onto VRoid J_Bip_* skeletons via Unity Mecanim Avatar! (ZERO procedural jank!)
    /// 2. IN WATER / GLIDING / DOWNED: Smoothly takes over with restrained, silky-smooth anatomical poses
    ///    (gentle freestyle stroke, spread-wing glide, downed collapse) and hands cleanly back to Mecanim on shore!
    /// 3. QUADRUPED BEASTS (Wolves/Foxes): Plays embedded Survey/Walk/Run/Attack legacy clips.
    /// 4. PERFORMANCE CULLING: Completely pauses Animator & LateUpdate when culled beyond distance!
    /// </summary>
    public class ProceduralAnimeRigDriver : MonoBehaviour
    {
        private struct BoneSlot
        {
            public Transform bone;
            public Quaternion baseLocalRot;
            public Vector3 baseLocalPos;
            public Vector3 axisRight;
            public Vector3 axisUp;
            public Vector3 axisFwd;

            public bool Valid => bone != null;

            public static BoneSlot Bind(Transform bone, Transform charRoot)
            {
                var s = new BoneSlot { bone = bone };
                if (bone == null || bone.parent == null || charRoot == null) return s;
                s.baseLocalRot = bone.localRotation;
                s.baseLocalPos = bone.localPosition;
                s.axisRight = bone.parent.InverseTransformDirection(charRoot.right).normalized;
                s.axisUp = bone.parent.InverseTransformDirection(charRoot.up).normalized;
                s.axisFwd = bone.parent.InverseTransformDirection(charRoot.forward).normalized;
                return s;
            }

            public Quaternion TargetRot(float pitchRightDeg, float yawUpDeg = 0f, float rollFwdDeg = 0f)
            {
                Quaternion q = baseLocalRot;
                if (Mathf.Abs(rollFwdDeg) > 0.01f) q = Quaternion.AngleAxis(rollFwdDeg, axisFwd) * q;
                if (Mathf.Abs(yawUpDeg) > 0.01f) q = Quaternion.AngleAxis(yawUpDeg, axisUp) * q;
                if (Mathf.Abs(pitchRightDeg) > 0.01f) q = Quaternion.AngleAxis(pitchRightDeg, axisRight) * q;
                return q;
            }

            public void SlerpTo(float pitchRightDeg, float yawUpDeg, float rollFwdDeg, float t)
            {
                if (bone == null) return;
                bone.localRotation = Quaternion.Slerp(bone.localRotation, TargetRot(pitchRightDeg, yawUpDeg, rollFwdDeg), t);
            }
        }

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveAnimSpeedHash = Animator.StringToHash("MoveAnimSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

        private Animator _mocapAnimator;
        private Animator _genericAnimator;
        private bool _hasValidMocap;
        private Animation _legacyAnim;
        private string _idleClip, _runClip, _attackClip, _deathClip, _currentClip;
        private bool _isQuadruped;

        private BoneSlot _hips, _spine, _chest, _head;
        private BoneSlot _lUpperArm, _rUpperArm, _lLowerArm, _rLowerArm;
        private Transform _lHand, _rHand;
        private BoneSlot _lUpperLeg, _rUpperLeg, _lLowerLeg, _rLowerLeg;
        private BoneSlot _lFoot, _rFoot;
        private bool _hasProceduralBones;

        private Vector3 _lastPos;
        private float _smoothSpeed;
        private float _swimPhase;
        private float _climbPhase;
        private float _attackTimer;
        private bool _wasGrounded = true;
        private bool _wasOverridingAnimator;
        private GameObject _gliderAura;

        public bool HasValidMocap => _hasValidMocap;
        public Animator MocapAnimator => _mocapAnimator;

        /// <summary>
        /// Fallback T-Pose fixer when a model has no Humanoid Mocap Animator.
        /// </summary>
        public static Transform ApplyNaturalHeroStance(GameObject root, bool readyWeaponPose = false)
        {
            if (root == null) return null;
            Transform lArm = null, rArm = null, lFore = null, rFore = null, lHand = null, rHand = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (lArm == null && (n.Contains("l_upperarm") || n.EndsWith("leftarm"))) lArm = t;
                else if (rArm == null && (n.Contains("r_upperarm") || n.EndsWith("rightarm"))) rArm = t;
                else if (lFore == null && (n.Contains("l_lowerarm") || n.EndsWith("leftforearm"))) lFore = t;
                else if (rFore == null && (n.Contains("r_lowerarm") || n.EndsWith("rightforearm"))) rFore = t;
                else if (lHand == null && (n.Contains("l_hand") || n.EndsWith("lefthand"))) lHand = t;
                else if (rHand == null && (n.Contains("r_hand") || n.EndsWith("righthand"))) rHand = t;
            }

            Vector3 fwd = -root.transform.forward;
            Vector3 right = -root.transform.right;
            Vector3 up = root.transform.up;

            if (lArm != null && lFore != null)
            {
                Vector3 cur = (lFore.position - lArm.position).normalized;
                Vector3 dst = (-up * 0.90f - right * 0.34f + fwd * 0.12f).normalized;
                if (cur.sqrMagnitude > 0.01f) lArm.rotation = Quaternion.FromToRotation(cur, dst) * lArm.rotation;
                if (lHand != null)
                {
                    Vector3 curF = (lHand.position - lFore.position).normalized;
                    Vector3 dstF = (-up * 0.88f - right * 0.16f + fwd * 0.28f).normalized;
                    if (curF.sqrMagnitude > 0.01f) lFore.rotation = Quaternion.FromToRotation(curF, dstF) * lFore.rotation;
                }
            }
            if (rArm != null && rFore != null)
            {
                Vector3 cur = (rFore.position - rArm.position).normalized;
                Vector3 dst = readyWeaponPose
                    ? (-up * 0.84f + right * 0.38f + fwd * 0.22f).normalized
                    : (-up * 0.90f + right * 0.34f + fwd * 0.12f).normalized;
                if (cur.sqrMagnitude > 0.01f) rArm.rotation = Quaternion.FromToRotation(cur, dst) * rArm.rotation;
                if (rHand != null)
                {
                    Vector3 curF = (rHand.position - rFore.position).normalized;
                    Vector3 dstF = readyWeaponPose
                        ? (-up * 0.70f + right * 0.20f + fwd * 0.60f).normalized
                        : (-up * 0.88f + right * 0.16f + fwd * 0.28f).normalized;
                    if (curF.sqrMagnitude > 0.01f) rFore.rotation = Quaternion.FromToRotation(curF, dstF) * rFore.rotation;
                }
            }
            return rHand;
        }

        public static void ApplySwimmingPose(GameObject holderRoot)
        {
            if (holderRoot == null) return;
            var driver = holderRoot.GetComponent<ProceduralAnimeRigDriver>();
            bool addedTemp = false;
            if (driver == null)
            {
                driver = holderRoot.AddComponent<ProceduralAnimeRigDriver>();
                addedTemp = true;
            }
            driver.RebindSkeleton(holderRoot.transform);
            if (driver._mocapAnimator != null) driver._mocapAnimator.enabled = false;
            driver.ApplyGentleSwimmingPose(1.15f, 1.0f, 1.0f);
            if (addedTemp)
            {
                if (Application.isPlaying) Destroy(driver);
                else DestroyImmediate(driver);
            }
        }

        public static void ApplyClimbingPose(GameObject holderRoot, float phase = 0.85f)
        {
            if (holderRoot == null) return;
            var driver = holderRoot.GetComponent<ProceduralAnimeRigDriver>();
            bool addedTemp = false;
            if (driver == null)
            {
                driver = holderRoot.AddComponent<ProceduralAnimeRigDriver>();
                addedTemp = true;
            }
            driver.RebindSkeleton(holderRoot.transform);
            if (driver._mocapAnimator != null) driver._mocapAnimator.enabled = false;
            driver.ApplyGentleClimbingPose(phase, 1.0f, 1.0f);
            if (addedTemp)
            {
                if (Application.isPlaying) Destroy(driver);
                else DestroyImmediate(driver);
            }
        }

        private void Start()
        {
            _lastPos = transform.position;
            RebindSkeleton();
        }

        public void SetCulled(bool culled)
        {
            if (_mocapAnimator != null) _mocapAnimator.enabled = !culled && !_wasOverridingAnimator;
            if (_genericAnimator != null) _genericAnimator.enabled = !culled;
            if (_legacyAnim != null) _legacyAnim.enabled = !culled;
            enabled = !culled;
        }

        public void RebindSkeleton(Transform specificRoot = null)
        {
            _hasValidMocap = false;
            _hasProceduralBones = false;
            _isQuadruped = false;
            _mocapAnimator = null;
            _genericAnimator = null;
            _idleClip = _runClip = _attackClip = _deathClip = _currentClip = null;
            _hips = _spine = _chest = _head = default;
            _lUpperArm = _rUpperArm = _lLowerArm = _rLowerArm = default;
            _lHand = _rHand = null;
            _lUpperLeg = _rUpperLeg = _lLowerLeg = _rLowerLeg = default;
            _lFoot = _rFoot = default;

            Transform searchRoot = specificRoot != null ? specificRoot : transform;

            // 1. Check for Quadruped Legacy Animation (if present)
            _legacyAnim = searchRoot.GetComponentInChildren<Animation>();
            if (_legacyAnim != null)
            {
                foreach (AnimationState s in _legacyAnim)
                {
                    string n = s.name.ToLowerInvariant();
                    if (_idleClip == null && (n.Contains("idle") || n.Contains("survey"))) _idleClip = s.name;
                    else if (_runClip == null && (n.Contains("run") || n.Contains("walk"))) _runClip = s.name;
                    else if (_attackClip == null && (n.Contains("attack") || n.Contains("slash"))) _attackClip = s.name;
                    else if (_deathClip == null && n.Contains("death")) _deathClip = s.name;
                    if (n.Contains("survey")) _isQuadruped = true;
                }
                if (_isQuadruped && _idleClip != null)
                {
                    _legacyAnim.Play(_idleClip);
                    return;
                }
            }

            // 2. Check for real Unity Humanoid Mocap Animator (built by HumanAvatarBuilder!)
            foreach (var anim in searchRoot.GetComponentsInChildren<Animator>(true))
            {
                if (anim.avatar != null && anim.avatar.isValid && anim.avatar.isHuman && anim.runtimeAnimatorController != null)
                {
                    _mocapAnimator = anim;
                    _mocapAnimator.enabled = true;
                    _hasValidMocap = true;
                    break;
                }
            }

            // 2B. Check for Generic Rigged Monster / Guard / Bandit Animator (V34)
            if (!_hasValidMocap)
            {
                foreach (var anim in searchRoot.GetComponentsInChildren<Animator>(true))
                {
                    if (anim != null && anim.runtimeAnimatorController != null && (anim.avatar == null || !anim.avatar.isHuman))
                    {
                        _genericAnimator = anim;
                        _genericAnimator.enabled = true;
                        _genericAnimator.cullingMode = AnimatorCullingMode.CullCompletely;
                        return;
                    }
                }
            }

            // 3. Also bind anatomical BoneSlots for gentle Swimming / Gliding / Downed takeover!
            Transform hips = null, spine = null, chest = null, head = null;
            Transform lUA = null, rUA = null, lLA = null, rLA = null, lHd = null, rHd = null;
            Transform lUL = null, rUL = null, lLL = null, rLL = null;
            Transform lFt = null, rFt = null;

            foreach (Transform t in searchRoot.GetComponentsInChildren<Transform>(false))
            {
                string n = t.name.ToLowerInvariant();
                if (hips == null && (n.Contains("c_hips") || n == "hips" || n.EndsWith(":hips"))) hips = t;
                else if (spine == null && (n.Contains("c_spine") || n == "abdomen" || n == "spine" || n.EndsWith(":spine"))) spine = t;
                else if (chest == null && (n.Contains("c_chest") || n.Contains("c_upperchest") || n == "torso" || n == "chest")) chest = t;
                else if (head == null && (n.Contains("c_head") || n == "head" || n.EndsWith(":head"))) head = t;
                else if (lUA == null && (n.Contains("l_upperarm") || n == "upperarm.l" || n.EndsWith("leftarm"))) lUA = t;
                else if (rUA == null && (n.Contains("r_upperarm") || n == "upperarm.r" || n.EndsWith("rightarm"))) rUA = t;
                else if (lLA == null && (n.Contains("l_lowerarm") || n == "lowerarm.l" || n.EndsWith("leftforearm"))) lLA = t;
                else if (rLA == null && (n.Contains("r_lowerarm") || n == "lowerarm.r" || n.EndsWith("rightforearm"))) rLA = t;
                else if (lHd == null && (n.Contains("l_hand") || n == "hand.l" || n == "wrist.l" || n.EndsWith("lefthand"))) lHd = t;
                else if (rHd == null && (n.Contains("r_hand") || n == "hand.r" || n == "wrist.r" || n.EndsWith("righthand"))) rHd = t;
                else if (lUL == null && (n.Contains("l_upperleg") || n == "upperleg.l" || n.EndsWith("leftupleg"))) lUL = t;
                else if (rUL == null && (n.Contains("r_upperleg") || n == "upperleg.r" || n.EndsWith("rightupleg"))) rUL = t;
                else if (lLL == null && (n.Contains("l_lowerleg") || n == "lowerleg.l" || n.EndsWith("leftleg"))) lLL = t;
                else if (rLL == null && (n.Contains("r_lowerleg") || n == "lowerleg.r" || n.EndsWith("rightleg"))) rLL = t;
                else if (lFt == null && (n.Contains("l_foot") || n == "foot.l" || n.EndsWith("leftfoot"))) lFt = t;
                else if (rFt == null && (n.Contains("r_foot") || n == "foot.r" || n.EndsWith("rightfoot"))) rFt = t;
            }

            if (lUL != null && rUL != null && lUA != null && rUA != null)
            {
                _hips = BoneSlot.Bind(hips, transform);
                _spine = BoneSlot.Bind(spine, transform);
                _chest = BoneSlot.Bind(chest, transform);
                _head = BoneSlot.Bind(head, transform);
                _lUpperArm = BoneSlot.Bind(lUA, transform);
                _rUpperArm = BoneSlot.Bind(rUA, transform);
                _lLowerArm = BoneSlot.Bind(lLA, transform);
                _rLowerArm = BoneSlot.Bind(rLA, transform);
                _lHand = lHd;
                _rHand = rHd;
                _lUpperLeg = BoneSlot.Bind(lUL, transform);
                _rUpperLeg = BoneSlot.Bind(rUL, transform);
                _lLowerLeg = BoneSlot.Bind(lLL, transform);
                _rLowerLeg = BoneSlot.Bind(rLL, transform);
                _lFoot = BoneSlot.Bind(lFt, transform);
                _rFoot = BoneSlot.Bind(rFt, transform);
                _hasProceduralBones = true;
            }

            // If no Animator yet, try auto-building Humanoid Mocap Avatar on the visual child!
            if (!_hasValidMocap && _hasProceduralBones && Application.isPlaying)
            {
                var visChild = transform.Find("Hero_Visual_Root");
                if (visChild == null && transform.childCount > 0) visChild = transform.GetChild(0);
                if (visChild != null)
                {
                    var built = HumanAvatarBuilder.SetupHumanoidMocapAnimator(visChild.gameObject);
                    if (built != null)
                    {
                        _mocapAnimator = built;
                        _hasValidMocap = true;
                    }
                }
            }
        }

        public void TriggerAttack(int comboIndex)
        {
            _attackTimer = 0.36f;
            if (_hasValidMocap && _mocapAnimator != null && _mocapAnimator.enabled)
            {
                _mocapAnimator.ResetTrigger(AttackHash);
                _mocapAnimator.SetTrigger(AttackHash);
            }
            else if (_genericAnimator != null && _genericAnimator.enabled)
            {
                _genericAnimator.ResetTrigger(AttackHash);
                _genericAnimator.SetTrigger(AttackHash);
            }
            else if (_legacyAnim != null && _attackClip != null)
            {
                _currentClip = _attackClip;
                _legacyAnim.CrossFade(_attackClip, 0.08f);
            }
        }

        public void TriggerJump()
        {
            if (_hasValidMocap && _mocapAnimator != null && _mocapAnimator.enabled)
            {
                _mocapAnimator.ResetTrigger(JumpHash);
                _mocapAnimator.SetTrigger(JumpHash);
            }
        }

        public void SetGlidingVisual(bool gliding, Color wingColor)
        {
            if (gliding && _gliderAura == null)
            {
                _gliderAura = new GameObject("SpiritGliderWindStream");
                _gliderAura.transform.SetParent(transform, false);
                _gliderAura.transform.localPosition = new Vector3(0f, 1.25f, -0.15f);
                var ps = _gliderAura.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 0.55f;
                main.startSpeed = 1.6f;
                main.startSize = 0.14f;
                main.startColor = new Color(wingColor.r * 1.4f, wingColor.g * 1.4f, wingColor.b * 1.4f, 0.7f);
                var em = ps.emission;
                em.rateOverTime = 24f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(1.5f, 0.15f, 0.35f);
                var rend = _gliderAura.GetComponent<ParticleSystemRenderer>();
                rend.material = AmbientAtmosphereFX.SoftParticleMaterial(Shader.Find("Universal Render Pipeline/Particles/Unlit"), wingColor * 1.5f);
            }
            if (_gliderAura != null) _gliderAura.SetActive(gliding);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            var player = GetComponent<AAACombatController>();
            var agent = GetComponent<AAAEnemyAgent>();

            Vector3 horiz = transform.position - _lastPos;
            horiz.y = 0f;
            float rawSpeed = horiz.magnitude / dt;
            if (player != null) rawSpeed = Mathf.Max(rawSpeed, player.HorizontalSpeed);
            _lastPos = transform.position;
            _smoothSpeed = Mathf.Lerp(_smoothSpeed, rawSpeed, Mathf.Clamp01(dt * 10f));

            bool isDowned = (player != null && player.isDowned) || (agent != null && agent.isDowned);
            bool isDevFlying = player != null && player.isDevFlying;
            bool isGliding = player != null && player.isGliding;
            bool isSwimming = player != null && player.isSwimming;
            bool isClimbing = player != null && player.isClimbing;
            bool isGrounded = player == null || player.IsGrounded || isSwimming || isClimbing;

            if (_attackTimer > 0f) _attackTimer = Mathf.Max(0f, _attackTimer - dt);

            // Quadruped Fox/Wolf legacy animation clips
            if (_legacyAnim != null && _isQuadruped)
            {
                string want = isDowned ? _deathClip
                    : (_attackTimer > 0f && _attackClip != null) ? _attackClip
                    : (_smoothSpeed > 0.45f ? _runClip : _idleClip);
                if (want != null && (_currentClip != want || !_legacyAnim.IsPlaying(want)))
                {
                    _currentClip = want;
                    _legacyAnim.CrossFade(want, 0.14f);
                }
                return;
            }

            // Generic rigged monster / knight animation controller (V34)
            if (_genericAnimator != null)
            {
                if (_genericAnimator.enabled)
                {
                    _genericAnimator.SetFloat(SpeedHash, _smoothSpeed, 0.10f, dt);
                    _genericAnimator.SetBool(IsDeadHash, isDowned);
                }
                return;
            }

            // Self-healing bone/animator check (never throws MissingReferenceException!)
            if ((_hasValidMocap && _mocapAnimator == null) || (_hasProceduralBones && !_lUpperLeg.Valid))
            {
                RebindSkeleton();
            }

            bool needProceduralOverride = isDevFlying || isSwimming || isGliding || isClimbing || isDowned;

            // =================== PRIMARY PATH: 100% REAL MIXAMO MOTION CAPTURE! ===================
            if (_hasValidMocap && _mocapAnimator != null)
            {
                if (!needProceduralOverride)
                {
                    if (_wasOverridingAnimator || !_mocapAnimator.enabled)
                    {
                        _mocapAnimator.enabled = true;
                        _wasOverridingAnimator = false;
                    }

                    if (!isGrounded && _wasGrounded && player != null && player.VerticalVelocity > 1.5f)
                    {
                        _mocapAnimator.SetTrigger(JumpHash);
                    }
                    _wasGrounded = isGrounded;

                    // Drive silky 3-state Mixamo Locomotion (Idle -> Real Standard Walk -> Clean Run) with natural stride tempo!
                    _mocapAnimator.SetFloat(SpeedHash, _smoothSpeed, 0.10f, dt);
                    float playback = _smoothSpeed < 0.25f ? 1.0f
                        : _smoothSpeed < 4.4f ? Mathf.Clamp(_smoothSpeed / 2.2f, 0.85f, 1.35f)
                        : Mathf.Clamp(_smoothSpeed / 7.2f, 0.82f, 1.28f);
                    _mocapAnimator.SetFloat(MoveAnimSpeedHash, playback);
                    _mocapAnimator.SetBool(IsGroundedHash, isGrounded);

                    // Clamp baked vertical hip lift from Mixamo Jump clip so feet never double-float above CharacterController!
                    if (_hips.Valid)
                    {
                        Vector3 hp = _hips.bone.localPosition;
                        float maxHipY = _hips.baseLocalPos.y + 0.12f;
                        if (hp.y > maxHipY)
                        {
                            hp.y = maxHipY;
                            _hips.bone.localPosition = hp;
                        }
                    }
                    return;
                }
                else
                {
                    // Hand off cleanly to restrained swimming/gliding/downed pose!
                    if (_mocapAnimator.enabled) _mocapAnimator.enabled = false;
                    _wasOverridingAnimator = true;
                }
            }

            if (!_hasProceduralBones) return;
            _wasGrounded = isGrounded;

            if (isDowned)
            {
                _hips.SlerpTo(80f, 0f, 0f, dt * 6f);
                _spine.SlerpTo(10f, 0f, 0f, dt * 6f);
                _lLowerLeg.SlerpTo(35f, 0f, 0f, dt * 6f);
                _rLowerLeg.SlerpTo(25f, 0f, 0f, dt * 6f);
                return;
            }

            if (isClimbing)
            {
                float moveMag = player != null ? Mathf.Clamp01(player.ClimbInput.magnitude + (player.IsClimbLeaping ? 1f : 0f)) : 0f;
                if (moveMag > 0.05f) _climbPhase += dt * (player != null && player.IsClimbLeaping ? 11f : 6.4f) * moveMag;
                ApplyGentleClimbingPose(_climbPhase, moveMag, Mathf.Clamp01(dt * 11f));
                return;
            }

            if (isSwimming)
            {
                float swimMove = Mathf.Clamp01(_smoothSpeed / 5.2f);
                // Smooth, unhurried, natural freestyle tempo (NOT frantic!)
                _swimPhase += dt * Mathf.Lerp(2.4f, 5.2f, swimMove);
                ApplyGentleSwimmingPose(_swimPhase, swimMove, Mathf.Clamp01(dt * 8f));
                return;
            }

            if (isDevFlying)
            {
                float flyMove = Mathf.Clamp01(_smoothSpeed / 18f);
                float bob = Mathf.Sin(Time.time * 3.2f) * 3.0f;
                if (_hips.Valid)
                    _hips.bone.localPosition = Vector3.Lerp(_hips.bone.localPosition, _hips.baseLocalPos, dt * 8f);
                // Smooth levitation hover when still -> heroic forward air-dash lean when zooming through sky!
                _hips.SlerpTo(Mathf.Lerp(4f, 44f, flyMove), 0f, 0f, dt * 7f);
                _spine.SlerpTo(Mathf.Lerp(-2f, 12f, flyMove), 0f, 0f, dt * 7f);
                _head.SlerpTo(Mathf.Lerp(0f, -38f, flyMove), 0f, 0f, dt * 7f);

                Vector3 up = transform.up;
                Vector3 fwd = transform.forward;
                Vector3 right = transform.right;
                Vector3 armDirL = Vector3.Lerp((-up * 0.80f - right * 0.48f - fwd * 0.15f), (-fwd * 0.72f - up * 0.35f - right * 0.50f), flyMove).normalized;
                Vector3 armDirR = Vector3.Lerp((-up * 0.80f + right * 0.48f - fwd * 0.15f), (-fwd * 0.72f - up * 0.35f + right * 0.50f), flyMove).normalized;
                AimBoneDirection(_lUpperArm.bone, _lLowerArm.bone, armDirL, dt * 9f);
                AimBoneDirection(_rUpperArm.bone, _rLowerArm.bone, armDirR, dt * 9f);
                AimBoneDirection(_lLowerArm.bone, _lHand, armDirL, dt * 9f);
                AimBoneDirection(_rLowerArm.bone, _rHand, armDirR, dt * 9f);

                _lUpperLeg.SlerpTo(Mathf.Lerp(-12f, 16f, flyMove) + bob * 0.4f, 0f, -4f, dt * 7f);
                _rUpperLeg.SlerpTo(Mathf.Lerp(10f, 24f, flyMove) - bob * 0.4f, 0f, 4f, dt * 7f);
                _lLowerLeg.SlerpTo(Mathf.Lerp(32f, 14f, flyMove), 0f, 0f, dt * 7f);
                _rLowerLeg.SlerpTo(Mathf.Lerp(12f, 22f, flyMove), 0f, 0f, dt * 7f);
                return;
            }

            if (isGliding)
            {
                float sway = Mathf.Sin(Time.time * 3.5f) * 3.5f;
                _hips.SlerpTo(14f, 0f, 0f, dt * 7f);
                _spine.SlerpTo(8f, 0f, 0f, dt * 7f);
                _head.SlerpTo(-12f, 0f, 0f, dt * 7f);
                // T-Pose base arms are already horizontal! Gently lift & sweep them back for clean wind-glide!
                _lUpperArm.SlerpTo(-18f, 16f, 14f + sway, dt * 7f);
                _rUpperArm.SlerpTo(-18f, -16f, -14f - sway, dt * 7f);
                _lLowerArm.SlerpTo(-12f, 0f, 0f, dt * 7f);
                _rLowerArm.SlerpTo(-12f, 0f, 0f, dt * 7f);
                _lUpperLeg.SlerpTo(12f + sway * 0.4f, 0f, 0f, dt * 7f);
                _rUpperLeg.SlerpTo(18f - sway * 0.4f, 0f, 0f, dt * 7f);
                _lLowerLeg.SlerpTo(24f, 0f, 0f, dt * 7f);
                _rLowerLeg.SlerpTo(30f, 0f, 0f, dt * 7f);
                return;
            }
        }

        private void ApplyGentleSwimmingPose(float phase, float swimMove, float blend)
        {
            float armL = Mathf.Sin(phase);
            float armR = Mathf.Sin(phase + Mathf.PI);
            float kick = Mathf.Sin(phase * 1.6f);

            if (_hips.Valid)
                _hips.bone.localPosition = Vector3.Lerp(_hips.bone.localPosition, _hips.baseLocalPos, blend);

            float bodyPitch = Mathf.Lerp(12f, 58f, swimMove);
            float bodyRoll = armL * 10f * swimMove;

            _hips.SlerpTo(bodyPitch, 0f, bodyRoll, blend);
            _spine.SlerpTo(Mathf.Lerp(3f, 8f, swimMove), -bodyRoll * 0.35f, 0f, blend);
            _chest.SlerpTo(3f * swimMove, -bodyRoll * 0.35f, 0f, blend);
            _head.SlerpTo(Mathf.Lerp(-6f, -46f, swimMove), 0f, -bodyRoll * 0.4f, blend);

            // Because Mocap-bound models have T-Pose rest arms (horizontal), lower arms cleanly into natural forward breaststroke/freestyle!
            float armBaseLowerL = _hasValidMocap ? 58f : 0f;
            float armBaseLowerR = _hasValidMocap ? -58f : 0f;

            float lPitch = Mathf.Lerp(-26f + armL * 14f, -56f + armL * 46f, swimMove);
            float rPitch = Mathf.Lerp(-26f + armL * 14f, -56f + armR * 46f, swimMove);

            _lUpperArm.SlerpTo(lPitch, Mathf.Lerp(-22f, -10f, swimMove), armBaseLowerL - 12f, blend);
            _rUpperArm.SlerpTo(rPitch, Mathf.Lerp(22f, 10f, swimMove), armBaseLowerR + 12f, blend);
            _lLowerArm.SlerpTo(Mathf.Lerp(-24f, -32f, swimMove), 0f, 0f, blend);
            _rLowerArm.SlerpTo(Mathf.Lerp(-24f, -32f, swimMove), 0f, 0f, blend);

            float kickAmp = Mathf.Lerp(10f, 22f, swimMove);
            _lUpperLeg.SlerpTo(kick * kickAmp, 0f, -3f, blend);
            _rUpperLeg.SlerpTo(-kick * kickAmp, 0f, 3f, blend);
            _lLowerLeg.SlerpTo(12f + Mathf.Max(0f, kick) * 20f, 0f, 0f, blend);
            _rLowerLeg.SlerpTo(12f + Mathf.Max(0f, -kick) * 20f, 0f, 0f, blend);
            _lFoot.SlerpTo(28f, 0f, 0f, blend);
            _rFoot.SlerpTo(28f, 0f, 0f, blend);
        }

        private void ApplyGentleClimbingPose(float phase, float moveMag, float blend)
        {
            // Alternating contralateral 4-limb climbing gait (Left Arm + Right Knee reach up together, then Right Arm + Left Knee!)
            float reach = Mathf.Sin(phase) * Mathf.Lerp(0.35f, 1.0f, moveMag);

            if (_hips.Valid)
                _hips.bone.localPosition = Vector3.Lerp(_hips.bone.localPosition, _hips.baseLocalPos, blend);

            // Slight chest lean into wall, head tilted upward scouting handholds
            _hips.SlerpTo(-6f, reach * 7f, reach * 4f, blend);
            _spine.SlerpTo(6f, -reach * 6f, 0f, blend);
            _chest.SlerpTo(4f, -reach * 5f, 0f, blend);
            _head.SlerpTo(-24f, 0f, 0f, blend);

            // 100% Rig-Independent World-Space Arm Aiming (works identically on Quaternius & VRoid — ZERO T-Pose arms!)
            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;

            AimBoneDirection(_lUpperArm.bone, _lLowerArm.bone,
                (up * (0.68f + reach * 0.24f) + fwd * 0.56f - right * 0.34f).normalized, blend);
            AimBoneDirection(_rUpperArm.bone, _rLowerArm.bone,
                (up * (0.68f - reach * 0.24f) + fwd * 0.56f + right * 0.34f).normalized, blend);
            AimBoneDirection(_lLowerArm.bone, _lHand,
                (up * 0.88f + fwd * 0.44f - right * 0.08f).normalized, blend);
            AimBoneDirection(_rLowerArm.bone, _rHand,
                (up * 0.88f + fwd * 0.44f + right * 0.08f).normalized, blend);

            // Legs bend with knees lifted against rock footholds (opposite phase to same-side arm!)
            float legL = -reach;
            float legR = reach;
            _lUpperLeg.SlerpTo(-38f - legL * 24f, -14f, -10f, blend);
            _rUpperLeg.SlerpTo(-38f - legR * 24f,  14f,  10f, blend);
            _lLowerLeg.SlerpTo(58f + legL * 24f, 0f, 0f, blend);
            _rLowerLeg.SlerpTo(58f + legR * 24f, 0f, 0f, blend);
            _lFoot.SlerpTo(-18f, 0f, 0f, blend);
            _rFoot.SlerpTo(-18f, 0f, 0f, blend);
        }

        private static void AimBoneDirection(Transform bone, Transform childTarget, Vector3 desiredWorldDir, float blend)
        {
            if (bone == null || childTarget == null) return;
            Vector3 cur = childTarget.position - bone.position;
            if (cur.sqrMagnitude < 0.0001f) return;
            Quaternion targetRot = Quaternion.FromToRotation(cur.normalized, desiredWorldDir.normalized) * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation, targetRot, blend);
        }
    }
}
