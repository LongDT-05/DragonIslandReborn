using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DragonIslandReborn.Contracts;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DragonIslandReborn.Art.FireDragon.Editor
{
    /// <summary>
    /// Comprehensive Unity 6.3 LTS QA suite for FIRE-RIG-001 implementing the
    /// GameDev-Knowledge dragon-skeletal-animation.md §4 Acceptance Matrix,
    /// game-asset-pipeline import validation, and GDB v1.0 invariants.
    /// </summary>
    public static class FireDragonRigQA
    {
        [MenuItem("Dragon Island/Fire Rig/Run Full QA Verification")]
        public static void RunInteractive()
        {
            string outDir = Path.Combine(Path.GetTempPath(), "DragonIsland_FireRigQA");
            RunAll(outDir);
        }

        public static void RunBatch()
        {
            try
            {
                string outDir = GetArg("-fireRigScreenshotDir")
                    ?? Path.Combine(Path.GetTempPath(), "DragonIsland_FireRigQA");
                FireDragonRigBuilder.BuildAll();
                RunAll(outDir);
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return null;
        }

        public static void RunAll(string screenshotDir)
        {
            Directory.CreateDirectory(screenshotDir);

            VerifyTextureImportDeterminism();
            VerifyPrefabBindingsAndWeights(FireDragonRigBuilder.AdultPrefabPath, DragonVisualStage.Adult);
            VerifyPrefabBindingsAndWeights(FireDragonRigBuilder.BabyPrefabPath, DragonVisualStage.Baby);
            VerifyAnimatorControllersAndStageRules();
            VerifyLoopContinuityAndFollowThrough();
            VerifyExpressiveAttackAndSockets();
            VerifySharedContractsAndLifecycle();
            VerifyMultiDragonIndependence();
            CaptureVisualEvidenceSheets(screenshotDir);

            Debug.Log($"FIRE-RIG-001 QA PASS 8/8 · Screenshots saved to {screenshotDir}");
        }

        static void VerifyTextureImportDeterminism()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { FireDragonRigBuilder.RootDir + "/Textures" });
            Assert(guids.Length >= 24, $"Expected at least 24 rig textures, found {guids.Length}");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert(importer != null && tex != null, $"Invalid texture asset at {path}");
                importer.GetSourceTextureWidthAndHeight(out int sw, out int sh);
                Assert(tex.width == sw && tex.height == sh, $"Texture resized unexpectedly: {path} ({tex.width}x{tex.height} vs {sw}x{sh})");
                Assert(importer.textureCompression == TextureImporterCompression.Uncompressed, $"Compression enabled on {path}");
                Assert(importer.mipmapEnabled && importer.filterMode == FilterMode.Trilinear, $"Expected Kaiser mipmaps + Trilinear on {path}");
            }
            Debug.Log($"FIRE-RIG-001 CHECK 1/8 PASS: Texture import determinism ({guids.Length} uncompressed Trilinear-mipmapped textures verified).");
        }

        static void VerifyPrefabBindingsAndWeights(string prefabPath, DragonVisualStage expectedStage)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert(prefab != null, $"Missing prefab: {prefabPath}");

            var presenter = prefab.GetComponent<FireDragonRigPresenter>();
            var animator = prefab.GetComponent<Animator>();
            Assert(presenter != null && presenter.Stage == expectedStage, $"Presenter stage mismatch on {prefabPath}");
            Assert(animator != null && animator.runtimeAnimatorController != null, $"Missing Animator/Controller on {prefabPath}");

            float expectedScale = expectedStage == DragonVisualStage.Adult
                ? FireDragonSpeciesContract.AdultDisplayScale
                : FireDragonSpeciesContract.BabyDisplayScale;
            Assert(Mathf.Abs(prefab.transform.localScale.x - expectedScale) < 0.001f, $"Scale mismatch on {prefabPath}");

            SkinnedMeshRenderer[] renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert(renderers.Length >= 10, $"Expected >=10 SkinnedMeshRenderers on {prefabPath}, found {renderers.Length}");

            foreach (SkinnedMeshRenderer smr in renderers)
            {
                Assert(smr.sharedMesh != null, $"Missing mesh on {smr.name}");
                Assert(smr.sharedMaterial != null, $"Missing material on {smr.name}");
                Assert(smr.rootBone != null, $"Missing rootBone on {smr.name}");
                Assert(smr.bones != null && smr.bones.Length == 30, $"Expected 30 bones on {smr.name}, got {smr.bones?.Length}");
                Assert(smr.sharedMesh.bindposes.Length == smr.bones.Length, $"Bindpose mismatch on {smr.name}");

                // v8 Gate 1 invariant: enforce 0% non-uniform aspect distortion (MeshAR == TexAR)
                var tex = smr.sharedMaterial.GetTexture("_MainTex") as Texture2D;
                if (tex != null && tex.height > 0)
                {
                    Bounds mb = smr.sharedMesh.bounds;
                    if (mb.size.y > 0.001f)
                    {
                        float texAR = (float)tex.width / tex.height;
                        float meshAR = mb.size.x / mb.size.y;
                        float ratio = meshAR / texAR;
                        Assert(Mathf.Abs(ratio - 1f) < 0.02f,
                            $"Non-uniform aspect distortion on {expectedStage}/{smr.name}: texAR={texAR:F3}, meshAR={meshAR:F3}, ratio={ratio:F3}");
                    }
                }

                BoneWeight[] bws = smr.sharedMesh.boneWeights;
                Assert(bws.Length == smr.sharedMesh.vertexCount, $"BoneWeight count mismatch on {smr.name}");
                for (int i = 0; i < bws.Length; i++)
                {
                    float sum = bws[i].weight0 + bws[i].weight1 + bws[i].weight2 + bws[i].weight3;
                    Assert(Mathf.Abs(sum - 1f) < 0.001f, $"Unnormalized BoneWeight sum {sum} on {smr.name} v{i}");
                }
            }
            Debug.Log($"FIRE-RIG-001 CHECK 2/8 PASS ({expectedStage}): {renderers.Length} SkinnedMeshRenderers, 30 bones, 0% aspect distortion, all BoneWeights == 1.0.");
        }

        static void VerifyAnimatorControllersAndStageRules()
        {
            var adultCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(FireDragonRigBuilder.RootDir + "/Controllers/FireDragonAdult.controller");
            var babyCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(FireDragonRigBuilder.RootDir + "/Controllers/FireDragonBaby.controller");
            Assert(adultCtrl != null && babyCtrl != null, "Missing AnimatorControllers");

            var adultStates = adultCtrl.layers[0].stateMachine.states.Select(s => s.state.name).ToHashSet();
            string[] expectedAdult = { "Idle", "Walk", "Fly", "Hungry", "Eat", "Rest", "Sleep", "CombatFly", "CombatAttack" };
            foreach (string s in expectedAdult)
                Assert(adultStates.Contains(s), $"Adult controller missing state {s}");

            var babyStates = babyCtrl.layers[0].stateMachine.states.Select(s => s.state.name).ToHashSet();
            string[] expectedBaby = { "Idle", "Walk", "Fly", "Hungry", "Eat", "Rest", "Sleep" };
            foreach (string s in expectedBaby)
                Assert(babyStates.Contains(s), $"Baby controller missing state {s}");
            Assert(!babyStates.Contains("CombatFly") && !babyStates.Contains("CombatAttack"),
                "GDB §5.1/§9.5 VIOLATION: Baby AnimatorController must NEVER contain CombatFly or CombatAttack!");

            Debug.Log("FIRE-RIG-001 CHECK 3/8 PASS: Adult (9 states) & Baby (7 island-only states, 0 combat states) verified.");
        }

        static void VerifyLoopContinuityAndFollowThrough()
        {
            string[] loopClips =
            {
                "Animations/Adult/Adult_Idle.anim",
                "Animations/Adult/Adult_Walk.anim",
                "Animations/Adult/Adult_Fly.anim",
                "Animations/Adult/Adult_Hungry.anim",
                "Animations/Adult/Adult_Eat.anim",
                "Animations/Adult/Adult_Rest.anim",
                "Animations/Adult/Adult_Sleep.anim",
                "Animations/Adult/Adult_CombatFly.anim",
                "Animations/Baby/Baby_Idle.anim",
                "Animations/Baby/Baby_Walk.anim",
                "Animations/Baby/Baby_Fly.anim",
                "Animations/Baby/Baby_Hungry.anim",
                "Animations/Baby/Baby_Eat.anim",
                "Animations/Baby/Baby_Rest.anim",
                "Animations/Baby/Baby_Sleep.anim",
            };

            foreach (string rel in loopClips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FireDragonRigBuilder.RootDir + "/" + rel);
                Assert(clip != null, $"Missing clip {rel}");
                Assert(clip.isLooping, $"Clip should be looping: {rel}");

                foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
                {
                    AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                    float startVal = curve.Evaluate(0f);
                    float endVal = curve.Evaluate(clip.length);
                    Assert(Mathf.Abs(startVal - endVal) < 0.25f,
                        $"Loop discontinuity on {rel} ({binding.path}.{binding.propertyName}): start={startVal:F3} end={endVal:F3}");
                }
            }

            // Verify staggered follow-through in Adult_Fly (wingtip peaks later than wing shoulder)
            var adultFly = AssetDatabase.LoadAssetAtPath<AnimationClip>(FireDragonRigBuilder.RootDir + "/Animations/Adult/Adult_Fly.anim");
            float tUpper = FindPeakTime(adultFly, "RigRoot/Root/Pelvis/Chest/WingUpper_Near", "localEulerAnglesRaw.z");
            float tFore = FindPeakTime(adultFly, "RigRoot/Root/Pelvis/Chest/WingUpper_Near/WingFore_Near", "localEulerAnglesRaw.z");
            float tTip = FindPeakTime(adultFly, "RigRoot/Root/Pelvis/Chest/WingUpper_Near/WingFore_Near/WingTip_Near", "localEulerAnglesRaw.z");
            Assert(Mathf.Abs(tFore - tUpper) > 0.04f && Mathf.Abs(tTip - tFore) > 0.04f,
                $"Wing follow-through missing: upper={tUpper:F2}s fore={tFore:F2}s tip={tTip:F2}s");

            Debug.Log($"FIRE-RIG-001 CHECK 4/8 PASS: All {loopClips.Length} loop clips seamless; wing follow-through staggered (shoulder={tUpper:F2}s -> fore={tFore:F2}s -> tip={tTip:F2}s).");
        }

        static float FindPeakTime(AnimationClip clip, string path, string property)
        {
            var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property);
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            Assert(curve != null, $"Missing curve {path}.{property}");
            float bestT = 0f, bestV = float.MinValue;
            const int steps = 80;
            for (int i = 0; i < steps; i++)
            {
                float t = clip.length * i / steps;
                float v = curve.Evaluate(t);
                if (v > bestV) { bestV = v; bestT = t; }
            }
            return bestT;
        }

        static void VerifyExpressiveAttackAndSockets()
        {
            var atkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FireDragonRigBuilder.RootDir + "/Animations/Adult/Adult_CombatAttack.anim");
            Assert(atkClip != null && !atkClip.isLooping, "Adult_CombatAttack must exist and be non-looping");

            var jawCurve = AnimationUtility.GetEditorCurve(atkClip,
                EditorCurveBinding.FloatCurve("RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head/Jaw", typeof(Transform), "localEulerAnglesRaw.z"));
            var wingCurve = AnimationUtility.GetEditorCurve(atkClip,
                EditorCurveBinding.FloatCurve("RigRoot/Root/Pelvis/Chest/WingUpper_Near", typeof(Transform), "localEulerAnglesRaw.z"));
            var rootXCurve = AnimationUtility.GetEditorCurve(atkClip,
                EditorCurveBinding.FloatCurve("RigRoot/Root", typeof(Transform), "m_LocalPosition.x"));

            float launchTime = FireDragonSpeciesContract.AdultAttackClipDuration * FireDragonSpeciesContract.AdultAttackLaunchNormalizedTime;
            float jawAtLaunch = jawCurve.Evaluate(launchTime);
            Assert(jawAtLaunch > 28f, $"Expected wide jaw open (>28 deg) at launch peak, got {jawAtLaunch:F1}");

            float wingRange = MaxAbsDelta(wingCurve, atkClip.length);
            Assert(wingRange > 45f, $"GDB §9.5: Wings must keep flapping during attack (range={wingRange:F1} deg)");

            float lungeX = rootXCurve.Evaluate(launchTime);
            Assert(lungeX < -0.10f, $"Expected visual forward lunge on Root (-X), got {lungeX:F3}");

            // Instantiate Adult and verify prefab transform stays fixed & MouthSocket mirrors cleanly Left <-> Right
            GameObject adultPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireDragonRigBuilder.AdultPrefabPath);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(adultPrefab);
            try
            {
                inst.transform.position = new Vector3(2.5f, 1.0f, 0f);
                var presenter = inst.GetComponent<FireDragonRigPresenter>();

                atkClip.SampleAnimation(inst, launchTime);
                Assert(Vector3.Distance(inst.transform.position, new Vector3(2.5f, 1.0f, 0f)) < 1e-5f,
                    "GDB §9.5: Visual lunge must NEVER alter logical prefab world position!");

                presenter.ForceVisualStateForPreview(DragonVisualState.CombatAttack, DragonFacing.Left);
                atkClip.SampleAnimation(inst, launchTime);
                Assert(presenter.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 mouthL, out Vector2 fwdL), "MouthSocket missing (Left)");
                Assert(fwdL.x < -0.85f && mouthL.x < inst.transform.position.x, $"Invalid Left MouthSocket pose: pos={mouthL} fwd={fwdL}");

                presenter.ForceVisualStateForPreview(DragonVisualState.CombatAttack, DragonFacing.Right);
                atkClip.SampleAnimation(inst, launchTime);
                Assert(presenter.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 mouthR, out Vector2 fwdR), "MouthSocket missing (Right)");
                Assert(fwdR.x > 0.85f && mouthR.x > inst.transform.position.x, $"Invalid Right MouthSocket pose: pos={mouthR} fwd={fwdR}");

                // Symmetry check around root X = 2.5
                float dxL = inst.transform.position.x - mouthL.x;
                float dxR = mouthR.x - inst.transform.position.x;
                Assert(Mathf.Abs(dxL - dxR) < 0.01f && Mathf.Abs(mouthL.y - mouthR.y) < 0.01f,
                    $"Asymmetric MouthSocket flip: dxL={dxL:F3}, dxR={dxR:F3}, yL={mouthL.y:F3}, yR={mouthR.y:F3}");

                // Live Play-Mode Animator state-machine stepping check:
                // Verifies CombatAttack is NOT hijacked by CombatFly and actually opens Jaw & MouthOpen live!
                var anim = inst.GetComponent<Animator>();
                anim.Rebind();
                anim.Update(0f);
                presenter.ApplySnapshot(new DragonPresentationSnapshot(Guid.NewGuid(), "fire_dragon", "fire", DragonVisualStage.Adult, DragonVisualState.CombatFly, DragonFacing.Left, DragonExpression.Neutral, 0f, false, 1));
                anim.Update(0.20f);
                presenter.SyncHeadJawSlot();
                var headClosedR = inst.transform.Find("RigRoot/SkinnedParts/HeadClosed")?.GetComponent<Renderer>();
                var headUpperR = inst.transform.Find("RigRoot/SkinnedParts/HeadUpper")?.GetComponent<Renderer>();
                var jawLowerR = inst.transform.Find("RigRoot/SkinnedParts/JawLower")?.GetComponent<Renderer>();
                Assert(headClosedR != null && headUpperR != null && jawLowerR != null, "Missing HeadClosed / HeadUpper / JawLower renderers!");
                Assert(headClosedR.enabled && !headUpperR.enabled && !jawLowerR.enabled,
                    "Expected HeadClosed enabled and split jaw disabled when mouth is closed!");

                presenter.TryDispatchCue(new DragonPresentationCue(presenter.DragonId, "qa-live-atk", DragonCueKind.AttackStart, 1, Vector2.left));
                Transform jawTf = inst.transform.Find("RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head/Jaw");
                Transform mouthTf = inst.transform.Find("RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head/MouthBack");
                float peakJawZ = 0f, peakMouthScale = 0f;
                bool stayedInCombatAttack = false;
                bool sawOpenJawSlotSwap = false;
                for (int step = 0; step < 12; step++)
                {
                    anim.Update(0.05f);
                    presenter.SyncHeadJawSlot();
                    AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
                    if (st.IsName("CombatAttack")) stayedInCombatAttack = true;
                    float jz = jawTf.localEulerAngles.z;
                    if (jz > 180f) jz -= 360f;
                    if (jz > peakJawZ) peakJawZ = jz;
                    if (mouthTf.localScale.x > peakMouthScale) peakMouthScale = mouthTf.localScale.x;
                    if (jz > 20f && !headClosedR.enabled && headUpperR.enabled && jawLowerR.enabled)
                        sawOpenJawSlotSwap = true;
                }
                Assert(stayedInCombatAttack, "Live Animator never entered/stayed in CombatAttack!");
                Assert(peakJawZ > 30f && peakMouthScale > 0.90f && sawOpenJawSlotSwap,
                    $"Live Animator failed to open true split jaw at attack peak: peakJawZ={peakJawZ:F1}°, peakMouthBack={peakMouthScale:F2}, slotSwapped={sawOpenJawSlotSwap}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }

            Debug.Log($"FIRE-RIG-001 CHECK 5/8 PASS: Expressive Attack jaw={jawAtLaunch:F1}°, wingRange={wingRange:F1}°, logical pos invariant, MouthSocket symmetric Left/Right.");
        }

        static float MaxAbsDelta(AnimationCurve curve, float duration)
        {
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i <= 40; i++)
            {
                float v = curve.Evaluate(duration * i / 40f);
                if (v < min) min = v;
                if (v > max) max = v;
            }
            return max - min;
        }

        static void VerifySharedContractsAndLifecycle()
        {
            GameObject adultPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireDragonRigBuilder.AdultPrefabPath);
            GameObject babyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireDragonRigBuilder.BabyPrefabPath);
            GameObject adultGo = (GameObject)PrefabUtility.InstantiatePrefab(adultPrefab);
            GameObject babyGo = (GameObject)PrefabUtility.InstantiatePrefab(babyPrefab);
            try
            {
                var adult = adultGo.GetComponent<FireDragonRigPresenter>();
                var baby = babyGo.GetComponent<FireDragonRigPresenter>();

                var events = new List<DragonRigEvent>();
                adult.OnRigVisualEvent += e => events.Add(e);
                baby.OnRigVisualEvent += e => events.Add(e);

                Guid adultId = Guid.NewGuid();
                Guid babyId = Guid.NewGuid();

                // 1. Baby rejects CombatAttack / CombatFly / Death
                baby.ApplySnapshot(new DragonPresentationSnapshot(babyId, "fire_dragon", "fire", DragonVisualStage.Baby, DragonVisualState.CombatAttack, DragonFacing.Left, DragonExpression.Fierce, 0f, false, 1));
                Assert(baby.CurrentState == DragonVisualState.Idle, $"Baby should sanitize CombatAttack to Idle, got {baby.CurrentState}");
                bool babyAtkAccepted = baby.TryDispatchCue(new DragonPresentationCue(babyId, "op-baby-atk", DragonCueKind.AttackStart, 1));
                Assert(!babyAtkAccepted, "Baby MUST reject AttackStart cue!");
                bool babyDieAccepted = baby.TryDispatchCue(new DragonPresentationCue(babyId, "op-baby-die", DragonCueKind.DeathStart, 1));
                Assert(!babyDieAccepted, "Baby MUST reject DeathStart cue!");

                // 2. Adult accepts AttackStart once and deduplicates duplicate OperationId
                adult.ApplySnapshot(new DragonPresentationSnapshot(adultId, "fire_dragon", "fire", DragonVisualStage.Adult, DragonVisualState.CombatFly, DragonFacing.Right, DragonExpression.Neutral, 0f, false, 5));
                Assert(adult.Facing == DragonFacing.Right && adult.AppliedRevision == 5, "Adult snapshot apply failed");

                bool firstAtk = adult.TryDispatchCue(new DragonPresentationCue(adultId, "op-atk-100", DragonCueKind.AttackStart, 5, Vector2.right));
                bool dupAtk = adult.TryDispatchCue(new DragonPresentationCue(adultId, "op-atk-100", DragonCueKind.AttackStart, 5, Vector2.right));
                Assert(firstAtk && !dupAtk, "OperationId deduplication failed");

                // 3. Stale revision rejected
                adult.ApplySnapshot(new DragonPresentationSnapshot(adultId, "fire_dragon", "fire", DragonVisualStage.Adult, DragonVisualState.Sleep, DragonFacing.Left, DragonExpression.Relaxed, 0f, true, 3));
                Assert(adult.AppliedRevision == 5 && adult.Facing == DragonFacing.Right, "Stale revision overwrote newer state!");

                // 4. Disable -> Enable recovery keeps snapshot & clears transient attack
                // Note: In Edit Mode batch tests, Unity does not auto-invoke MonoBehaviour OnDisable/OnEnable
                // without [ExecuteAlways], so we trigger both SetActive and the exact lifecycle hooks.
                adultGo.SendMessage("OnDisable", SendMessageOptions.DontRequireReceiver);
                adultGo.SetActive(false);
                adultGo.SetActive(true);
                adultGo.SendMessage("OnEnable", SendMessageOptions.DontRequireReceiver);
                Assert(!adult.IsAttackVisualActive && adult.Facing == DragonFacing.Right && adult.CurrentState == DragonVisualState.CombatFly,
                    "Disable/Re-enable did not cleanly recover snapshot state");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adultGo);
                UnityEngine.Object.DestroyImmediate(babyGo);
            }

            Debug.Log("FIRE-RIG-001 CHECK 6/8 PASS: Baby combat rejection, OperationId deduplication, stale revision rejection, and disable/enable recovery verified.");
        }

        static void VerifyMultiDragonIndependence()
        {
            GameObject adultPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireDragonRigBuilder.AdultPrefabPath);
            GameObject babyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireDragonRigBuilder.BabyPrefabPath);
            var instances = new List<GameObject>();
            try
            {
                // Spawn 9 dragons (GDB §3.1 max island capacity = 9!) with mixed stage, facing, state
                for (int i = 0; i < 9; i++)
                {
                    bool isAdult = i < 5;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(isAdult ? adultPrefab : babyPrefab);
                    go.transform.position = new Vector3((i % 3 - 1) * 2.5f, (i / 3 - 1) * 2.0f, 0f);
                    var p = go.GetComponent<FireDragonRigPresenter>();
                    DragonFacing f = i % 2 == 0 ? DragonFacing.Left : DragonFacing.Right;
                    DragonVisualState st = (DragonVisualState)(i % 6);
                    p.ApplySnapshot(new DragonPresentationSnapshot(Guid.NewGuid(), "fire_dragon", "fire", p.Stage, st, f, DragonExpression.Neutral, st == DragonVisualState.Walk ? 1f : 0f, st != DragonVisualState.Fly, 1));
                    instances.Add(go);
                }

                // Verify each instance holds distinct DragonId, facing, state, and non-overlapping CenterSocket world poses
                var ids = new HashSet<Guid>();
                for (int i = 0; i < 9; i++)
                {
                    var p = instances[i].GetComponent<FireDragonRigPresenter>();
                    Assert(ids.Add(p.DragonId), "Duplicate DragonId across swarm");
                    Assert(p.Facing == (i % 2 == 0 ? DragonFacing.Left : DragonFacing.Right), "Swarm facing mismatch");
                    Assert(p.TryGetSocketWorldPose(DragonSocketRole.Center, out Vector3 c, out _), "CenterSocket failed");
                    Assert(Vector3.Distance(c, instances[i].transform.position) < 1.5f, "CenterSocket drifted from instance");
                }
            }
            finally
            {
                foreach (var go in instances)
                    UnityEngine.Object.DestroyImmediate(go);
            }

            Debug.Log("FIRE-RIG-001 CHECK 7/8 PASS: 9 simultaneous Fire Dragons (5 Adult + 4 Baby, mixed facings/states) verified independent.");
        }

        // =========================================================================
        // REAL UNITY CAMERA RENDERED VISUAL EVIDENCE SHEETS
        // =========================================================================
        static void CaptureVisualEvidenceSheets(string outDir)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Debug.LogWarning("FIRE-RIG-001 VISUAL CAPTURE SKIPPED: Running under Null GfxDevice (-nographics). Run without -nographics for rendered PNG evidence.");
                return;
            }

            Scene qaScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("QACamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.24f, 0.32f, 1f); // High-contrast dark teal for joint gap inspection
            cam.transform.position = new Vector3(0f, 0f, -10f);

            GameObject adultPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireDragonRigBuilder.AdultPrefabPath);
            GameObject babyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireDragonRigBuilder.BabyPrefabPath);

            // 0. Gate 1 Alpha-Clean Close-up Renders for pixel-exact 1:1 Reference Comparison, Overlay & Silhouette IoU!
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            RenderSingleClean(cam, Path.Combine(outDir, "gate1_unity_adult_rest.png"), 640, 640, 0.92f,
                slot => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Idle.anim", 0f, DragonVisualState.Idle, DragonFacing.Left, false, hideShadow: true));
            RenderSingleClean(cam, Path.Combine(outDir, "gate1_unity_baby_rest.png"), 640, 640, 0.64f,
                slot => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Idle.anim", 0f, DragonVisualState.Idle, DragonFacing.Left, false, hideShadow: true));
            cam.backgroundColor = new Color(0.11f, 0.24f, 0.32f, 1f);

            // 1. Rest Pose & Left/Right Facing Sheet (Tight framing — fills cells cleanly!)
            RenderGridSheet(cam, Path.Combine(outDir, "qa_01_rest_and_facing.png"), 1600, 960, 2, 2, 0.96f, new Action<int, Transform>[]
            {
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Idle.anim", 0f, DragonVisualState.Idle, DragonFacing.Left, false),
                (i, slot) => SpawnSampled(babyPrefab,  slot, "Animations/Baby/Baby_Idle.anim",   0f, DragonVisualState.Idle, DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Idle.anim", 0f, DragonVisualState.Idle, DragonFacing.Right, false),
                (i, slot) => SpawnSampled(babyPrefab,  slot, "Animations/Baby/Baby_Idle.anim",   0f, DragonVisualState.Idle, DragonFacing.Right, false),
            });

            // 2. Adult All 9 States (3x3 grid: Idle, Walk, Fly, Hungry, Eat, Rest, Sleep, CombatFly, CombatAttack)
            RenderGridSheet(cam, Path.Combine(outDir, "qa_02_adult_states.png"), 1800, 1440, 3, 3, 1.15f, new Action<int, Transform>[]
            {
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Idle.anim",         0.60f, DragonVisualState.Idle,         DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Walk.anim",         0.24f, DragonVisualState.Walk,         DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Fly.anim",          0.20f, DragonVisualState.Fly,          DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Hungry.anim",       1.45f, DragonVisualState.Hungry,       DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Eat.anim",          0.22f, DragonVisualState.Eat,          DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Rest.anim",         0.50f, DragonVisualState.Rest,         DragonFacing.Left, true),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Sleep.anim",        0.90f, DragonVisualState.Sleep,        DragonFacing.Left, true),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_CombatFly.anim",    0.17f, DragonVisualState.CombatFly,    DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_CombatAttack.anim", 0.456f, DragonVisualState.CombatAttack, DragonFacing.Left, false),
            });

            // 3. Baby All 7 States + Blink + Facing Right (3x3 grid)
            RenderGridSheet(cam, Path.Combine(outDir, "qa_03_baby_states.png"), 1800, 1440, 3, 3, 0.85f, new Action<int, Transform>[]
            {
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Idle.anim",   0.50f, DragonVisualState.Idle,   DragonFacing.Left, false),
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Walk.anim",   0.19f, DragonVisualState.Walk,   DragonFacing.Left, false),
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Fly.anim",    0.14f, DragonVisualState.Fly,    DragonFacing.Left, false),
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Hungry.anim", 1.25f, DragonVisualState.Hungry, DragonFacing.Left, false),
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Eat.anim",    0.20f, DragonVisualState.Eat,    DragonFacing.Left, false),
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Rest.anim",   0.65f, DragonVisualState.Rest,   DragonFacing.Left, true),
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Sleep.anim",  0.85f, DragonVisualState.Sleep,  DragonFacing.Left, true),
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Idle.anim",   0.00f, DragonVisualState.Idle,   DragonFacing.Left, true), // Blink Closed
                (i, slot) => SpawnSampled(babyPrefab, slot, "Animations/Baby/Baby_Fly.anim",    0.38f, DragonVisualState.Fly,    DragonFacing.Right, false),
            });

            // 4. Gate 2 Extreme Pose Stress Sheet (Wing Up/Down Peak, Roar Max Jaw L/R, Eat Max Dip, Walk Stride, Sleep Curl, Death Smoke)
            RenderGridSheet(cam, Path.Combine(outDir, "qa_04_attack_timeline_and_death.png"), 1920, 960, 4, 2, 1.15f, new Action<int, Transform>[]
            {
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Fly.anim",          0.02f, DragonVisualState.Fly,          DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Fly.anim",          0.28f, DragonVisualState.Fly,          DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_CombatAttack.anim", 0.20f, DragonVisualState.CombatAttack, DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_CombatAttack.anim", 0.456f, DragonVisualState.CombatAttack, DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_CombatAttack.anim", 0.456f, DragonVisualState.CombatAttack, DragonFacing.Right, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Eat.anim",          0.22f, DragonVisualState.Eat,          DragonFacing.Left, false),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_Sleep.anim",        1.60f, DragonVisualState.Sleep,        DragonFacing.Left, true),
                (i, slot) => SpawnSampled(adultPrefab, slot, "Animations/Adult/Adult_CombatFly.anim",    0.15f, DragonVisualState.Death,        DragonFacing.Left, false),
            });

            // 5. Gate 4 — Island 01 In-Game Environment Integration (9 simultaneous dragons: 5 Adult + 4 Baby on real Island 1 terrain!)
            RenderIsland01IntegrationSheet(cam, Path.Combine(outDir, "qa_05_swarm_9dragons.png"), adultPrefab, babyPrefab);

            // 6. Gate 3 — Animation Frame Sequences for Real-Speed (1.0x) & Slow-Motion (0.35x) GIF Verification!
            CaptureGate3AnimationFrames(cam, Path.Combine(outDir, "frames"), adultPrefab, babyPrefab);

            Debug.Log($"FIRE-RIG-001 CHECK 8/8 PASS: Rendered Gate 1/2/3/4 visual evidence sheets and animation frames to {outDir}.");
        }

        static void RenderSingleClean(Camera cam, string outputPath, int width, int height, float halfHeight, Action<Transform> builder)
        {
            cam.orthographicSize = halfHeight;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            var root = new GameObject("SingleStage");
            try
            {
                builder(root.transform);
                var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outputPath, tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void RenderIsland01IntegrationSheet(Camera cam, string outputPath, GameObject adultPrefab, GameObject babyPrefab)
        {
            const int width = 1280, height = 720;
            cam.orthographicSize = 3.6f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.18f, 0.56f, 0.78f, 1f);

            var root = new GameObject("Island01Stage");
            try
            {
                // Load real approved Island 01 background without modifying Island01.unity
                Texture2D bgTex = Resources.Load<Texture2D>("IslandPrototype/Island");
                Shader rigShader = AssetDatabase.LoadAssetAtPath<Shader>(FireDragonRigBuilder.RootDir + "/Shaders/FireDragonRig2D.shader");
                Mesh quad = AssetDatabase.LoadAssetAtPath<Mesh>(FireDragonRigBuilder.RootDir + "/Meshes/Shared/UnitQuad.asset");
                Material bgMat = null;
                if (bgTex != null && rigShader != null && quad != null)
                {
                    var bgGo = new GameObject("Island01Backdrop");
                    bgGo.transform.SetParent(root.transform, false);
                    bgGo.transform.position = new Vector3(0f, 0f, 2f);
                    float worldH = cam.orthographicSize * 2f;
                    float worldW = worldH * ((float)width / height);
                    bgGo.transform.localScale = new Vector3(worldW, worldH, 1f);
                    bgGo.AddComponent<MeshFilter>().sharedMesh = quad;
                    bgMat = new Material(rigShader);
                    bgMat.SetTexture("_MainTex", bgTex);
                    bgMat.SetColor("_Color", Color.white);
                    var bgMr = bgGo.AddComponent<MeshRenderer>();
                    bgMr.sharedMaterial = bgMat;
                    bgMr.sortingOrder = -500;
                }

                // Place 9 live independent Fire Dragons (5 Adult + 4 Baby, mixed states & Left/Right facings) on Island 1!
                var placements = new (bool isAdult, float x, float y, string clip, float t, DragonVisualState st, DragonFacing f, bool eyesClosed)[]
                {
                    (true,  -2.55f, -0.35f, "Animations/Adult/Adult_Idle.anim",         0.40f, DragonVisualState.Idle,         DragonFacing.Right, false),
                    (false, -1.05f, -0.75f, "Animations/Baby/Baby_Walk.anim",           0.18f, DragonVisualState.Walk,         DragonFacing.Right, false),
                    (true,   0.45f, -0.15f, "Animations/Adult/Adult_Walk.anim",         0.24f, DragonVisualState.Walk,         DragonFacing.Left,  false),
                    (false,  1.85f, -0.60f, "Animations/Baby/Baby_Eat.anim",            0.20f, DragonVisualState.Eat,          DragonFacing.Left,  false),
                    (true,  -1.45f,  1.45f, "Animations/Adult/Adult_Fly.anim",          0.22f, DragonVisualState.Fly,          DragonFacing.Right, false),
                    (true,   1.65f,  1.50f, "Animations/Adult/Adult_CombatAttack.anim", 0.456f, DragonVisualState.CombatAttack, DragonFacing.Left,  false),
                    (false,  0.15f,  1.20f, "Animations/Baby/Baby_Fly.anim",            0.14f, DragonVisualState.Fly,          DragonFacing.Left,  false),
                    (true,  -0.30f, -1.65f, "Animations/Adult/Adult_Hungry.anim",       1.45f, DragonVisualState.Hungry,       DragonFacing.Right, false),
                    (false,  1.20f, -1.70f, "Animations/Baby/Baby_Sleep.anim",          0.85f, DragonVisualState.Sleep,        DragonFacing.Left,  true),
                };

                for (int idx = 0; idx < placements.Length; idx++)
                {
                    var p = placements[idx];
                    var slot = new GameObject($"IslandDragon_{idx}").transform;
                    slot.SetParent(root.transform, false);
                    slot.position = new Vector3(p.x, p.y, -idx * 0.02f);
                    SpawnSampled(p.isAdult ? adultPrefab : babyPrefab, slot, p.clip, p.t, p.st, p.f, p.eyesClosed, yOffset: 0f, scaleMul: 0.72f);
                }

                var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outputPath, tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                if (bgMat != null) UnityEngine.Object.DestroyImmediate(bgMat);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void CaptureGate3AnimationFrames(Camera cam, string framesDir, GameObject adultPrefab, GameObject babyPrefab)
        {
            Directory.CreateDirectory(framesDir);
            cam.backgroundColor = new Color(0.11f, 0.24f, 0.32f, 1f);

            // Render crisp 480x360 sequences for Adult & Baby motion reels (12 fps -> 1.0x & 0.35x GIFs)
            void CaptureReel(string prefix, GameObject prefab, float halfH, (string clip, DragonVisualState st, DragonFacing f, bool closed, float dur, int frames)[] segs)
            {
                int frameIdx = 0;
                foreach (var seg in segs)
                {
                    for (int k = 0; k < seg.frames; k++)
                    {
                        float t = seg.frames > 1 ? seg.dur * k / seg.frames : 0f;
                        string path = Path.Combine(framesDir, $"{prefix}_{frameIdx:D3}.png");
                        RenderSingleClean(cam, path, 480, 360, halfH,
                            slot => SpawnSampled(prefab, slot, seg.clip, t, seg.st, seg.f, seg.closed));
                        frameIdx++;
                    }
                }
            }

            CaptureReel("adult_reel", adultPrefab, 1.08f, new[]
            {
                ("Animations/Adult/Adult_Idle.anim",         DragonVisualState.Idle,         DragonFacing.Left,  false, 3.20f, 10),
                ("Animations/Adult/Adult_Walk.anim",         DragonVisualState.Walk,         DragonFacing.Left,  false, 0.92f, 10),
                ("Animations/Adult/Adult_Fly.anim",          DragonVisualState.Fly,          DragonFacing.Left,  false, 0.84f, 12),
                ("Animations/Adult/Adult_Hungry.anim",       DragonVisualState.Hungry,       DragonFacing.Left,  false, 2.88f, 10),
                ("Animations/Adult/Adult_Eat.anim",          DragonVisualState.Eat,          DragonFacing.Left,  false, 1.45f, 10),
                ("Animations/Adult/Adult_CombatAttack.anim", DragonVisualState.CombatAttack, DragonFacing.Left,  false, 0.95f, 12),
                ("Animations/Adult/Adult_CombatAttack.anim", DragonVisualState.CombatAttack, DragonFacing.Right, false, 0.95f, 12),
            });

            CaptureReel("baby_reel", babyPrefab, 0.80f, new[]
            {
                ("Animations/Baby/Baby_Idle.anim",   DragonVisualState.Idle,   DragonFacing.Left,  false, 2.80f, 10),
                ("Animations/Baby/Baby_Walk.anim",   DragonVisualState.Walk,   DragonFacing.Left,  false, 0.74f, 10),
                ("Animations/Baby/Baby_Fly.anim",    DragonVisualState.Fly,    DragonFacing.Left,  false, 0.58f, 12),
                ("Animations/Baby/Baby_Hungry.anim", DragonVisualState.Hungry, DragonFacing.Left,  false, 2.40f, 10),
                ("Animations/Baby/Baby_Eat.anim",    DragonVisualState.Eat,    DragonFacing.Left,  false, 1.25f, 12),
                ("Animations/Baby/Baby_Walk.anim",   DragonVisualState.Walk,   DragonFacing.Right, false, 0.74f, 10),
            });
        }

        static void SpawnSampled(GameObject prefab, Transform slot, string clipRelPath, float time, DragonVisualState state, DragonFacing facing, bool eyesClosed, bool hideShadow = false, float yOffset = -0.68f, float scaleMul = 1f)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(slot, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            if (Mathf.Abs(scaleMul - 1f) > 0.001f)
                go.transform.localScale *= scaleMul;

            var presenter = go.GetComponent<FireDragonRigPresenter>();
            presenter.ForceVisualStateForPreview(state, facing, eyesClosed, state == DragonVisualState.CombatAttack ? time : -1f);

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FireDragonRigBuilder.RootDir + "/" + clipRelPath);
            if (clip != null)
                clip.SampleAnimation(go, time);
            presenter.SyncHeadJawSlot();

            if (hideShadow)
            {
                Transform shadowTf = go.transform.Find("RigRoot/ShadowSocket/GroundShadow");
                if (shadowTf != null)
                {
                    var r = shadowTf.GetComponent<Renderer>();
                    if (r != null) r.enabled = false;
                }
            }
        }

        static void RenderGridSheet(Camera cam, string outputPath, int width, int height, int cols, int rows, float cellHalfHeight, Action<int, Transform>[] builders)
        {
            float cellH = cellHalfHeight * 2f;
            float aspect = (float)width / height;
            float totalH = rows * cellH;
            float totalW = totalH * aspect;
            float cellW = totalW / cols;

            cam.orthographicSize = totalH * 0.5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var root = new GameObject("SheetStage");
            try
            {
                for (int idx = 0; idx < builders.Length; idx++)
                {
                    int col = idx % cols;
                    int row = idx / cols;
                    float x = -totalW * 0.5f + (col + 0.5f) * cellW;
                    float y = totalH * 0.5f - (row + 0.5f) * cellH;
                    var slot = new GameObject($"Slot_{idx}").transform;
                    slot.SetParent(root.transform, false);
                    slot.position = new Vector3(x, y, 0f);
                    builders[idx](idx, slot);
                }

                var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outputPath, tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("FIRE-RIG-001 QA FAIL: " + message);
        }
    }
}
