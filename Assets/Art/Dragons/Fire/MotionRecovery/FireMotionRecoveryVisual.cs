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

        [SerializeField] bool smoothMotionEnabled = true;

        DragonPoseMotionProfile profile;
        DragonVisualStage profileStage = (DragonVisualStage)(-1);

        DragonPoseMeshRenderer bodyMesh;
        SpriteRenderer bubble, flash;
        Transform visualRoot;
        DragonVisualState lastState;
        string lastClipName;
        int lastFrameIndex = -1;
        float lastRigScaleSign;

        float phase;
        float continuousClock;
        float flightClock;
        float lift;
        bool hasState;
        bool adult;
        bool flight;
        Color tint = Color.white;

        // Critically-damped / smooth runtime state for 60fps transitions & snappy pose settles
        PoseMotionSample smoothedMotion = PoseMotionSample.Identity(true);
        Vector2 offsetVel;
        float pitchVel;
        Vector2 scaleVel;
        float shearVel;
        float breathYVel;
        float breathXVel;
        float tailWaveVel;
        float liftVel;
        float aimPitchDeg;

        // Beat-synced pose-swap micro-impulse & facing-flip squash spring
        float poseImpulse;
        float flipSquash;

        internal float AttackDuration => FireMotionSheet.Find("adult_attack")?.Duration ?? 1.32f;
        internal bool MotionAvailable { get; private set; }
        internal float CurrentLiftNormalized { get; private set; }
        internal float CurrentBodyOffsetX { get; private set; }
        internal DragonPoseMeshRenderer BodyMesh => bodyMesh;

        public bool SmoothMotionEnabled
        {
            get => smoothMotionEnabled;
            set
            {
                if (smoothMotionEnabled == value) return;
                smoothMotionEnabled = value;
                poseImpulse = 0f;
                flipSquash = 0f;
            }
        }

        internal void SetTint(Color value) => tint = value;

        internal void ResetPhase()
        {
            hasState = false;
            lastClipName = null;
            lastFrameIndex = -1;
            poseImpulse = 0f;
            flipSquash = 0f;
            aimPitchDeg = 0f;
            ResetVelocities();
        }

        internal void Draw(Transform rig, DragonVisualStage stage, DragonVisualState state, float delta,
            float attackTime, float blinkTime, bool forceClosed, bool hungry, float charge,
            float sample = -1f, Vector2 aimDirection = default)
        {
            if (!isActiveAndEnabled || rig == null)
            {
                SetVisible(false);
                return;
            }

            EnsureProfile(stage);
            adult = stage == DragonVisualStage.Adult;

            bool deterministicSample = sample >= 0f;
            float rigSign = rig.localScale.x < 0f ? -1f : 1f;

            if (!hasState)
            {
                lift = 0f;
                flightClock = 0f;
                continuousClock = 0f;
                lastRigScaleSign = rigSign;
                lastClipName = null;
                lastFrameIndex = -1;
                poseImpulse = 0f;
                flipSquash = 0f;
                ResetVelocities();
            }

            if (!deterministicSample && hasState && !Mathf.Approximately(rigSign, lastRigScaleSign))
            {
                lastRigScaleSign = rigSign;
                if (smoothMotionEnabled)
                    flipSquash = 1f;
            }
            else if (deterministicSample)
            {
                lastRigScaleSign = rigSign;
            }

            bool stateChanged = !hasState || lastState != state;
            if (stateChanged)
            {
                if (!hasState || !SharesFlightLoop(lastState, state))
                    phase = 0f;
                lastState = state;
                hasState = true;
                if (!deterministicSample && smoothMotionEnabled)
                    poseImpulse = Mathf.Max(poseImpulse, 0.7f);
            }

            if (deterministicSample)
            {
                phase = sample;
                continuousClock = sample;
            }
            else
            {
                phase += delta;
                continuousClock += delta;
            }

            flight = state is DragonVisualState.Fly or DragonVisualState.CombatFly
                or DragonVisualState.CombatAttack or DragonVisualState.Death;

            var clips = adult ? adultClips : babyClips;
            var clipName = (int)state >= 0 && (int)state < clips.Length ? clips[(int)state] : clips[0];
            float at = state == DragonVisualState.CombatAttack ? attackTime : phase;

            if (adult && state == DragonVisualState.Rest)
                at = .72f;
            if (adult && state == DragonVisualState.Idle && forceClosed)
                at = 2.2f;
            if (adult && state == DragonVisualState.Idle && !forceClosed && blinkTime >= 0f)
                at = 1.56f;
            if (!adult && (blinkTime >= 0f || forceClosed) && state == DragonVisualState.Idle)
            {
                clipName = "baby_blink";
                at = forceClosed ? .08f : blinkTime;
            }
            if (adult && state == DragonVisualState.Idle && forceClosed)
                clipName = "adult_sleep";

            FireMotionSheet.Clip clipData = FireMotionSheet.Find(clipName);
            Sprite frame = FireMotionSheet.Sample(clipName, at);
            if (frame == null || clipData == null)
            {
                SetVisible(false);
                return;
            }

            int frameIndex = clipData.Frame(at);
            bool poseSwapped = !deterministicSample && clipName == lastClipName && lastFrameIndex >= 0 && frameIndex != lastFrameIndex;
            if (poseSwapped && smoothMotionEnabled)
            {
                // Inject subtle snappy beat-settle impulse on pose change (zero pixel tearing!)
                poseImpulse = 1f;
            }
            lastClipName = clipName;
            lastFrameIndex = frameIndex;

            if (bodyMesh == null)
            {
                visualRoot = new GameObject("Motion Demo presentation").transform;
                visualRoot.SetParent(rig, false);
                visualRoot.gameObject.layer = rig.gameObject.layer;
                // Keep the layered FX with this dragon when several copies overlap.
                visualRoot.gameObject.AddComponent<SortingGroup>();

                var bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(visualRoot, false);
                bodyGo.layer = visualRoot.gameObject.layer;
                bodyMesh = bodyGo.AddComponent<DragonPoseMeshRenderer>();
                bodyMesh.Initialize(0);

                bubble = CreateSprite("Hunger", 1);
                flash = CreateSprite("Mouth charge", 2);
                flash.transform.SetParent(bodyMesh.transform, false);
            }

            SetVisible(true);
            flightClock = deterministicSample ? sample : flightClock + delta;

            PoseMotionSample activeMotion;
            if (smoothMotionEnabled)
            {
                activeMotion = EvaluateSmoothMotion(state, at, clipData.Duration, delta, deterministicSample, rigSign, aimDirection);
            }
            else
            {
                activeMotion = EvaluateLegacySteppedMotion(delta, deterministicSample);
            }

            // Apply body rigid motion & mesh deformation
            bodyMesh.transform.localPosition = new Vector3(activeMotion.BodyOffset.x, activeMotion.BodyOffset.y, 0f);
            bodyMesh.transform.localRotation = Quaternion.Euler(0f, 0f, activeMotion.PitchDeg);
            bodyMesh.transform.localScale = Vector3.one;
            visualRoot.localPosition = new Vector3(0f, 0f, -.01f);

            bodyMesh.Apply(frame, tint, activeMotion);
            CurrentLiftNormalized = activeMotion.LiftNormalized;
            CurrentBodyOffsetX = activeMotion.BodyOffset.x;

            // Hungry thought bubble tracks smooth breathing bob cleanly
            bubble.enabled = hungry && !flight;
            if (bubble.enabled)
            {
                bubble.sprite = FireMotionSheet.Sample("fx_hungry", phase);
                bubble.color = tint;
                bubble.flipX = rig.localScale.x < 0f;
                float bubbleBob = .012f * Mathf.Sin(continuousClock * 2.5f) + activeMotion.BreathY * 0.5f;
                bubble.transform.localPosition = new Vector3(-.27f + activeMotion.ShearX * 0.4f, (adult ? 1.03f : 1.12f) + bubbleBob, 0f);
                bubble.transform.localScale = Vector3.one * (.64f + 0.025f * Mathf.Sin(continuousClock * 4.6f));
            }

            // Mouth charge flash parented to bodyMesh -> stays 100% locked to deformed open jaw!
            flash.enabled = adult && state == DragonVisualState.CombatAttack && charge > .02f;
            if (flash.enabled)
            {
                flash.sprite = FireMotionSheet.Sample("fx_hit", Mathf.Min(.18f, attackTime * .3f));
                flash.transform.localPosition = LocalDeformedMouth(attackTime);
                flash.transform.localScale = Vector3.one * (.62f + charge * .48f);
                flash.color = new Color(1f, .88f, .69f, tint.a * charge);
            }
        }

        PoseMotionSample EvaluateSmoothMotion(
            DragonVisualState state,
            float clipTime,
            float clipDuration,
            float delta,
            bool deterministicSample,
            float rigSign,
            Vector2 aimDirection)
        {
            PoseMotionSample target = profile.Evaluate(state, clipTime, continuousClock, clipDuration, FireMotionSheet.Release);
            ClipMotionTrack track = profile.GetTrack(state);

            // Subtle target-aim pitch in CombatAttack (preserves silhouette & mirror symmetry)
            float targetAimPitch = 0f;
            if (state == DragonVisualState.CombatAttack && aimDirection.sqrMagnitude > 0.0001f)
            {
                Vector2 norm = aimDirection.normalized;
                float localX = rigSign > 0f ? -norm.x : norm.x;
                float deg = Mathf.Atan2(norm.y, Mathf.Max(0.35f, localX)) * Mathf.Rad2Deg;
                targetAimPitch = Mathf.Clamp(-deg * 0.45f, -profile.MaxAimPitchDeg, profile.MaxAimPitchDeg);
            }

            if (deterministicSample || delta <= 0f)
            {
                aimPitchDeg = targetAimPitch;
                target.PitchDeg = Mathf.Clamp(target.PitchDeg + aimPitchDeg, -12f, 12f);
                lift = target.LiftNormalized;
                smoothedMotion = target;
                return target;
            }

            // Decay beat-settle impulse & facing-flip spring smoothly at 60fps
            poseImpulse *= Mathf.Exp(-profile.ImpulseDecayRate * delta);
            if (poseImpulse < 0.001f) poseImpulse = 0f;

            flipSquash *= Mathf.Exp(-profile.FlipSpringDecayRate * delta);
            if (flipSquash < 0.001f) flipSquash = 0f;

            aimPitchDeg = Mathf.MoveTowards(aimPitchDeg, targetAimPitch, delta * 90f);

            // Apply snappy pose-swap micro-impulse (damped spring settle)
            float impulseCurve = poseImpulse * Mathf.Cos((1f - poseImpulse) * Mathf.PI * 1.15f);
            float impulseSq = -impulseCurve * track.PoseImpulseSquash;
            Vector2 impScale = DragonPoseMotionProfile.VolumePreservingScale(impulseSq);

            // Facing flip squash-turn (brief horizontal compression + vertical pop)
            float flipX = 1f - flipSquash * profile.FlipSquashAmount;
            float flipY = 1f + flipSquash * (profile.FlipSquashAmount * 0.45f);

            target.Scale.x = Mathf.Clamp(target.Scale.x * impScale.x * flipX, 0.88f, 1.10f);
            target.Scale.y = Mathf.Clamp(target.Scale.y * impScale.y * flipY, 0.90f, 1.10f);
            target.BodyOffset.y -= poseImpulse * track.PoseImpulseDrop;
            if (track.GroundLocked && target.BodyOffset.y < 0f)
                target.BodyOffset.y = 0f;
            target.PitchDeg = Mathf.Clamp(target.PitchDeg + aimPitchDeg + impulseCurve * track.PoseImpulseTilt, -12f, 12f);

            // Smooth state-entry & height transitions via critically-damped SmoothDamp
            float st = Mathf.Max(0.03f, profile.TransitionSmoothTime);
            float lt = Mathf.Max(0.04f, profile.LiftSmoothTime);

            smoothedMotion.GroundLocked = target.GroundLocked;
            smoothedMotion.BodyOffset.x = Mathf.SmoothDamp(smoothedMotion.BodyOffset.x, target.BodyOffset.x, ref offsetVel.x, st, Mathf.Infinity, delta);
            smoothedMotion.BodyOffset.y = Mathf.SmoothDamp(smoothedMotion.BodyOffset.y, target.BodyOffset.y, ref offsetVel.y, lt, Mathf.Infinity, delta);
            smoothedMotion.PitchDeg = Mathf.SmoothDamp(smoothedMotion.PitchDeg, target.PitchDeg, ref pitchVel, st, Mathf.Infinity, delta);
            smoothedMotion.Scale.x = Mathf.SmoothDamp(smoothedMotion.Scale.x, target.Scale.x, ref scaleVel.x, 0.06f, Mathf.Infinity, delta);
            smoothedMotion.Scale.y = Mathf.SmoothDamp(smoothedMotion.Scale.y, target.Scale.y, ref scaleVel.y, 0.06f, Mathf.Infinity, delta);
            smoothedMotion.ShearX = Mathf.SmoothDamp(smoothedMotion.ShearX, target.ShearX, ref shearVel, st, Mathf.Infinity, delta);
            smoothedMotion.BreathY = Mathf.SmoothDamp(smoothedMotion.BreathY, target.BreathY, ref breathYVel, st, Mathf.Infinity, delta);
            smoothedMotion.BreathX = Mathf.SmoothDamp(smoothedMotion.BreathX, target.BreathX, ref breathXVel, st, Mathf.Infinity, delta);
            smoothedMotion.TailWaveY = Mathf.SmoothDamp(smoothedMotion.TailWaveY, target.TailWaveY, ref tailWaveVel, st, Mathf.Infinity, delta);
            lift = Mathf.SmoothDamp(lift, target.LiftNormalized, ref liftVel, lt, Mathf.Infinity, delta);
            smoothedMotion.LiftNormalized = Mathf.Clamp01(lift);

            return smoothedMotion;
        }

        PoseMotionSample EvaluateLegacySteppedMotion(float delta, bool deterministicSample)
        {
            lift = deterministicSample ? (flight ? 1f : 0f) : Mathf.MoveTowards(lift, flight ? 1f : 0f, delta / .12f);
            float bob = lift * ((adult ? .075f : .085f) + .007f * Mathf.Sin((flightClock * Mathf.PI * 2f / .85f) - 1.15f));
            var legacy = PoseMotionSample.Identity(!flight);
            legacy.BodyOffset = new Vector2(0f, bob);
            legacy.LiftNormalized = lift;
            smoothedMotion = legacy;
            return legacy;
        }

        void EnsureProfile(DragonVisualStage stage)
        {
            if (profile != null && profileStage == stage) return;
            profile = DragonPoseMotionProfile.CreateDefault(stage);
            profileStage = stage;
        }

        void ResetVelocities()
        {
            offsetVel = Vector2.zero;
            pitchVel = 0f;
            scaleVel = Vector2.zero;
            shearVel = 0f;
            breathYVel = 0f;
            breathXVel = 0f;
            tailWaveVel = 0f;
            liftVel = 0f;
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
            if (!MotionAvailable || !adult || lastState != DragonVisualState.CombatAttack || bodyMesh == null)
                return false;
            position = bodyMesh.transform.TransformPoint(LocalDeformedMouth(attackTime));
            return true;
        }

        static bool SharesFlightLoop(DragonVisualState first, DragonVisualState second) =>
            (first is DragonVisualState.Fly or DragonVisualState.CombatFly)
            && (second is DragonVisualState.Fly or DragonVisualState.CombatFly);

        Vector3 LocalDeformedMouth(float at)
        {
            var clip = FireMotionSheet.Find("adult_attack");
            Vector2 pixel = AttackMouth[clip.Frame(at)];
            if (bodyMesh != null)
                return bodyMesh.EvaluateDeformedLocalPoint(pixel, clip.width, clip.height, clip.anchorX, clip.anchorY, clip.ppu);
            return new Vector3((pixel.x - clip.anchorX) / clip.ppu, (clip.anchorY - pixel.y) / clip.ppu, 0f);
        }

        void OnDisable()
        {
            SetVisible(false);
            hasState = false;
            poseImpulse = 0f;
            flipSquash = 0f;
            ResetVelocities();
        }

        void OnDestroy()
        {
            if (visualRoot == null) return;
            if (Application.isPlaying) Destroy(visualRoot.gameObject);
            else DestroyImmediate(visualRoot.gameObject);
        }
    }
}
