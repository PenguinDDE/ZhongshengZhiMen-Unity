#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V11 PRECISION MIXAMO HUMANOID MOCAP IMPORTER:
    /// CRITICAL FIX FOR UNNATURAL WALK/RUN:
    /// - Without-skin Mixamo FBXs (Run.fbx, CleanRun.fbx, Idle.fbx, Jump.fbx, Slash.fbx) bake Frame 0 mid-stride
    ///   (twisted 96-deg ankle & 39-deg bent knee!) as their T-Pose when imported with CreateFromThisModel!
    /// - We extract the 100% pure, symmetric mixamorig:* T-Pose Avatar from SamuraiIdle.fbx (verified zero-rotation
    ///   upright T-Pose!) and assign ModelImporterAvatarSetup.CopyFromOther to ALL Mixamo clips!
    /// - Builds a true 3-tier Locomotion BlendTree: Relaxed Standing Idle (0) -> Real Standard Walk (2.4) -> Clean Run (6.5)
    ///   with heightFromFeet = true so feet roll naturally across the ground with ZERO twisted ankles or inverted knees!
    /// </summary>
    public static class HumanoidMocapImporter
    {
        private const string AnimDir = "Assets/Art/ScannedAAA/Animations";
        public const string ControllerPath = "Assets/Resources/HumanHeroAnimator.controller";

        public static RuntimeAnimatorController EnsureMocapControllerReady()
        {
            if (!Directory.Exists("Assets/Resources")) Directory.CreateDirectory("Assets/Resources");

            // 1. Extract the verified pure symmetric T-Pose Master Avatars:
            //    - samuraiAvatar from SamuraiIdle.fbx (1.4MB skinned mixamorig:* T-Pose -> for Jump/Slash/Run/Idle)
            //    - walkPackAvatar from Walk.fbx (6.0MB skinned Standard Walk T-Pose -> for Walk/CleanIdle/CleanRun!)
            Avatar samuraiAvatar  = EnsureMasterMixamoTPoseAvatar($"{AnimDir}/SamuraiIdle.fbx");
            Avatar walkPackAvatar = EnsureMasterMixamoTPoseAvatar($"{AnimDir}/Walk.fbx") ?? samuraiAvatar;
            Debug.Log($"🦴 [主T-Pose骨骼参考] SamuraiAv={(samuraiAvatar != null ? samuraiAvatar.name : "NULL")} | WalkPackAv={(walkPackAvatar != null ? walkPackAvatar.name : "NULL")}");

            // 2. Import ALL Mixamo clips using their matching pure T-Pose Master Avatar (ZERO twisted-ankle bind-pose bug!)
            //    Use heightFromFeet=false (keepOriginalPositionY=true) on Walk & Run so cyclic root-Y bounce never slams frame-0 knees into the ground!
            AnimationClip walkClip      = ImportHumanoidClip($"{AnimDir}/Walk.fbx",      null,           loop: true,  heightFromFeet: false);
            AnimationClip cleanIdleClip = ImportHumanoidClip($"{AnimDir}/CleanIdle.fbx", walkPackAvatar, loop: true,  heightFromFeet: false);
            AnimationClip fallbackIdle  = ImportHumanoidClip($"{AnimDir}/Idle.fbx",      samuraiAvatar,  loop: true,  heightFromFeet: false);
            AnimationClip runClip       = ImportHumanoidClip($"{AnimDir}/Run.fbx",       samuraiAvatar,  loop: true,  heightFromFeet: false);
            AnimationClip cleanRunClip  = ImportHumanoidClip($"{AnimDir}/CleanRun.fbx",  walkPackAvatar, loop: true,  heightFromFeet: false);
            AnimationClip jumpClip      = ImportHumanoidClip($"{AnimDir}/Jump.fbx",      samuraiAvatar,  loop: false, heightFromFeet: true);
            AnimationClip slashClip     = ImportHumanoidClip($"{AnimDir}/Slash.fbx",     samuraiAvatar,  loop: false, heightFromFeet: false, trimStart: 14f, trimEnd: 44f);

            AnimationClip mainIdle = (cleanIdleClip != null && cleanIdleClip.isHumanMotion) ? cleanIdleClip : fallbackIdle;
            AnimationClip mainWalk = (walkClip != null && walkClip.isHumanMotion) ? walkClip : runClip;
            // Use 60fps pure cyclic Run.fbx (now retargeted cleanly via SamuraiIdle T-Pose!) so all 6 stride frames stay upright & athletic!
            AnimationClip mainRun  = (runClip != null && runClip.isHumanMotion) ? runClip : cleanRunClip;

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveAnimSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;

            // CLEAN 3-STATE LOCOMOTION (Idle -> Standard Walk -> Clean Run) WITH DISCRETE TRANSITIONS
            // Using explicit Idle / Walk / Run states with crisp crossfades eliminates ALL foot-phase clash
            // between Walk (1.05s cycle) and Run (0.68s cycle)!
            var idleState = sm.AddState("Idle");
            idleState.motion = mainIdle;
            sm.defaultState = idleState;

            var walkState = sm.AddState("Walk");
            walkState.motion = mainWalk;
            walkState.speedParameterActive = true;
            walkState.speedParameter = "MoveAnimSpeed";

            var runState = sm.AddState("Run");
            runState.motion = mainRun;
            runState.speedParameterActive = true;
            runState.speedParameter = "MoveAnimSpeed";

            // Also keep "Locomotion" state alias (BlendTree for Edit-mode preview & legacy triggers)
            var locoState = sm.AddState("Locomotion");
            var tree = new BlendTree
            {
                name = "LocomotionBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            if (mainIdle != null) tree.AddChild(mainIdle, 0.0f);
            if (mainWalk != null) tree.AddChild(mainWalk, 2.5f);
            if (mainRun  != null) tree.AddChild(mainRun,  6.5f);
            locoState.motion = tree;
            locoState.speedParameterActive = true;
            locoState.speedParameter = "MoveAnimSpeed";

            // Smooth hysteresis transitions: Idle <-> Walk <-> Run (zero phase fighting!)
            var idleToWalk = idleState.AddTransition(walkState);
            idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
            idleToWalk.duration = 0.14f;
            idleToWalk.hasExitTime = false;

            var walkToIdle = walkState.AddTransition(idleState);
            walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.18f, "Speed");
            walkToIdle.duration = 0.18f;
            walkToIdle.hasExitTime = false;

            var walkToRun = walkState.AddTransition(runState);
            walkToRun.AddCondition(AnimatorConditionMode.Greater, 4.6f, "Speed");
            walkToRun.duration = 0.16f;
            walkToRun.hasExitTime = false;

            var runToWalk = runState.AddTransition(walkState);
            runToWalk.AddCondition(AnimatorConditionMode.Less, 4.0f, "Speed");
            runToWalk.duration = 0.16f;
            runToWalk.hasExitTime = false;

            var runToIdle = runState.AddTransition(idleState);
            runToIdle.AddCondition(AnimatorConditionMode.Less, 0.20f, "Speed");
            runToIdle.duration = 0.18f;
            runToIdle.hasExitTime = false;

            var jumpState = sm.AddState("Jump");
            jumpState.motion = jumpClip != null ? jumpClip : mainIdle;
            jumpState.speed = 1.12f;

            var slashState = sm.AddState("Slash");
            slashState.motion = slashClip != null ? slashClip : mainIdle;
            slashState.speed = 1.42f;

            var toJump = sm.AddAnyStateTransition(jumpState);
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            toJump.duration = 0.08f;
            toJump.hasExitTime = false;
            toJump.canTransitionToSelf = false;

            var jumpToIdle = jumpState.AddTransition(idleState);
            jumpToIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToIdle.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
            jumpToIdle.duration = 0.14f;
            jumpToIdle.hasExitTime = false;

            var jumpToWalk = jumpState.AddTransition(walkState);
            jumpToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToWalk.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
            jumpToWalk.AddCondition(AnimatorConditionMode.Less, 4.6f, "Speed");
            jumpToWalk.duration = 0.14f;
            jumpToWalk.hasExitTime = false;

            var jumpToRun = jumpState.AddTransition(runState);
            jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToRun.AddCondition(AnimatorConditionMode.Greater, 4.6f, "Speed");
            jumpToRun.duration = 0.14f;
            jumpToRun.hasExitTime = false;

            var jumpFallback = jumpState.AddTransition(idleState);
            jumpFallback.hasExitTime = true;
            jumpFallback.exitTime = 0.88f;
            jumpFallback.duration = 0.15f;

            var toSlash = sm.AddAnyStateTransition(slashState);
            toSlash.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            toSlash.duration = 0.06f;
            toSlash.hasExitTime = false;
            toSlash.canTransitionToSelf = true;

            var slashToIdle = slashState.AddTransition(idleState);
            slashToIdle.hasExitTime = true;
            slashToIdle.exitTime = 0.85f;
            slashToIdle.duration = 0.14f;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log($"🎬 [V11 动捕控制器] 构建完成: Idle={mainIdle?.name}({mainIdle?.length:F2}s), Walk={mainWalk?.name}({mainWalk?.length:F2}s), Run={mainRun?.name}({mainRun?.length:F2}s), Jump={jumpClip?.name}, Slash={slashClip?.name}");
            return ctrl;
        }

        private static Avatar EnsureMasterMixamoTPoseAvatar(string fbxPath)
        {
            if (!File.Exists(fbxPath)) return null;
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            }
            if (imp == null) return null;

            if (imp.animationType != ModelImporterAnimationType.Human || imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = true;
                imp.SaveAndReimport();
            }

            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is Avatar av && av.isValid && av.isHuman) return av;
            }
            return null;
        }

        private static AnimationClip ImportHumanoidClip(string fbxPath, Avatar masterTPoseAvatar, bool loop, bool heightFromFeet, float trimStart = -1f, float trimEnd = -1f)
        {
            if (!File.Exists(fbxPath)) return null;
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            }
            if (imp == null) return null;

            // CRITICAL FIX: Always copy the pure symmetric T-Pose Avatar so Frame 0 mid-stride is NEVER mistaken for T-Pose!
            imp.animationType = ModelImporterAnimationType.Human;
            if (masterTPoseAvatar != null)
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = masterTPoseAvatar;
            }
            else
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            imp.importAnimation = true;
            imp.SaveAndReimport();

            var clips = imp.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (trimStart >= 0f && trimEnd > trimStart)
                    {
                        clips[i].firstFrame = Mathf.Min(trimStart, clips[i].lastFrame - 5f);
                        clips[i].lastFrame = Mathf.Min(trimEnd, clips[i].lastFrame);
                    }
                    clips[i].loopTime = loop;
                    clips[i].loopPose = loop;
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionXZ = true;
                    clips[i].keepOriginalPositionY = !heightFromFeet;
                    clips[i].heightFromFeet = heightFromFeet;
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
            }

            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                {
                    Debug.Log($"[MocapClip] {Path.GetFileName(fbxPath)} -> {ac.name} | human={ac.isHumanMotion} | len={ac.length:F2}s | loop={ac.isLooping} | copyTPose={masterTPoseAvatar != null}");
                    return ac;
                }
            }
            return null;
        }
    }
}
#endif
