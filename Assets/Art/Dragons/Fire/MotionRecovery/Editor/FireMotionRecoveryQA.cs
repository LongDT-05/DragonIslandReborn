using System;
using System.IO;
using DragonIslandReborn.Contracts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DragonIslandReborn.Art.FireDragon.Editor
{
    public static class FireMotionRecoveryQA
    {
        const string Fire = "Assets/Art/Dragons/Fire/";
        const string Recovery = Fire + "MotionRecovery/";
        const string PreviewPath = Recovery + "FireMotionRecoveryPreview.unity";
        const string OriginalPreviewPath = Fire + "Scenes/FireDragonRigPreview.unity";

        [MenuItem("Dragon Island/Fire Dragon/Validate Motion Recovery")]
        public static void Validate()
        {
            ValidateSheets();
            ValidatePoseTiming();
            ValidateSmoothMotionProfile();
            ValidatePrefabs();
            Debug.Log("FIRE-MOTION-RECOVERY PASS 4/4");
        }

        public static void RunBatch()
        {
            try
            {
                Validate();
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Batch-renders real Unity Camera A/B comparison frames (PR #27 legacy stepped vs
        /// Smooth 60fps Template) for Adult Fire Dragon across states and Left/Right facing.
        /// Set env var SMOOTH_QA_OUT_DIR before invoking in -batchmode.
        /// </summary>
        public static void CaptureComparisonBatch()
        {
            try
            {
                string outDir = Environment.GetEnvironmentVariable("SMOOTH_QA_OUT_DIR");
                if (string.IsNullOrEmpty(outDir))
                    outDir = Path.Combine(Path.GetTempPath(), "FireDragonSmoothQA");
                Directory.CreateDirectory(outDir);

                Validate();
                RenderComparisonSuite(outDir);
                Debug.Log($"FIRE-MOTION-SMOOTH CAPTURE PASS -> {outDir}");
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Dragon Island/Fire Dragon/Open Motion Recovery Preview")]
        public static void OpenPreview()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var adultPrefab = EnsurePrefab("Adult");
            var babyPrefab = EnsurePrefab("Baby");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PreviewPath) != null)
            {
                EditorSceneManager.OpenScene(PreviewPath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(OriginalPreviewPath);
            var controller = Object.FindFirstObjectByType<FireDragonRigPreviewController>();
            Require(controller != null, "Missing original preview controller.");
            var serial = new SerializedObject(controller);
            var adultSource = (FireDragonRigPresenter)serial.FindProperty("adultPresenter").objectReferenceValue;
            var babySource = (FireDragonRigPresenter)serial.FindProperty("babyPresenter").objectReferenceValue;
            var adult = Replace(adultSource, adultPrefab, scene);
            var baby = Replace(babySource, babyPrefab, scene);
            var material = (Material)serial.FindProperty("fireballMaterial").objectReferenceValue;
            var mesh = (Mesh)serial.FindProperty("fireballMesh").objectReferenceValue;
            controller.ConfigurePreview(adult, baby, adultPrefab, babyPrefab, material, mesh);
            Require(EditorSceneManager.SaveScene(scene, PreviewPath, true), "Cannot write recovery preview.");
            // Reopening discards only these temporary changes to the original preview.
            EditorSceneManager.OpenScene(PreviewPath);
        }

        [MenuItem("Dragon Island/Fire Dragon/Rebuild Motion Recovery Prefab Variants")]
        public static void RebuildVariants() => Validate();

        static GameObject EnsurePrefab(string stage)
        {
            string path = PrefabPath(stage);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (HasRecoveryBinding(asset, stage)) return asset;

            var original = AssetDatabase.LoadAssetAtPath<GameObject>(Fire + "Prefabs/FireDragon" + stage + ".prefab");
            Require(original != null, "Missing v8 prefab for " + stage);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(original);
            try
            {
                instance.name = "FireDragon" + stage + "Motion";
                instance.AddComponent<FireMotionRecoveryVisual>();
                PrefabUtility.SaveAsPrefabAsset(instance, path, out bool saved);
                Require(saved, $"Unity could not repair {path}.");
            }
            finally { Object.DestroyImmediate(instance); }

            asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(HasRecoveryBinding(asset, stage), $"Invalid Fire Dragon {stage} recovery prefab at {path}.");
            Debug.Log($"FIRE-MOTION-RECOVERY repaired {stage} prefab.");
            return asset;
        }

        static FireDragonRigPresenter Replace(FireDragonRigPresenter previous, GameObject prefab, Scene scene)
        {
            Require(previous != null, "Missing preview instance to replace.");
            var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            replacement.transform.SetPositionAndRotation(previous.transform.position, previous.transform.rotation);
            Object.DestroyImmediate(previous.gameObject);
            return replacement.GetComponent<FireDragonRigPresenter>();
        }

        static void ValidateSheets()
        {
            string[] actions = { "idle", "walk", "fly", "hungry", "eat", "sleep", "rest", "blink", "attack" };
            foreach (string prefix in new[] { "adult_", "baby_" })
            {
                foreach (string action in actions)
                {
                    if ((prefix == "baby_" && action == "attack")
                        || (prefix == "adult_" && (action == "rest" || action == "blink"))) continue;
                    string name = prefix + action;
                    var clip = FireMotionSheet.Find(name);
                    Require(clip != null && clip.Duration > 0, $"Missing timing for {name}.");
                    float start = 0f;
                    foreach (float end in clip.ends)
                    {
                        Require(end > start && FireMotionSheet.Sample(name, (end + start) * .5f) != null,
                            $"Invalid frame binding for {name} at {start}.");
                        start = end;
                    }
                }
            }
            foreach (string effect in new[] { "fx_bolt", "fx_hit", "fx_hungry" })
                Require(FireMotionSheet.Sample(effect, 0f) != null, "Missing VFX " + effect);
            Require(FireMotionSheet.Sample("adult_attack", FireMotionSheet.Release).name == "adult_attack_4",
                "Launch does not bind to the source open-jaw pose.");
            Debug.Log("FIRE-MOTION-RECOVERY SHEETS PASS");
        }

        static void ValidatePoseTiming()
        {
            foreach (string name in new[] { "adult_walk", "adult_fly", "adult_hungry", "baby_walk", "baby_fly" })
            {
                var clip = FireMotionSheet.Find(name);
                Require(clip.Frame(clip.ends[0] * .5f) == clip.order[0]
                    && clip.Frame(clip.ends[0]) == clip.order[1]
                    && clip.Frame(clip.Duration) == clip.order[0], $"{name} source timing or loop changed.");
            }

            var attack = FireMotionSheet.Find("adult_attack");
            Require(attack.Frame(FireMotionSheet.Release) == 3
                && attack.Frame(attack.Duration + .2f) == attack.order[attack.order.Length - 1],
                "Preserve the launch and final pose.");
            Debug.Log("FIRE-MOTION-RECOVERY POSE TIMING PASS");
        }

        static void ValidateSmoothMotionProfile()
        {
            var adultProfile = DragonPoseMotionProfile.CreateDefault(DragonVisualStage.Adult);
            var babyProfile = DragonPoseMotionProfile.CreateDefault(DragonVisualStage.Baby);

            // Walk: strictly non-negative bounce (paws never clip below ground) + continuous shear
            float maxWalkY = 0f, maxWalkShear = 0f;
            for (int i = 0; i < 40; i++)
            {
                float t = i * (0.76f / 40f);
                var s = adultProfile.Evaluate(DragonVisualState.Walk, t, t, 0.76f, FireMotionSheet.Release);
                Require(s.GroundLocked && s.BodyOffset.y >= -0.0001f, "Walk bounce must never clip below ground.");
                maxWalkY = Mathf.Max(maxWalkY, s.BodyOffset.y);
                maxWalkShear = Mathf.Max(maxWalkShear, Mathf.Abs(s.ShearX));
            }
            Require(maxWalkY > 0.025f && maxWalkShear > 0.025f, "Walk smooth gait arc/lean too weak.");

            // Fly: substantial aerodynamic vertical thrust & pitch swing
            float minFlyY = float.MaxValue, maxFlyY = float.MinValue, minPitch = float.MaxValue, maxPitch = float.MinValue;
            for (int i = 0; i < 40; i++)
            {
                float t = i * (0.85f / 40f);
                var s = adultProfile.Evaluate(DragonVisualState.Fly, t, t, 0.85f, FireMotionSheet.Release);
                Require(!s.GroundLocked, "Fly must be aerial.");
                minFlyY = Mathf.Min(minFlyY, s.BodyOffset.y);
                maxFlyY = Mathf.Max(maxFlyY, s.BodyOffset.y);
                minPitch = Mathf.Min(minPitch, s.PitchDeg);
                maxPitch = Mathf.Max(maxPitch, s.PitchDeg);
            }
            Require((maxFlyY - minFlyY) > 0.08f && (maxPitch - minPitch) > 6f, "Fly aerodynamic lift/pitch range insufficient.");

            // Rest & Sleep: must actively breathe continuously
            float restMin = float.MaxValue, restMax = float.MinValue;
            float sleepMin = float.MaxValue, sleepMax = float.MinValue;
            for (int i = 0; i < 32; i++)
            {
                float t = 2.0f + i * 0.12f;
                var r = adultProfile.Evaluate(DragonVisualState.Rest, 0.72f, t, 2.35f, FireMotionSheet.Release);
                var sl = adultProfile.Evaluate(DragonVisualState.Sleep, t, t, 2.35f, FireMotionSheet.Release);
                restMin = Mathf.Min(restMin, r.BreathY);
                restMax = Mathf.Max(restMax, r.BreathY);
                sleepMin = Mathf.Min(sleepMin, sl.BreathY);
                sleepMax = Mathf.Max(sleepMax, sl.BreathY);
            }
            Require((restMax - restMin) > 0.035f && (sleepMax - sleepMin) > 0.04f, "Rest/Sleep breathing must stay alive.");

            // CombatAttack: wind-up pull back + forward launch lunge near 0.60s
            var windup = adultProfile.Evaluate(DragonVisualState.CombatAttack, 0.36f, 0.36f, 1.32f, FireMotionSheet.Release);
            var launch = adultProfile.Evaluate(DragonVisualState.CombatAttack, FireMotionSheet.Release, FireMotionSheet.Release, 1.32f, FireMotionSheet.Release);
            Require(windup.BodyOffset.x > 0.02f && launch.BodyOffset.x < -0.025f, "CombatAttack must coil back then lunge forward at launch.");

            // Baby reuse check: profile evaluates cleanly for Baby states
            var babyWalk = babyProfile.Evaluate(DragonVisualState.Walk, 0.19f, 0.19f, 0.76f, FireMotionSheet.Release);
            Require(babyWalk.GroundLocked && babyWalk.BodyOffset.y >= 0f, "Reusable Baby smooth profile failed.");

            Debug.Log("FIRE-MOTION-RECOVERY SMOOTH PROFILE PASS");
        }

        static void ValidatePrefabs()
        {
            var adultObject = (GameObject)PrefabUtility.InstantiatePrefab(EnsurePrefab("Adult"));
            var babyObject = (GameObject)PrefabUtility.InstantiatePrefab(EnsurePrefab("Baby"));
            try
            {
                var adult = adultObject.GetComponent<FireDragonRigPresenter>();
                var baby = babyObject.GetComponent<FireDragonRigPresenter>();
                Require(adult != null && baby != null && adult.Stage == DragonVisualStage.Adult && baby.Stage == DragonVisualStage.Baby,
                    "Missing base presentation binding.");
                var recovery = adultObject.GetComponent<FireMotionRecoveryVisual>();
                Require(recovery != null && recovery.SmoothMotionEnabled, "Smooth motion must default to enabled.");

                adult.ForceVisualStateForPreview(DragonVisualState.Fly, DragonFacing.Left, attackSampleTime: .065f);
                var body = adultObject.GetComponentInChildren<DragonPoseMeshRenderer>();
                Require(body != null && body.name == "Body"
                    && body.CurrentSprite == FireMotionSheet.Sample("adult_fly", .065f)
                    && body.SharedMaterial != null && body.SharedMaterial.shader.name == "Sprites/Default",
                    "Fly must render the authored pose with the standard Sprites/Default shader.");

                // Ground-locked claws invariant: bottom row vertices stay locked when breathing in Idle
                adult.ForceVisualStateForPreview(DragonVisualState.Idle, DragonFacing.Left, attackSampleTime: 0.76f);
                var mf = body.GetComponent<MeshFilter>();
                var verts = mf.sharedMesh.vertices;
                float expectedBottomY = -body.CurrentSprite.pivot.y / body.CurrentSprite.pixelsPerUnit;
                for (int c = 0; c <= DragonPoseMeshRenderer.GridColumns; c++)
                    Require(Mathf.Abs(verts[c].y - expectedBottomY) < 0.0005f, "Ground-locked bottom vertices drifted.");

                adult.ForceVisualStateForPreview(DragonVisualState.Hungry, DragonFacing.Left, attackSampleTime: 1.32f);
                Require(body.CurrentSprite == FireMotionSheet.Sample("adult_hungry", 1.32f)
                    && body.SharedMaterial.shader.name == "Sprites/Default",
                    "Hungry must render its cleaned pose with the standard Sprites/Default shader.");

                // CombatAttack mirrored MouthSocket symmetry (Left vs Right)
                adult.ForceVisualStateForPreview(DragonVisualState.CombatAttack, DragonFacing.Left, attackSampleTime: FireMotionSheet.Release);
                Require(recovery.MotionAvailable && recovery.TryMouth(FireMotionSheet.Release, out _),
                    "Attack recovery pose or mouth is missing.");
                Require(adult.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 left, out Vector2 dirLeft)
                    && dirLeft.x < 0f, "Left launch direction.");
                adult.ForceVisualStateForPreview(DragonVisualState.CombatAttack, DragonFacing.Right, attackSampleTime: FireMotionSheet.Release);
                Require(adult.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 right, out Vector2 dirRight)
                    && dirRight.x > 0f && Mathf.Abs(left.y - right.y) < .001f
                    && Mathf.Abs((left.x + right.x) * .5f - adult.transform.position.x) < .001f, "Mirrored mouth.");

                // A/B legacy toggle check
                recovery.SmoothMotionEnabled = false;
                adult.ForceVisualStateForPreview(DragonVisualState.Idle, DragonFacing.Left, attackSampleTime: 0.76f);
                Require(Mathf.Abs(body.LastAppliedMotion.BreathY) < 0.0001f, "Legacy PR#27 toggle must disable smooth breath.");
                recovery.SmoothMotionEnabled = true;

                // Animator CPU skip when recovery active + full restore when recovery disabled
                var anim = adultObject.GetComponent<Animator>();
                Require(anim != null && !anim.enabled, "Redundant v8 Animator must pause while recovery renders.");
                recovery.enabled = false;
                adult.ForceVisualStateForPreview(DragonVisualState.Idle, DragonFacing.Left);
                Require(!recovery.MotionAvailable && anim.enabled, "Disabled recovery must restore v8 Animator.");
                foreach (var skin in adultObject.GetComponentsInChildren<SkinnedMeshRenderer>())
                    Require(!skin.forceRenderingOff, "Recovery did not restore the v8 renderer.");
                recovery.enabled = true;

                var id = Guid.NewGuid();
                adult.ApplySnapshot(Snapshot(id, DragonVisualStage.Adult, DragonVisualState.CombatFly, 3));
                int launches = 0;
                adult.OnRigVisualEvent += message => { if (message.Kind == DragonRigEventKind.AttackLaunchMarker) launches++; };
                Require(!adult.TryDispatchCue(new DragonPresentationCue(id, "stale", DragonCueKind.AttackStart, 2))
                    && adult.TryDispatchCue(new DragonPresentationCue(id, "attack-1", DragonCueKind.AttackStart, 3))
                    && adult.TryDispatchCue(new DragonPresentationCue(id, "attack-1", DragonCueKind.AttackLaunch, 3))
                    && !adult.TryDispatchCue(new DragonPresentationCue(id, "attack-1", DragonCueKind.AttackLaunch, 3))
                    && adult.TryDispatchCue(new DragonPresentationCue(id, "attack-1", DragonCueKind.AttackFinish, 3))
                    && launches == 1, "Attack lifecycle and replay rules.");
                adult.ApplySnapshot(Snapshot(id, DragonVisualStage.Adult, DragonVisualState.Death, 4));
                adult.ApplySnapshot(Snapshot(id, DragonVisualStage.Adult, DragonVisualState.Idle, 5));
                Require(adult.CurrentState == DragonVisualState.Idle && adult.AppliedRevision == 5, "Recovery from death snapshot.");
                baby.ApplySnapshot(Snapshot(id, DragonVisualStage.Baby, DragonVisualState.CombatAttack, 1));
                Require(baby.CurrentState == DragonVisualState.Idle && babyObject.GetComponent<FireMotionRecoveryVisual>().MotionAvailable
                    && !baby.TryDispatchCue(new DragonPresentationCue(id, "baby", DragonCueKind.AttackStart, 1)),
                    "Baby has an island pose and cannot attack.");
            }
            finally
            {
                Object.DestroyImmediate(adultObject);
                Object.DestroyImmediate(babyObject);
            }
            Debug.Log("FIRE-MOTION-RECOVERY VARIANTS PASS");
        }

        static void RenderComparisonSuite(string outDir)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("QACam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1.68f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.17f, 0.23f, 1f);
            cam.transform.position = new Vector3(0f, 1.08f, -10f);

            var adultAsset = EnsurePrefab("Adult");
            // Left = Legacy PR #27 (Smooth OFF), Right = Smooth 60fps Template (Smooth ON)
            var leftGo = (GameObject)PrefabUtility.InstantiatePrefab(adultAsset, scene);
            var rightGo = (GameObject)PrefabUtility.InstantiatePrefab(adultAsset, scene);
            leftGo.transform.position = new Vector3(-1.55f, 0f, 0f);
            rightGo.transform.position = new Vector3(1.55f, 0f, 0f);

            var leftPresenter = leftGo.GetComponent<FireDragonRigPresenter>();
            var rightPresenter = rightGo.GetComponent<FireDragonRigPresenter>();
            var leftVis = leftGo.GetComponent<FireMotionRecoveryVisual>();
            var rightVis = rightGo.GetComponent<FireMotionRecoveryVisual>();
            leftVis.SmoothMotionEnabled = false;
            rightVis.SmoothMotionEnabled = true;

            // Optional preview fireball bolt for CombatAttack launch frames
            var boltGo = new GameObject("QABolt");
            var boltSr = boltGo.AddComponent<SpriteRenderer>();
            boltSr.sortingOrder = 60;
            boltGo.SetActive(false);

            const int width = 960;
            const int height = 460;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            cam.targetTexture = rt;

            void CaptureTo(string filename)
            {
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, filename), tex.EncodeToPNG());
            }

            // Gate 1: Static Idle t=0 exact silhouette check (transparent background on single dragon)
            leftGo.SetActive(false);
            rightGo.transform.position = Vector3.zero;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            rightPresenter.ForceVisualStateForPreview(DragonVisualState.Idle, DragonFacing.Left, attackSampleTime: 0f);
            Require(rightVis.MotionAvailable, "MotionRecovery visual must be active during Gate 1 render.");
            CaptureTo("gate1_adult_smooth_t0_alpha.png");

            // Restore side-by-side layout on dark teal QA backdrop
            leftGo.SetActive(true);
            rightGo.transform.position = new Vector3(1.55f, 0f, 0f);
            cam.backgroundColor = new Color(0.08f, 0.17f, 0.23f, 1f);

            // Gate 2: Keyframe showcase (Idle, Walk, Fly downstroke, Eat chew, Rest, Sleep, Attack launch Left & Right)
            (string tag, DragonVisualState st, DragonFacing face, float t)[] stills =
            {
                ("still_01_idle_breath", DragonVisualState.Idle, DragonFacing.Left, 0.76f),
                ("still_02_walk_stride", DragonVisualState.Walk, DragonFacing.Left, 0.19f),
                ("still_03_fly_downstroke", DragonVisualState.Fly, DragonFacing.Left, 0.36f),
                ("still_04_eat_chew", DragonVisualState.Eat, DragonFacing.Left, 1.56f),
                ("still_05_rest_breath", DragonVisualState.Rest, DragonFacing.Left, 0.80f),
                ("still_06_sleep_breath", DragonVisualState.Sleep, DragonFacing.Left, 2.55f),
                ("still_07_attack_windup", DragonVisualState.CombatAttack, DragonFacing.Left, 0.34f),
                ("still_08_attack_launch_L", DragonVisualState.CombatAttack, DragonFacing.Left, 0.60f),
                ("still_09_attack_launch_R", DragonVisualState.CombatAttack, DragonFacing.Right, 0.60f),
            };
            foreach (var item in stills)
            {
                leftPresenter.ForceVisualStateForPreview(item.st, item.face, attackSampleTime: item.t);
                rightPresenter.ForceVisualStateForPreview(item.st, item.face, attackSampleTime: item.t);
                boltGo.SetActive(item.st == DragonVisualState.CombatAttack && Mathf.Abs(item.t - 0.60f) < 0.05f);
                if (boltGo.activeSelf && rightPresenter.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 mp, out Vector2 mf))
                    FireMotionProjectileVisual.Present(boltSr, mp + new Vector3(mf.x * 0.22f, mf.y * 0.22f, -0.05f), mf, 0.04f, false);
                CaptureTo(item.tag + ".png");
            }
            boltGo.SetActive(false);

            // Gate 3: Smooth 24fps side-by-side motion reel (Walk, Fly, Attack, Idle/Rest/Eat, Right-facing Fly)
            (string seg, DragonVisualState st, DragonFacing face, float dur, int frames)[] reel =
            {
                ("walk_L", DragonVisualState.Walk, DragonFacing.Left, 1.52f, 36),
                ("fly_L", DragonVisualState.Fly, DragonFacing.Left, 1.70f, 40),
                ("attack_L", DragonVisualState.CombatAttack, DragonFacing.Left, 1.32f, 32),
                ("eat_L", DragonVisualState.Eat, DragonFacing.Left, 2.55f, 36),
                ("rest_L", DragonVisualState.Rest, DragonFacing.Left, 1.60f, 24),
                ("fly_R", DragonVisualState.Fly, DragonFacing.Right, 1.28f, 30),
            };

            int frameIdx = 0;
            foreach (var seg in reel)
            {
                // Run realistic Play Mode stepping with dt = dur / frames so critically-damped springs & pose impulses show naturally!
                float dt = seg.dur / seg.frames;
                leftVis.ResetPhase();
                rightVis.ResetPhase();
                var snapIdL = Guid.Parse("11111111-1111-1111-1111-111111111111");
                var snapIdR = Guid.Parse("22222222-2222-2222-2222-222222222222");
                if (seg.st == DragonVisualState.CombatAttack)
                {
                    leftPresenter.ApplySnapshot(Snapshot(snapIdL, DragonVisualStage.Adult, DragonVisualState.CombatFly, 10 + frameIdx, seg.face));
                    rightPresenter.ApplySnapshot(Snapshot(snapIdR, DragonVisualStage.Adult, DragonVisualState.CombatFly, 10 + frameIdx, seg.face));
                    leftPresenter.TryDispatchCue(new DragonPresentationCue(snapIdL, "qa-atk-" + frameIdx, DragonCueKind.AttackStart, 10 + frameIdx));
                    rightPresenter.TryDispatchCue(new DragonPresentationCue(snapIdR, "qa-atk-" + frameIdx, DragonCueKind.AttackStart, 10 + frameIdx));
                }
                else
                {
                    leftPresenter.ApplySnapshot(Snapshot(snapIdL, DragonVisualStage.Adult, seg.st, 10 + frameIdx, seg.face));
                    rightPresenter.ApplySnapshot(Snapshot(snapIdR, DragonVisualStage.Adult, seg.st, 10 + frameIdx, seg.face));
                }

                for (int f = 0; f < seg.frames; f++)
                {
                    float t = f * dt;
                    // Step internal visual clock identically to Play Mode Update(dt)
                    leftPresenter.ForceVisualStateForPreview(seg.st, seg.face, attackSampleTime: t);
                    rightPresenter.ForceVisualStateForPreview(seg.st, seg.face, attackSampleTime: t);

                    bool showBolt = seg.st == DragonVisualState.CombatAttack && t >= 0.60f && t < 1.05f;
                    boltGo.SetActive(showBolt);
                    if (showBolt && rightPresenter.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 mp, out Vector2 mf))
                    {
                        float age = t - 0.60f;
                        FireMotionProjectileVisual.Present(boltSr, mp + new Vector3(mf.x * (0.15f + age * 2.8f), 0f, -0.05f), mf, age, false);
                    }

                    CaptureTo($"reel_{frameIdx:D3}_{seg.seg}.png");
                    frameIdx++;
                }
            }

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(boltGo);
            Object.DestroyImmediate(leftGo);
            Object.DestroyImmediate(rightGo);
            Object.DestroyImmediate(camGo);
        }

        static DragonPresentationSnapshot Snapshot(Guid id, DragonVisualStage stage, DragonVisualState state, long revision, DragonFacing facing = DragonFacing.Left) =>
            new DragonPresentationSnapshot(id, FireDragonSpeciesContract.SpeciesId, FireDragonSpeciesContract.ElementId,
                stage, state, facing, DragonExpression.Neutral, state == DragonVisualState.Walk ? 1f : 0f,
                state != DragonVisualState.Fly && state != DragonVisualState.CombatFly && state != DragonVisualState.CombatAttack, revision);

        static bool HasRecoveryBinding(GameObject asset, string stage)
        {
            if (asset == null || !PrefabUtility.IsPartOfPrefabAsset(asset)
                || !asset.TryGetComponent(out FireMotionRecoveryVisual recovery) || !recovery.enabled
                || !asset.TryGetComponent(out FireDragonRigPresenter presenter)
                || !asset.TryGetComponent(out Animator animator) || animator.runtimeAnimatorController == null)
                return false;

            var expectedStage = stage == "Adult" ? DragonVisualStage.Adult : DragonVisualStage.Baby;
            return presenter.Stage == expectedStage;
        }

        static string PrefabPath(string stage) => Recovery + "Prefabs/FireDragon" + stage + "Motion.prefab";

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
