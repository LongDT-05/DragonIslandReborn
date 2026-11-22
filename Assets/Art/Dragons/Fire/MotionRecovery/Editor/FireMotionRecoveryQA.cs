using System;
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
            ValidateSmoothTiming();
            ValidatePrefabs();
            Debug.Log("FIRE-MOTION-RECOVERY PASS 3/3");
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

        static void ValidateSmoothTiming()
        {
            foreach (string name in new[] { "adult_walk", "adult_fly", "baby_walk", "baby_fly" })
            {
                var clip = FireMotionSheet.Find(name);
                var opening = clip.Blend(clip.ends[0] * .5f);
                var closing = clip.Blend(clip.Duration - .0001f);
                Require(opening.From == clip.order[0] && opening.Next == clip.order[1]
                    && Mathf.Abs(opening.Weight - .5f) < .001f, $"{name} must change pose between source frames.");
                Require(closing.Next == clip.order[0] && closing.Weight > .99f
                    && clip.Blend(clip.Duration).From == clip.order[0], $"{name} must close cleanly on the first frame.");
                Require(Resources.Load<Texture2D>("FireMotionRecovery/PoseFlow/flow_" + name) != null,
                    $"Missing flow atlas for {name}.");
            }
            var attack = FireMotionSheet.Find("adult_attack");
            var release = attack.Blend(FireMotionSheet.Release, FireMotionSheet.Release);
            var recovery = attack.Blend(.63f, FireMotionSheet.Release);
            Require(release.From == 3 && release.Weight == 0f && recovery.From == 3 && recovery.Weight > 0f
                && attack.Blend(attack.Duration + .2f).Weight == 0f, "Preserve exact launch pose and hold the last attack pose.");
            Debug.Log("FIRE-MOTION-RECOVERY SMOOTH TIMING PASS");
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
                adult.ForceVisualStateForPreview(DragonVisualState.Fly, DragonFacing.Left, attackSampleTime: .065f);
                var shader = Resources.Load<Shader>("FireMotionRecovery/PoseFlow/PoseInterpolation");
                Require(shader != null, "Motion interpolation shader is missing.");
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Require(shader.isSupported && adultObject.GetComponent<FireMotionRecoveryVisual>().IsInterpolating,
                        "Unity could not enable the motion interpolation material.");
                adult.ForceVisualStateForPreview(DragonVisualState.CombatAttack, DragonFacing.Left, attackSampleTime: FireMotionSheet.Release);
                var recovery = adultObject.GetComponent<FireMotionRecoveryVisual>();
                Require(recovery != null && recovery.MotionAvailable
                    && recovery.TryMouth(FireMotionSheet.Release, out _), "Attack recovery pose or mouth is missing.");
                Require(adult.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 left, out Vector2 dirLeft)
                    && dirLeft.x < 0f, "Left launch direction.");
                adult.ForceVisualStateForPreview(DragonVisualState.CombatAttack, DragonFacing.Right, attackSampleTime: FireMotionSheet.Release);
                Require(adult.TryGetSocketWorldPose(DragonSocketRole.Mouth, out Vector3 right, out Vector2 dirRight)
                    && dirRight.x > 0f && Mathf.Abs(left.y - right.y) < .001f
                    && Mathf.Abs((left.x + right.x) * .5f - adult.transform.position.x) < .001f, "Mirrored mouth.");
                recovery.enabled = false;
                adult.ForceVisualStateForPreview(DragonVisualState.Idle, DragonFacing.Left);
                Require(!recovery.MotionAvailable, "Disabled recovery is still rendering.");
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

        static DragonPresentationSnapshot Snapshot(Guid id, DragonVisualStage stage, DragonVisualState state, long revision) =>
            new DragonPresentationSnapshot(id, FireDragonSpeciesContract.SpeciesId, FireDragonSpeciesContract.ElementId,
                stage, state, DragonFacing.Left, DragonExpression.Neutral, 0f, false, revision);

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
