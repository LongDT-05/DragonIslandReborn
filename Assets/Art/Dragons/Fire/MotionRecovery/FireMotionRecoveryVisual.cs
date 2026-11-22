using DragonIslandReborn.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace DragonIslandReborn.Art.FireDragon
{
    [DisallowMultipleComponent]
    public sealed class FireMotionRecoveryVisual : MonoBehaviour
    {
        // Coordinates in the eight original attack poses, read on the source canvas.
        // Pose 4 matches the published launch at the open jaw, not the projectile's center.
        static readonly Vector2[] AttackMouth =
        {
            new Vector2(83, 186), new Vector2(80, 244), new Vector2(78, 150), new Vector2(48, 182),
            new Vector2(52, 181), new Vector2(64, 175), new Vector2(87, 179), new Vector2(91, 179)
        };

        static readonly string[] adultClips =
        {
            "adult_idle", "adult_walk", "adult_fly", "adult_eat", "adult_sleep", "adult_sleep",
            "adult_fly", "adult_attack", "adult_fly", "adult_hungry"
        };
        static readonly string[] babyClips =
        {
            "baby_idle", "baby_walk", "baby_fly", "baby_eat", "baby_rest", "baby_sleep",
            "baby_idle", "baby_idle", "baby_idle", "baby_hungry"
        };

        SpriteRenderer body, bubble, flash;
        FirePoseInterpolation interpolation;
        Transform visualRoot;
        DragonVisualState lastState;
        float phase;
        float flightClock;
        float lift;
        bool hasState;
        bool adult;
        bool flight;
        Color tint = Color.white;

        internal float AttackDuration => FireMotionSheet.Find("adult_attack")?.Duration ?? 1.32f;
        internal bool MotionAvailable { get; private set; }
        internal bool IsInterpolating => interpolation != null && interpolation.IsInterpolating;

        internal void SetTint(Color value) => tint = value;
        internal void ResetPhase() => hasState = false;

        internal void Draw(Transform rig, DragonVisualStage stage, DragonVisualState state, float delta,
            float attackTime, float blinkTime, bool forceClosed, bool hungry, float charge, float sample = -1f)
        {
            if (!isActiveAndEnabled || rig == null)
            {
                SetVisible(false);
                return;
            }

            adult = stage == DragonVisualStage.Adult;
            if (!hasState)
            {
                lift = 0f;
                flightClock = 0f;
            }
            if (!hasState || lastState != state)
            {
                if (!hasState || !SharesFlightLoop(lastState, state))
                    phase = 0f;
                lastState = state;
                hasState = true;
            }
            if (sample >= 0f) phase = sample;
            else phase += delta;
            flight = state is DragonVisualState.Fly or DragonVisualState.CombatFly
                or DragonVisualState.CombatAttack or DragonVisualState.Death;

            var clips = adult ? adultClips : babyClips;
            var clip = (int)state >= 0 && (int)state < clips.Length ? clips[(int)state] : clips[0];
            float at = state == DragonVisualState.CombatAttack ? attackTime : phase;
            if (adult && state == DragonVisualState.Rest)
                at = .72f;
            if (adult && state == DragonVisualState.Idle && forceClosed)
                at = 2.2f;
            if (adult && state == DragonVisualState.Idle && !forceClosed && blinkTime >= 0f)
                at = 1.56f;
            if (!adult && (blinkTime >= 0f || forceClosed) && state == DragonVisualState.Idle)
            {
                clip = "baby_blink";
                at = forceClosed ? .08f : blinkTime;
            }
            if (adult && state == DragonVisualState.Idle && forceClosed)
                clip = "adult_sleep";

            var timeline = FireMotionSheet.Find(clip);
            var pose = timeline == null ? default : BodyBlend(timeline, at);
            Sprite frame = timeline == null ? null : FireMotionSheet.GetFrame(timeline, pose.From);
            if (frame == null)
            {
                SetVisible(false);
                return;
            }
            if (body == null)
            {
                visualRoot = new GameObject("Motion Demo presentation").transform;
                visualRoot.SetParent(rig, false);
                visualRoot.gameObject.layer = rig.gameObject.layer;
                // Keep the layered FX with this dragon when several copies overlap.
                visualRoot.gameObject.AddComponent<SortingGroup>();
                body = CreateSprite("Body", 0);
                interpolation = new FirePoseInterpolation(body);
                bubble = CreateSprite("Hunger", 1);
                flash = CreateSprite("Mouth charge", 2);
            }
            SetVisible(true);
            flightClock = sample >= 0f ? sample : flightClock + delta;
            lift = sample >= 0f ? (flight ? 1f : 0f) : Mathf.MoveTowards(lift, flight ? 1f : 0f, delta / .12f);
            float bob = lift * ((adult ? .075f : .085f) + .007f * Mathf.Sin((flightClock * Mathf.PI * 2f / .85f) - 1.15f));
            visualRoot.localPosition = new Vector3(0f, bob, -.01f);
            bool exactPose = (state == DragonVisualState.Idle && (forceClosed || blinkTime >= 0f))
                || (adult && state == DragonVisualState.Rest);
            interpolation.Draw(timeline, frame, exactPose ? default : pose, tint);

            bubble.enabled = hungry && !flight;
            if (bubble.enabled)
            {
                bubble.sprite = FireMotionSheet.Sample("fx_hungry", phase);
                bubble.color = tint;
                bubble.flipX = rig.localScale.x < 0f;
                bubble.transform.localPosition = new Vector3(-.27f, (adult ? 1.03f : 1.12f) + .005f * Mathf.Sin(phase * 2.3f), 0f);
                bubble.transform.localScale = Vector3.one * .64f;
            }

            flash.enabled = adult && state == DragonVisualState.CombatAttack && charge > .02f;
            if (flash.enabled)
            {
                flash.sprite = FireMotionSheet.Sample("fx_hit", Mathf.Min(.18f, attackTime * .3f));
                flash.transform.localPosition = LocalMouth(attackTime);
                flash.transform.localScale = Vector3.one * (.62f + charge * .48f);
                flash.color = new Color(1f, .88f, .69f, tint.a * charge);
            }
        }

        SpriteRenderer CreateSprite(string label, int order)
        {
            var child = new GameObject(label);
            child.transform.SetParent(visualRoot, false);
            child.layer = visualRoot.gameObject.layer;
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            return renderer;
        }

        void SetVisible(bool visible)
        {
            MotionAvailable = visible;
            if (visualRoot != null && visualRoot.gameObject.activeSelf != visible)
                visualRoot.gameObject.SetActive(visible);
        }

        internal bool TryMouth(float attackTime, out Vector3 position)
        {
            position = default;
            if (!MotionAvailable || !adult || lastState != DragonVisualState.CombatAttack) return false;
            position = visualRoot.TransformPoint(LocalMouth(attackTime));
            return true;
        }

        static bool SharesFlightLoop(DragonVisualState first, DragonVisualState second) =>
            (first is DragonVisualState.Fly or DragonVisualState.CombatFly)
            && (second is DragonVisualState.Fly or DragonVisualState.CombatFly);

        static FireMotionSheet.PoseBlend BodyBlend(FireMotionSheet.Clip clip, float at)
        {
            float hold = clip.name == "adult_attack" && clip.Frame(at) == 3 ? FireMotionSheet.Release : 0f;
            return clip.Blend(at, hold);
        }

        Vector3 LocalMouth(float at)
        {
            var clip = FireMotionSheet.Find("adult_attack");
            var blend = BodyBlend(clip, at);
            Vector2 pixel = Vector2.Lerp(AttackMouth[blend.From], AttackMouth[blend.Next], interpolation.IsInterpolating ? blend.Weight : 0f);
            return new Vector3((pixel.x - clip.anchorX) / clip.ppu, (clip.anchorY - pixel.y) / clip.ppu, 0f);
        }

        void OnDisable()
        {
            SetVisible(false);
            hasState = false;
        }

        void OnDestroy()
        {
            if (visualRoot == null) return;
            if (Application.isPlaying) Destroy(visualRoot.gameObject);
            else DestroyImmediate(visualRoot.gameObject);
        }
    }
}
