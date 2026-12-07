using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Builds a genuine Unity Mecanim Humanoid Avatar on ANY VRoid/glTFast J_Bip_* skeleton at runtime or edit time,
    /// enabling 100% REAL motion-capture Mixamo Humanoid AnimationClips (Idle, Run, SwordRun, Jump, Slash)!
    /// CRITICAL: Temporarily places avatarRoot at World Origin (0,0,0) with Identity rotation while calling
    /// AvatarBuilder.BuildHumanAvatar (required by Unity Mecanim so T-Pose aligns strictly with World +Z!).
    /// </summary>
    public static class HumanAvatarBuilder
    {
        private static RuntimeAnimatorController _cachedController;

        private static readonly (string humanName, string[] patterns)[] BoneMap =
        {
            ("Hips",           new[] { "j_bip_c_hips", "hips" }),
            ("Spine",          new[] { "j_bip_c_spine", "abdomen", "spine" }),
            ("Chest",          new[] { "j_bip_c_chest", "torso", "spine1", "chest" }),
            ("UpperChest",     new[] { "j_bip_c_upperchest", "chest", "spine2" }),
            ("Neck",           new[] { "j_bip_c_neck", "neck" }),
            ("Head",           new[] { "j_bip_c_head", "head" }),
            ("LeftShoulder",   new[] { "j_bip_l_shoulder", "shoulder.l", "leftshoulder" }),
            ("LeftUpperArm",   new[] { "j_bip_l_upperarm", "upperarm.l", "leftarm" }),
            ("LeftLowerArm",   new[] { "j_bip_l_lowerarm", "lowerarm.l", "leftforearm" }),
            ("LeftHand",       new[] { "j_bip_l_hand", "hand.l", "lefthand" }),
            ("RightShoulder",  new[] { "j_bip_r_shoulder", "shoulder.r", "rightshoulder" }),
            ("RightUpperArm",  new[] { "j_bip_r_upperarm", "upperarm.r", "rightarm" }),
            ("RightLowerArm",  new[] { "j_bip_r_lowerarm", "lowerarm.r", "rightforearm" }),
            ("RightHand",      new[] { "j_bip_r_hand", "hand.r", "righthand" }),
            ("LeftUpperLeg",   new[] { "j_bip_l_upperleg", "upperleg.l", "leftupleg" }),
            ("LeftLowerLeg",   new[] { "j_bip_l_lowerleg", "lowerleg.l", "leftleg" }),
            ("LeftFoot",       new[] { "j_bip_l_foot", "foot.l", "leftfoot" }),
            ("LeftToes",       new[] { "j_bip_l_toebase", "toes.l", "lefttoebase" }),
            ("RightUpperLeg",  new[] { "j_bip_r_upperleg", "upperleg.r", "rightupleg" }),
            ("RightLowerLeg",  new[] { "j_bip_r_lowerleg", "lowerleg.r", "rightleg" }),
            ("RightFoot",      new[] { "j_bip_r_foot", "foot.r", "rightfoot" }),
            ("RightToes",      new[] { "j_bip_r_toebase", "toes.r", "righttoebase" })
        };

        public static RuntimeAnimatorController LoadSharedController()
        {
            if (_cachedController == null)
            {
                _cachedController = Resources.Load<RuntimeAnimatorController>("HumanHeroAnimator");
            }
            return _cachedController;
        }

        public static Animator SetupHumanoidMocapAnimator(GameObject avatarRoot, RuntimeAnimatorController controllerOverride = null)
        {
            if (avatarRoot == null) return null;

            foreach (var childAnim in avatarRoot.GetComponentsInChildren<Animator>(true))
            {
                if (childAnim.gameObject != avatarRoot)
                {
                    childAnim.enabled = false;
                }
            }

            // CRITICAL: Detach & zero world transform so BuildHumanAvatar sees a pure World +Z T-Pose!
            Transform origParent = avatarRoot.transform.parent;
            Vector3 origLocalPos = avatarRoot.transform.localPosition;
            Quaternion origLocalRot = avatarRoot.transform.localRotation;
            Vector3 origLocalScale = avatarRoot.transform.localScale;

            avatarRoot.transform.SetParent(null, false);
            avatarRoot.transform.position = Vector3.zero;
            avatarRoot.transform.rotation = Quaternion.identity;
            avatarRoot.transform.localScale = Vector3.one;

            var allTransforms = avatarRoot.GetComponentsInChildren<Transform>(true);

            // AUTO-FACING & HEIGHT NORMALIZATION: Works identically for VRoid (-Z bind), Quaternius (+Z bind), and Mixamo rigs!
            AutoAlignFacingAndHeight(avatarRoot, allTransforms);

            // ANATOMICAL PROPORTION CORRECTION: Fix exaggerated VRoid stilt-legs (~59% leg ratio) into
            // grounded, realistic athletic adult human proportions (~47% inseam / 53% upper body) with ZERO bent-knee shear!
            ApplyRealisticHumanProportions(avatarRoot.name, allTransforms);

            var skeletonBones = new List<SkeletonBone>(allTransforms.Length);
            var usedBoneNames = new HashSet<string>();

            foreach (var t in allTransforms)
            {
                if (usedBoneNames.Contains(t.name)) continue;
                usedBoneNames.Add(t.name);
                skeletonBones.Add(new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale
                });
            }

            // Quaternius CharacterArmature puts Hips and UpperLeg.L/R as siblings under "Root"!
            // Unity AvatarBuilder requires the mapped "Hips" bone to be an ancestor of BOTH Spine AND UpperLeg.L/R.
            Transform qRoot  = FindMatchingBone(allTransforms, new[] { "root" });
            Transform qHips  = FindMatchingBone(allTransforms, new[] { "hips" });
            Transform qLULeg = FindMatchingBone(allTransforms, new[] { "upperleg.l" });
            bool useRootAsHips = (qRoot != null && qHips != null && qLULeg != null && qLULeg.parent == qRoot && qHips.parent == qRoot);

            var humanBones = new List<HumanBone>(BoneMap.Length);
            var usedHumanBoneNames = new HashSet<string>();
            int coreMapped = 0;
            foreach (var entry in BoneMap)
            {
                Transform found = (entry.humanName == "Hips" && useRootAsHips)
                    ? qRoot
                    : FindMatchingBone(allTransforms, entry.patterns);
                if (found != null && !usedHumanBoneNames.Contains(found.name))
                {
                    usedHumanBoneNames.Add(found.name);
                    humanBones.Add(new HumanBone
                    {
                        humanName = entry.humanName,
                        boneName = found.name,
                        limit = new HumanLimit { useDefaultValues = true }
                    });
                    coreMapped++;
                }
            }

            Avatar avatar = null;
            if (coreMapped >= 15)
            {
                var desc = new HumanDescription
                {
                    human = humanBones.ToArray(),
                    skeleton = skeletonBones.ToArray(),
                    upperArmTwist = 0.5f,
                    lowerArmTwist = 0.5f,
                    upperLegTwist = 0.5f,
                    lowerLegTwist = 0.5f,
                    armStretch = 0.05f,
                    legStretch = 0.05f,
                    feetSpacing = 0f,
                    hasTranslationDoF = false
                };
                avatar = AvatarBuilder.BuildHumanAvatar(avatarRoot, desc);
            }

            // Restore original parent & local transform cleanly!
            avatarRoot.transform.SetParent(origParent, false);
            avatarRoot.transform.localPosition = origLocalPos;
            avatarRoot.transform.localRotation = origLocalRot;
            avatarRoot.transform.localScale = origLocalScale;

            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning($"[HumanAvatarBuilder] Failed to build Humanoid Avatar on {avatarRoot.name} (mapped={coreMapped})");
                return null;
            }
            avatar.name = $"{avatarRoot.name}_HumanoidAvatar";

            var anim = avatarRoot.GetComponent<Animator>();
            if (anim == null) anim = avatarRoot.AddComponent<Animator>();
            anim.avatar = avatar;
            anim.applyRootMotion = false;
            // CullCompletely skips off-screen skeletal skinning/bone updates for 476+ NPCs/enemies!
            anim.cullingMode = AnimatorCullingMode.CullCompletely;

            var ctrl = controllerOverride != null ? controllerOverride : LoadSharedController();
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            anim.Rebind();
            return anim;
        }

        /// <summary>
        /// Automatically ensures the child model faces World +Z (Left leg at -X, Right leg at +X) and has realistic adult
        /// height (~1.72m), so both VRoid (-Z bind) and Quaternius (+Z bind) models retarget cleanly with ZERO backward walking!
        /// </summary>
        private static void AutoAlignFacingAndHeight(GameObject avatarRoot, Transform[] all)
        {
            if (avatarRoot.transform.childCount == 0) return;
            Transform model = avatarRoot.transform.GetChild(0);
            Transform lULeg = FindMatchingBone(all, new[] { "j_bip_l_upperleg", "upperleg.l", "leftupleg" });
            Transform rULeg = FindMatchingBone(all, new[] { "j_bip_r_upperleg", "upperleg.r", "rightupleg" });
            Transform lFoot = FindMatchingBone(all, new[] { "j_bip_l_foot", "foot.l", "leftfoot" });
            Transform rFoot = FindMatchingBone(all, new[] { "j_bip_r_foot", "foot.r", "rightfoot" });
            Transform head  = FindMatchingBone(all, new[] { "j_bip_c_head", "head" });

            if (lULeg != null && rULeg != null)
            {
                // In Unity facing +Z: Right side is +X, Left side is -X! If inverted, rotate model 180 deg around Y!
                if (rULeg.position.x < lULeg.position.x)
                {
                    model.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.localRotation;
                }
            }

            if (lFoot != null && rFoot != null && head != null)
            {
                float soleY = 0.5f * (lFoot.position.y + rFoot.position.y) - 0.08f;
                float rawH = (head.position.y + 0.22f) - soleY;
                if (rawH > 0.35f && (rawH < 1.50f || rawH > 1.88f))
                {
                    float factor = 1.72f / rawH;
                    model.localScale *= factor;
                }
                // Snap sole cleanly to Y = 0
                float postSoleY = 0.5f * (lFoot.position.y + rFoot.position.y) - 0.08f;
                if (Mathf.Abs(postSoleY) > 0.02f)
                {
                    model.localPosition -= Vector3.up * postSoleY;
                }
            }
        }

        /// <summary>
        /// Corrects exaggerated VRoid manga leg length (~58-60% legs) to natural adult human proportions (~46-47% inseam)
        /// using strictly UNIFORM bone scales + subtle bone-length shortening so knees/elbows NEVER shear when bending!
        /// Automatically snaps feet flush back to original ground height so Mixamo Idle/Run/Jump/Slash stay 100% grounded.
        /// Idempotent: skips automatically if proportions are already within normal human range (hipRatio <= 0.495).
        /// </summary>
        private static void ApplyRealisticHumanProportions(string rigName, Transform[] all)
        {
            // Only apply VRoid stilt-leg correction to VRoid J_Bip_* skeletons! Quaternius CharacterArmature rigs
            // already have natural stylized human proportions and separate Root->Hips/UpperLeg sibling hierarchy.
            Transform isVRoid = FindMatchingBone(all, new[] { "j_bip_c_hips" });
            if (isVRoid == null) return;

            Transform hips   = FindMatchingBone(all, new[] { "j_bip_c_hips", "hips" });
            Transform spine  = FindMatchingBone(all, new[] { "j_bip_c_spine", "abdomen", "spine" });
            Transform chest  = FindMatchingBone(all, new[] { "j_bip_c_chest", "torso", "chest", "spine1" });
            Transform head   = FindMatchingBone(all, new[] { "j_bip_c_head", "head" });
            Transform lULeg  = FindMatchingBone(all, new[] { "j_bip_l_upperleg", "upperleg.l", "leftupleg" });
            Transform rULeg  = FindMatchingBone(all, new[] { "j_bip_r_upperleg", "upperleg.r", "rightupleg" });
            Transform lLLeg  = FindMatchingBone(all, new[] { "j_bip_l_lowerleg", "lowerleg.l", "leftleg" });
            Transform rLLeg  = FindMatchingBone(all, new[] { "j_bip_r_lowerleg", "lowerleg.r", "rightleg" });
            Transform lFoot  = FindMatchingBone(all, new[] { "j_bip_l_foot", "foot.l", "leftfoot" });
            Transform rFoot  = FindMatchingBone(all, new[] { "j_bip_r_foot", "foot.r", "rightfoot" });

            if (hips == null || spine == null || head == null || lULeg == null || rULeg == null || lLLeg == null || rLLeg == null || lFoot == null || rFoot == null)
                return;

            float oldFootY = 0.5f * (lFoot.position.y + rFoot.position.y);
            float soleY = oldFootY - 0.08f;
            float oldHipsY = hips.position.y;
            float oldHeadTopY = head.position.y + 0.21f;
            float oldTotalH = Mathf.Max(0.8f, oldHeadTopY - soleY);
            float oldHipRatio = (oldHipsY - soleY) / oldTotalH;

            // Already normal human proportions (Quaternius ~51% or already corrected VRoid) -> keep untouched!
            if (oldHipRatio <= 0.525f) return;

            // Target realistic adult human proportion: hip joint at ~49% of total height (crotch/inseam ~45.5-46.5%)
            // Use hybrid uniform scale (0.90) + subtle bone offset (0.87) = ~0.783x leg length with ZERO knee shear & full leg solidity!
            float legUniform = oldHipRatio > 0.54f ? 0.90f : 0.94f;
            float legPosFrac = oldHipRatio > 0.54f ? 0.87f : 0.92f;
            float spineUniform = oldHipRatio > 0.54f ? 1.11f : 1.05f;
            float chestPosFrac = oldHipRatio > 0.54f ? 1.06f : 1.03f;

            lULeg.localScale = Vector3.one * legUniform;
            rULeg.localScale = Vector3.one * legUniform;
            lLLeg.localPosition *= legPosFrac;
            rLLeg.localPosition *= legPosFrac;
            lFoot.localPosition *= legPosFrac;
            rFoot.localPosition *= legPosFrac;
            // Counter-scale feet uniformly so boots/shoes keep 100% natural full size!
            lFoot.localScale = Vector3.one * (1f / legUniform);
            rFoot.localScale = Vector3.one * (1f / legUniform);

            // Broaden & slightly lengthen torso uniformly (zero arm/shoulder shear!), keeping head natural adult scale!
            spine.localScale = Vector3.one * spineUniform;
            if (chest != null) chest.localPosition *= chestPosFrac;
            head.localScale = Vector3.one * (0.97f / spineUniform);

            // Re-measure foot world Y and drop Hips cleanly so soles stay 100.0% planted on the ground!
            float newFootY = 0.5f * (lFoot.position.y + rFoot.position.y);
            float deltaY = newFootY - oldFootY;
            hips.position -= Vector3.up * deltaY;

            float newTotalH = Mathf.Max(0.8f, (head.position.y + 0.20f) - soleY);
            float newHipRatio = (hips.position.y - soleY) / newTotalH;
            Transform lUA = FindMatchingBone(all, new[] { "j_bip_l_upperarm", "leftarm" });
            Transform lLA = FindMatchingBone(all, new[] { "j_bip_l_lowerarm", "leftforearm" });
            Vector3 armDir = (lUA != null && lLA != null) ? (lLA.position - lUA.position).normalized : Vector3.zero;
            Debug.Log($"🧍 [真人比例校正] {rigName}: 胯高比 {oldHipRatio:P1} -> {newHipRatio:P1} | BindPoseLeftArmDir={armDir} (0,-1,0=下垂, -1,0,0=标准T-Pose)");
        }

        private static Transform FindMatchingBone(Transform[] all, string[] patterns)
        {
            for (int p = 0; p < patterns.Length; p++)
            {
                string pat = patterns[p];
                for (int i = 0; i < all.Length; i++)
                {
                    string n = all[i].name.ToLowerInvariant();
                    if (n == pat || n.EndsWith(":" + pat) || (pat.Length >= 8 && n.Contains(pat)))
                    {
                        return all[i];
                    }
                }
            }
            return null;
        }
    }
}
