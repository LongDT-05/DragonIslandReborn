using System;
using DragonIslandReborn.Contracts;
using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon
{
    public enum PoseMotionCurveMode
    {
        Looping = 0,
        EatChew = 1,
        SleepSettle = 2,
        CombatAttack = 3,
        DeathDrift = 4,
    }

    /// <summary>
    /// Reusable, species-agnostic 60fps continuous motion parameters for an authored pose-sheet clip.
    /// Designed as the shared template for Fire Adult, Fire Baby, and future dragon species.
    /// </summary>
    [Serializable]
    public struct ClipMotionTrack
    {
        public bool GroundLocked;
        public PoseMotionCurveMode CurveMode;
        public float BaseLift;

        // Continuous 60fps breathing / secondary motion
        public float BreathAmpY;
        public float BreathAmpX;
        public float BreathPeriod;

        // Gait / Wingbeat vertical arc
        public float BobAmpY;
        public float BobCyclesPerClip;
        public float BobPhaseOffset;
        public bool BounceArc;

        // Upper-body momentum lean (ground-locked shear) & rigid pitch
        public float ShearAmpX;
        public float PitchAmpDeg;
        public float LeanPhaseOffset;

        // Horizontal surge (flight thrust / walk sway)
        public float SurgeAmpX;

        // Volume-preserving squash & stretch
        public float SquashAmp;
        public float SquashPhaseOffset;

        // Subtle head-to-tail traveling wave (keeps outlines crisp, never tears pixels)
        public float TailWaveAmp;
        public float TailWaveLag;

        // Snappy damped-spring impulse when an authored pose swaps on a beat
        public float PoseImpulseSquash;
        public float PoseImpulseDrop;
        public float PoseImpulseTilt;
    }

    /// <summary>
    /// Evaluated 60fps motion offsets for a single pose-sheet frame at a point in time.
    /// All coordinates are in dragon-local space (default art faces -X / Left).
    /// </summary>
    public struct PoseMotionSample
    {
        public bool GroundLocked;
        public Vector2 BodyOffset;
        public float PitchDeg;
        public Vector2 Scale;
        public float ShearX;
        public float BreathY;
        public float BreathX;
        public float TailWaveY;
        public float LiftNormalized;

        public static PoseMotionSample Identity(bool groundLocked) => new PoseMotionSample
        {
            GroundLocked = groundLocked,
            BodyOffset = Vector2.zero,
            PitchDeg = 0f,
            Scale = Vector2.one,
            ShearX = 0f,
            BreathY = 0f,
            BreathX = 0f,
            TailWaveY = 0f,
            LiftNormalized = groundLocked ? 0f : 1f,
        };
    }

    /// <summary>
    /// Reusable species motion profile driving smooth 60fps kinematics on top of authored pose sheets.
    /// Zero pixel-warping optical flow: preserves 100% crisp silhouettes while adding true weight,
    /// ground-locked breathing, wingbeat lift, anticipation, recoil, and critically-damped transitions.
    /// </summary>
    [Serializable]
    public sealed class DragonPoseMotionProfile
    {
        public float TransitionSmoothTime = 0.11f;
        public float LiftSmoothTime = 0.14f;
        public float ImpulseDecayRate = 18f;
        public float FlipSpringDecayRate = 17f;
        public float FlipSquashAmount = 0.085f;
        public float MaxAimPitchDeg = 10f;

        public ClipMotionTrack Idle;
        public ClipMotionTrack Walk;
        public ClipMotionTrack Fly;
        public ClipMotionTrack Hungry;
        public ClipMotionTrack Eat;
        public ClipMotionTrack Rest;
        public ClipMotionTrack Sleep;
        public ClipMotionTrack CombatFly;
        public ClipMotionTrack CombatAttack;
        public ClipMotionTrack Death;

        public ClipMotionTrack GetTrack(DragonVisualState state)
        {
            switch (state)
            {
                case DragonVisualState.Walk: return Walk;
                case DragonVisualState.Fly: return Fly;
                case DragonVisualState.Hungry: return Hungry;
                case DragonVisualState.Eat: return Eat;
                case DragonVisualState.Rest: return Rest;
                case DragonVisualState.Sleep: return Sleep;
                case DragonVisualState.CombatFly: return CombatFly;
                case DragonVisualState.CombatAttack: return CombatAttack;
                case DragonVisualState.Death: return Death;
                default: return Idle;
            }
        }

        public static DragonPoseMotionProfile CreateDefault(DragonVisualStage stage)
        {
            bool baby = stage == DragonVisualStage.Baby;
            float s = baby ? 1.12f : 1.0f;

            var flyTrack = new ClipMotionTrack
            {
                GroundLocked = false,
                CurveMode = PoseMotionCurveMode.Looping,
                BaseLift = baby ? 0.155f : 0.145f,
                BreathAmpY = 0.010f * s,
                BreathAmpX = 0.012f * s,
                BreathPeriod = 0.85f,
                // Wing downstroke occurs at f2-f4 (norm 0.26..0.61) -> surge UP during downstroke, dip into anticipation on f0-f1
                BobAmpY = (baby ? 0.058f : 0.052f),
                BobCyclesPerClip = 1f,
                BobPhaseOffset = -2.15f,
                BounceArc = false,
                ShearAmpX = 0.016f * s,
                PitchAmpDeg = baby ? 5.2f : 4.2f,
                LeanPhaseOffset = -1.10f,
                SurgeAmpX = 0.014f * s,
                SquashAmp = 0.024f,
                SquashPhaseOffset = -2.15f,
                TailWaveAmp = 0.015f * s,
                TailWaveLag = 1.45f,
                PoseImpulseSquash = 0.022f,
                PoseImpulseDrop = 0.005f,
                PoseImpulseTilt = 0.85f,
            };

            return new DragonPoseMotionProfile
            {
                TransitionSmoothTime = 0.11f,
                LiftSmoothTime = 0.14f,
                ImpulseDecayRate = 17f,
                FlipSpringDecayRate = 16f,
                FlipSquashAmount = 0.085f,
                MaxAimPitchDeg = 10f,

                Idle = new ClipMotionTrack
                {
                    GroundLocked = true,
                    CurveMode = PoseMotionCurveMode.Looping,
                    BaseLift = 0f,
                    BreathAmpY = 0.022f * s,
                    BreathAmpX = 0.017f * s,
                    BreathPeriod = 3.05f,
                    BobAmpY = 0f,
                    BobCyclesPerClip = 1f,
                    ShearAmpX = 0.012f * s,
                    PitchAmpDeg = 0.9f,
                    LeanPhaseOffset = 0.65f,
                    SquashAmp = 0.010f,
                    TailWaveAmp = 0.006f * s,
                    TailWaveLag = 1.2f,
                    PoseImpulseSquash = 0.014f,
                    PoseImpulseDrop = 0.003f,
                    PoseImpulseTilt = 0.45f,
                },

                Walk = new ClipMotionTrack
                {
                    GroundLocked = true,
                    CurveMode = PoseMotionCurveMode.Looping,
                    BaseLift = 0f,
                    BreathAmpY = 0.012f * s,
                    BreathAmpX = 0.010f * s,
                    BreathPeriod = 0.76f,
                    // 2 energetic strides per 0.76s walk loop
                    BobAmpY = baby ? 0.038f : 0.032f,
                    BobCyclesPerClip = 2f,
                    BobPhaseOffset = 0.25f,
                    BounceArc = true,
                    ShearAmpX = baby ? 0.040f : 0.034f,
                    PitchAmpDeg = baby ? 3.2f : 2.6f,
                    LeanPhaseOffset = -0.55f,
                    SurgeAmpX = 0.010f,
                    SquashAmp = 0.030f,
                    SquashPhaseOffset = 0.25f,
                    TailWaveAmp = 0.010f * s,
                    TailWaveLag = 1.6f,
                    PoseImpulseSquash = 0.032f,
                    PoseImpulseDrop = 0.010f,
                    PoseImpulseTilt = 1.15f,
                },

                Fly = flyTrack,
                CombatFly = flyTrack,

                Hungry = new ClipMotionTrack
                {
                    GroundLocked = true,
                    CurveMode = PoseMotionCurveMode.Looping,
                    BaseLift = 0f,
                    BreathAmpY = 0.026f * s,
                    BreathAmpX = 0.018f * s,
                    BreathPeriod = 2.88f,
                    ShearAmpX = 0.018f * s,
                    PitchAmpDeg = 1.7f,
                    LeanPhaseOffset = -0.4f,
                    SquashAmp = 0.014f,
                    TailWaveAmp = 0.007f * s,
                    TailWaveLag = 1.1f,
                    PoseImpulseSquash = 0.018f,
                    PoseImpulseDrop = 0.005f,
                    PoseImpulseTilt = 0.65f,
                },

                Eat = new ClipMotionTrack
                {
                    GroundLocked = true,
                    CurveMode = PoseMotionCurveMode.EatChew,
                    BaseLift = 0f,
                    BreathAmpY = 0.020f * s,
                    BreathAmpX = 0.016f * s,
                    BreathPeriod = 2.55f,
                    ShearAmpX = 0.026f * s,
                    PitchAmpDeg = 2.4f,
                    SquashAmp = 0.028f,
                    TailWaveAmp = 0.007f * s,
                    TailWaveLag = 1.2f,
                    PoseImpulseSquash = 0.026f,
                    PoseImpulseDrop = 0.007f,
                    PoseImpulseTilt = 0.85f,
                },

                Rest = new ClipMotionTrack
                {
                    GroundLocked = true,
                    CurveMode = PoseMotionCurveMode.Looping,
                    BaseLift = 0f,
                    BreathAmpY = 0.024f * s,
                    BreathAmpX = 0.022f * s,
                    BreathPeriod = 3.20f,
                    ShearAmpX = 0.008f * s,
                    PitchAmpDeg = 0.65f,
                    LeanPhaseOffset = 0.5f,
                    SquashAmp = 0.012f,
                    TailWaveAmp = 0.004f * s,
                    TailWaveLag = 1.0f,
                    PoseImpulseSquash = 0.010f,
                    PoseImpulseDrop = 0.002f,
                    PoseImpulseTilt = 0.3f,
                },

                Sleep = new ClipMotionTrack
                {
                    GroundLocked = true,
                    CurveMode = PoseMotionCurveMode.SleepSettle,
                    BaseLift = 0f,
                    BreathAmpY = 0.028f * s,
                    BreathAmpX = 0.024f * s,
                    BreathPeriod = 3.55f,
                    ShearAmpX = 0.006f * s,
                    PitchAmpDeg = 0.55f,
                    SquashAmp = 0.015f,
                    TailWaveAmp = 0.004f * s,
                    TailWaveLag = 0.9f,
                    PoseImpulseSquash = 0.020f,
                    PoseImpulseDrop = 0.008f,
                    PoseImpulseTilt = 0.55f,
                },

                CombatAttack = new ClipMotionTrack
                {
                    GroundLocked = false,
                    CurveMode = PoseMotionCurveMode.CombatAttack,
                    BaseLift = 0.148f,
                    BreathAmpY = 0.012f,
                    BreathAmpX = 0.012f,
                    BreathPeriod = 1.32f,
                    BobAmpY = 0.044f,
                    BobCyclesPerClip = 1f,
                    ShearAmpX = 0.024f,
                    PitchAmpDeg = 5.6f,
                    SurgeAmpX = 0.056f,
                    SquashAmp = 0.055f,
                    TailWaveAmp = 0.018f,
                    TailWaveLag = 1.5f,
                    PoseImpulseSquash = 0.036f,
                    PoseImpulseDrop = 0.009f,
                    PoseImpulseTilt = 1.4f,
                },

                Death = new ClipMotionTrack
                {
                    GroundLocked = false,
                    CurveMode = PoseMotionCurveMode.DeathDrift,
                    BaseLift = 0.15f,
                    BreathAmpY = 0.012f,
                    BreathAmpX = 0.012f,
                    BreathPeriod = 0.85f,
                    BobAmpY = 0.024f,
                    BobCyclesPerClip = 1f,
                    PitchAmpDeg = 2.5f,
                    TailWaveAmp = 0.012f,
                    TailWaveLag = 1.3f,
                },
            };
        }

        /// <summary>
        /// Deterministic pure-function evaluation of the 60fps continuous motion offsets
        /// for a given state, clip clock, and clip duration.
        /// </summary>
        public PoseMotionSample Evaluate(
            DragonVisualState state,
            float clipTime,
            float continuousClock,
            float clipDuration,
            float releaseTime)
        {
            ClipMotionTrack track = GetTrack(state);
            float duration = Mathf.Max(0.16f, clipDuration);
            float t = Mathf.Max(0f, clipTime);
            float period = Mathf.Max(0.25f, track.BreathPeriod);

            var sample = PoseMotionSample.Identity(track.GroundLocked);
            sample.LiftNormalized = track.GroundLocked ? 0f : 1f;

            switch (track.CurveMode)
            {
                case PoseMotionCurveMode.EatChew:
                    EvaluateEatChew(track, t, continuousClock, duration, ref sample);
                    break;
                case PoseMotionCurveMode.SleepSettle:
                    EvaluateSleepSettle(track, t, continuousClock, ref sample);
                    break;
                case PoseMotionCurveMode.CombatAttack:
                    EvaluateCombatAttack(track, t, duration, releaseTime, ref sample);
                    break;
                case PoseMotionCurveMode.DeathDrift:
                    EvaluateDeathDrift(track, continuousClock, ref sample);
                    break;
                default:
                    EvaluateLooping(track, t, continuousClock, duration, period, ref sample);
                    break;
            }

            // Guarantee safe visual bounds so horns, eyes, and outlines never distort
            sample.Scale.x = Mathf.Clamp(sample.Scale.x, 0.92f, 1.08f);
            sample.Scale.y = Mathf.Clamp(sample.Scale.y, 0.92f, 1.08f);
            sample.ShearX = Mathf.Clamp(sample.ShearX, -0.065f, 0.065f);
            sample.BreathY = Mathf.Clamp(sample.BreathY, -0.045f, 0.045f);
            sample.BreathX = Mathf.Clamp(sample.BreathX, -0.045f, 0.045f);
            sample.TailWaveY = Mathf.Clamp(sample.TailWaveY, -0.028f, 0.028f);
            sample.PitchDeg = Mathf.Clamp(sample.PitchDeg, -8.5f, 8.5f);
            return sample;
        }

        static void EvaluateLooping(
            in ClipMotionTrack track,
            float clipTime,
            float continuousClock,
            float duration,
            float period,
            ref PoseMotionSample s)
        {
            float breathAngle = (continuousClock / period) * Mathf.PI * 2f;
            float breathWave = Mathf.Sin(breathAngle);
            float clipAngle = (clipTime / duration) * Mathf.PI * 2f;

            // Smooth ground-locked or aerial breathing
            s.BreathY = breathWave * track.BreathAmpY;
            s.BreathX = Mathf.Sin(breathAngle - 0.35f) * track.BreathAmpX;

            // Gait / Wingbeat vertical arc
            float bobAngle = clipAngle * track.BobCyclesPerClip + track.BobPhaseOffset;
            float bobY;
            if (track.BounceArc)
            {
                // Strictly >= 0: paws kiss ground cleanly on contact, smooth buoyant lift on passing stride
                float raw = Mathf.Abs(Mathf.Sin(bobAngle * 0.5f));
                bobY = Mathf.Pow(raw, 0.75f) * track.BobAmpY;
            }
            else
            {
                // Asymmetric flight stroke: stronger surge up, softer glide down
                float primary = Mathf.Sin(bobAngle);
                float harmonic = Mathf.Sin(bobAngle * 2f - 0.8f) * 0.22f;
                bobY = (primary + harmonic) * track.BobAmpY;
            }

            float surgeX = Mathf.Sin(clipAngle + track.LeanPhaseOffset) * track.SurgeAmpX;
            s.BodyOffset = new Vector2(surgeX, track.BaseLift + bobY);

            // Upper-body momentum lean & pitch
            float leanWave = Mathf.Sin(clipAngle * Mathf.Max(1f, track.BobCyclesPerClip * 0.5f) + track.LeanPhaseOffset);
            s.ShearX = leanWave * track.ShearAmpX;
            s.PitchDeg = Mathf.Sin(clipAngle + track.LeanPhaseOffset) * track.PitchAmpDeg;

            // Volume-preserving squash & stretch
            float sq = Mathf.Sin(clipAngle * Mathf.Max(1f, track.BobCyclesPerClip) + track.SquashPhaseOffset) * track.SquashAmp;
            s.Scale = VolumePreservingScale(sq);

            // Subtle trailing aerodynamic / tail lag wave
            s.TailWaveY = Mathf.Sin(clipAngle * Mathf.Max(1f, track.BobCyclesPerClip) - track.TailWaveLag) * track.TailWaveAmp;

            if (!track.GroundLocked)
                s.LiftNormalized = Mathf.Clamp01(0.65f + (bobY / Mathf.Max(0.02f, track.BobAmpY)) * 0.35f);
        }

        static void EvaluateEatChew(
            in ClipMotionTrack track,
            float t,
            float continuousClock,
            float duration,
            ref PoseMotionSample s)
        {
            float breath = Mathf.Sin(continuousClock * 2.5f);
            s.BreathY = breath * track.BreathAmpY * 0.7f;
            s.BreathX = breath * track.BreathAmpX * 0.6f;

            // Authored adult_eat segments: f0(0..0.36) -> f1 dip(0.36..0.75) -> f2 bite(0.75..1.30) -> f3 chew(1.30..1.98) -> f0(1.98..2.55)
            float norm = Mathf.Clamp01(t / duration);
            if (norm < 0.14f)
            {
                // Anticipation lean forward toward steak
                float u = norm / 0.14f;
                s.ShearX = -Mathf.SmoothStep(0f, 1f, u) * track.ShearAmpX * 0.55f;
                s.Scale = VolumePreservingScale(-0.015f * Mathf.Sin(u * Mathf.PI));
            }
            else if (norm < 0.51f)
            {
                // Dipping and biting the meat
                float u = (norm - 0.14f) / 0.37f;
                float bitePulse = Mathf.Sin(u * Mathf.PI * 2f) * 0.5f + 0.5f;
                s.ShearX = -track.ShearAmpX * (0.65f + 0.35f * bitePulse);
                s.BreathY -= 0.012f * bitePulse;
                s.Scale = VolumePreservingScale(-track.SquashAmp * 0.75f * bitePulse);
                s.PitchDeg = -track.PitchAmpDeg * 0.6f * bitePulse;
            }
            else if (norm < 0.78f)
            {
                // Puffed cheeks! 3 lively 60fps chewing bounces so the pose feels joyfully alive
                float u = (norm - 0.51f) / 0.27f;
                float chew = Mathf.Sin(u * Mathf.PI * 6f);
                float env = Mathf.Sin(u * Mathf.PI);
                s.BreathY += chew * 0.022f * env;
                s.BreathX += -chew * 0.020f * env;
                s.Scale = VolumePreservingScale(chew * track.SquashAmp * env);
                s.PitchDeg = chew * track.PitchAmpDeg * 0.75f * env;
                s.ShearX = Mathf.Sin(u * Mathf.PI * 3f) * track.ShearAmpX * 0.45f * env;
            }
            else
            {
                // Satisfied swallow & settle back to neutral
                float u = (norm - 0.78f) / 0.22f;
                float settle = Mathf.Sin(u * Mathf.PI);
                s.BreathY += 0.015f * settle;
                s.Scale = VolumePreservingScale(0.016f * settle);
            }

            s.TailWaveY = Mathf.Sin(continuousClock * 3.8f) * track.TailWaveAmp;
        }

        static void EvaluateSleepSettle(
            in ClipMotionTrack track,
            float t,
            float continuousClock,
            ref PoseMotionSample s)
        {
            // Calm deep sleeping breath runs continuously even after the 4th curled pose holds
            float sleepAngle = (continuousClock / Mathf.Max(1.5f, track.BreathPeriod)) * Mathf.PI * 2f;
            float deepBreath = Mathf.Sin(sleepAngle) * 0.5f + 0.5f; // 0..1 gentle inhale rise
            float breathCentered = (deepBreath - 0.45f) * 2f;

            // Soft settle squash during initial lie-down transition (0..1.35s)
            float settleWeight = t < 1.35f ? Mathf.Sin(Mathf.Clamp01(t / 1.35f) * Mathf.PI) : 0f;

            s.BreathY = breathCentered * track.BreathAmpY - settleWeight * 0.012f;
            s.BreathX = breathCentered * track.BreathAmpX + settleWeight * 0.014f;
            s.Scale = VolumePreservingScale(breathCentered * track.SquashAmp - settleWeight * 0.018f);
            s.ShearX = Mathf.Sin(sleepAngle - 0.5f) * track.ShearAmpX;
            s.PitchDeg = breathCentered * track.PitchAmpDeg;
            s.TailWaveY = Mathf.Sin(sleepAngle - 0.9f) * track.TailWaveAmp;
        }

        static void EvaluateCombatAttack(
            in ClipMotionTrack track,
            float t,
            float duration,
            float releaseTime,
            ref PoseMotionSample s)
        {
            float rel = Mathf.Clamp(releaseTime, 0.25f, duration - 0.2f);
            float hoverWave = Mathf.Sin((t / 0.85f) * Mathf.PI * 2f - 2.15f);

            float posX = 0f;
            float posY = track.BaseLift + hoverWave * 0.022f;
            float pitch = 0f;
            float squash = 0f;
            float shear = 0f;

            if (t < 0.20f)
            {
                // f0: Hover ready -> start pulling back
                float u = Mathf.SmoothStep(0f, 1f, t / 0.20f);
                posX = u * 0.014f;
                posY += u * 0.018f;
                pitch = u * 1.8f;
                squash = -u * 0.015f;
            }
            else if (t < 0.39f)
            {
                // f1: Deep coiled wind-up + energetic charge tremor
                float u = Mathf.SmoothStep(0f, 1f, (t - 0.20f) / 0.19f);
                float tremor = Mathf.Sin(t * 175f) * 0.0028f * u;
                posX = Mathf.Lerp(0.014f, 0.040f, u) + tremor;
                posY += Mathf.Lerp(0.018f, -0.022f, u);
                pitch = Mathf.Lerp(1.8f, 4.8f, u);
                squash = Mathf.Lerp(-0.015f, -track.SquashAmp, u);
                shear = Mathf.Lerp(0f, 0.022f, u);
            }
            else if (t < rel - 0.04f)
            {
                // f2 -> pre-f3: Fierce roar lift & stretch
                float span = Mathf.Max(0.06f, (rel - 0.04f) - 0.39f);
                float u = Mathf.SmoothStep(0f, 1f, (t - 0.39f) / span);
                posX = Mathf.Lerp(0.040f, -0.018f, u);
                posY += Mathf.Lerp(-0.022f, 0.048f, u);
                pitch = Mathf.Lerp(4.8f, -5.6f, u);
                squash = Mathf.Lerp(-track.SquashAmp, track.SquashAmp * 0.85f, u);
                shear = Mathf.Lerp(0.022f, -0.020f, u);
            }
            else if (t < rel + 0.16f)
            {
                // f3 -> f4: Explosive forward thrust at release (0.60s) + snappy recoil
                float u = Mathf.Clamp01((t - (rel - 0.04f)) / 0.20f);
                float launchPeak = Mathf.Sin(Mathf.Min(1f, u * 1.45f) * Mathf.PI);
                float recoil = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 1f, u));
                posX = Mathf.Lerp(-0.018f, -track.SurgeAmpX, launchPeak) + recoil * 0.048f;
                posY += Mathf.Lerp(0.048f, 0.012f, u) + launchPeak * 0.015f;
                pitch = Mathf.Lerp(-5.6f, -2.2f, u) + recoil * 3.8f;
                squash = launchPeak * 0.045f - recoil * 0.032f;
                shear = -track.ShearAmpX * launchPeak + recoil * 0.016f;
            }
            else
            {
                // f5 -> f7: Damped spring settle smoothly back to CombatFly hover
                float span = Mathf.Max(0.15f, duration - (rel + 0.16f));
                float u = Mathf.Clamp01((t - (rel + 0.16f)) / span);
                float damp = Mathf.Exp(-u * 3.8f);
                float osc = Mathf.Cos(u * Mathf.PI * 2.2f) * damp;
                posX = 0.028f * osc;
                posY += 0.018f * Mathf.Sin(u * Mathf.PI);
                pitch = 2.4f * osc;
                squash = -0.022f * osc;
                shear = 0.014f * osc;
            }

            s.BodyOffset = new Vector2(posX, posY);
            s.PitchDeg = pitch;
            s.Scale = VolumePreservingScale(squash);
            s.ShearX = shear;
            s.BreathY = Mathf.Sin(t * 7.5f) * track.BreathAmpY;
            s.BreathX = -s.BreathY * 0.7f;
            s.TailWaveY = Mathf.Sin(t * 9.5f - track.TailWaveLag) * track.TailWaveAmp;
            s.LiftNormalized = Mathf.Clamp01(0.70f + (posY - track.BaseLift) * 4.5f);
        }

        static void EvaluateDeathDrift(in ClipMotionTrack track, float continuousClock, ref PoseMotionSample s)
        {
            float w = Mathf.Sin(continuousClock * 6.5f);
            s.BodyOffset = new Vector2(w * 0.008f, track.BaseLift + Mathf.Sin(continuousClock * 4.2f) * track.BobAmpY);
            s.PitchDeg = w * track.PitchAmpDeg;
            s.Scale = Vector2.one;
            s.TailWaveY = w * track.TailWaveAmp;
            s.LiftNormalized = 0.8f;
        }

        public static Vector2 VolumePreservingScale(float stretchY)
        {
            float sy = Mathf.Clamp(1f + stretchY, 0.92f, 1.08f);
            float sx = Mathf.Clamp(1f / Mathf.Sqrt(sy), 0.92f, 1.08f);
            return new Vector2(sx, sy);
        }
    }
}
