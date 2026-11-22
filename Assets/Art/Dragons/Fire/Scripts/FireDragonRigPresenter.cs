using System;
using System.Collections.Generic;
using DragonIslandReborn.Contracts;
using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon
{
    /// <summary>
    /// Runtime presentation driver for Fire Dragon Adult and Baby skeletal rigs (FIRE-RIG-001).
    /// Implements IDragonRigPresenter, enforces GDB §5.1/§9.5 Baby combat restrictions,
    /// deduplicates OperationIds, manages natural blink/sleep eyelids, exposes live sockets
    /// across Left/Right facing, and adds subtle visual-only attack aim & mouth charge glow.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FireDragonRigPresenter : MonoBehaviour, IDragonRigPresenter
    {
        const int MaxOperationHistory = 32;
        const float BlinkHalfSeconds = 0.042f;
        const float BlinkClosedSeconds = 0.095f;
        const float MaxHeadAimDegrees = 20f;
        const float DeathFadeDuration = 0.65f;

        static readonly int ColorPropId = Shader.PropertyToID("_Color");
        static readonly int GlowIntensityPropId = Shader.PropertyToID("_GlowIntensity");
        static readonly int StateHash = Animator.StringToHash(FireDragonSpeciesContract.ParamState);
        static readonly int MoveSpeedHash = Animator.StringToHash(FireDragonSpeciesContract.ParamMoveSpeed);
        static readonly int GroundedHash = Animator.StringToHash(FireDragonSpeciesContract.ParamGrounded);
        static readonly int AttackTriggerHash = Animator.StringToHash(FireDragonSpeciesContract.ParamAttackTrigger);
        static readonly int AttackCancelHash = Animator.StringToHash(FireDragonSpeciesContract.ParamAttackCancel);

        [Header("Stage & Rig Identity")]
        [SerializeField] DragonVisualStage stage = DragonVisualStage.Adult;
        [SerializeField] Animator animator;
        [SerializeField] Transform rigRoot;
        [SerializeField] Transform headBone;
        [SerializeField] Transform jawBone;
        [SerializeField] Transform tailBone;

        [Header("Sockets")]
        [SerializeField] Transform mouthSocket;
        [SerializeField] Transform centerSocket;
        [SerializeField] Transform shadowSocket;
        [SerializeField] Transform overheadSocket;

        [Header("Overlays & VFX Elements")]
        [SerializeField] Renderer headClosedRenderer;
        [SerializeField] Renderer headUpperRenderer;
        [SerializeField] Renderer jawLowerRenderer;
        [SerializeField] Renderer mouthBackRenderer;
        [SerializeField] Renderer eyelidHalfRenderer;
        [SerializeField] Renderer eyelidClosedRenderer;
        [SerializeField] Renderer eyelidHungryRenderer;
        [SerializeField] Renderer hungryBubbleRenderer;
        [SerializeField] Renderer mouthGlowRenderer;
        [SerializeField] Renderer shadowRenderer;
        [SerializeField] Renderer[] bodyRenderers;
        [SerializeField] Transform[] smokePuffVisuals;

        [Header("Blink Timing")]
        [SerializeField] bool autoBlink = true;
        [SerializeField] float minBlinkInterval = 2.6f;
        [SerializeField] float maxBlinkInterval = 5.2f;

        readonly Queue<string> seenOperationQueue = new Queue<string>(MaxOperationHistory);
        readonly HashSet<string> seenOperationSet = new HashSet<string>(StringComparer.Ordinal);
        MaterialPropertyBlock tintBlock;
        FireMotionRecoveryVisual recovery;
        bool lookedForRecovery;
        float recoveryCharge;
        float recoveryAlpha = 1f;

        bool HasRecovery => recovery != null && recovery.isActiveAndEnabled;

        DragonPresentationSnapshot lastSnapshot;
        bool hasSnapshot;
        Guid dragonId;
        DragonFacing facing = DragonFacing.Left;
        DragonVisualState currentState = DragonVisualState.Idle;
        DragonExpression expression = DragonExpression.Neutral;
        long appliedRevision = -1;
        Color worldTint = Color.white;

        // Blink state
        float nextBlinkCountdown = 3.2f;
        float blinkTimer = -1f;

        // Adult Expressive Attack visual state (purely visual; never mutates gameplay)
        bool isAttackVisualActive;
        string activeAttackOperationId = string.Empty;
        float attackVisualElapsed;
        bool attackLaunchEventEmitted;
        Vector2 attackAimDirection;
        float currentHeadAimOffsetDeg;

        // Adult Death smoke-puff dissolve state (purely visual)
        bool isDeathDissolving;
        float deathElapsed;
        Vector3 baseShadowScale;
        Vector3 baseShadowLocalPos;
        bool shadowScaleCaptured;

        public Guid DragonId => dragonId;
        public DragonVisualStage Stage => stage;
        public DragonFacing Facing => facing;
        public DragonVisualState CurrentState => currentState;
        public long AppliedRevision => appliedRevision;
        public bool IsAttackVisualActive => isAttackVisualActive;

        public event Action<DragonRigEvent> OnRigVisualEvent;

        void Awake()
        {
            EnsureInit();
            ApplyFacingScale();
            SetEyelidState(false, false, false);
            UpdateHungryBubble(false, 0f);
            SyncHeadJawSlot();
            SetMouthGlow(0f);
            ResetSmokePuffs();
            ScheduleNextBlink();
        }

        void OnEnable()
        {
            EnsureInit();
            // Recover cleanly from disable/re-enable cycles (dragon-skeletal-animation.md §3/§4).
            ClearTransientVisuals();
            if (hasSnapshot)
            {
                ApplySnapshotInternal(lastSnapshot, forceAnimatorRebind: true);
            }
            else
            {
                ApplyFacingScale();
                ApplyAnimatorParameters(currentState, 0f, true);
                ApplyTintAndGlow(1f, 0f);
            }
            SyncHeadJawSlot();
            ScheduleNextBlink();
            DrawRecovery(0f);
        }

        void OnDisable()
        {
            ClearTransientVisuals();
        }

        void EnsureInit()
        {
            if (!lookedForRecovery)
            {
                recovery = GetComponent<FireMotionRecoveryVisual>();
                lookedForRecovery = true;
            }
            if (tintBlock == null)
                tintBlock = new MaterialPropertyBlock();
            if (animator == null)
                animator = GetComponent<Animator>();
            if (rigRoot == null)
                rigRoot = transform.Find("RigRoot") ?? transform;
            if (!shadowScaleCaptured && shadowRenderer != null)
            {
                baseShadowScale = shadowRenderer.transform.localScale;
                baseShadowLocalPos = shadowRenderer.transform.localPosition;
                shadowScaleCaptured = true;
            }
        }

        public void ConfigureRigReferences(
            DragonVisualStage configuredStage,
            Animator configuredAnimator,
            Transform configuredRigRoot,
            Transform configuredHeadBone,
            Transform configuredJawBone,
            Transform configuredTailBone,
            Transform configuredMouthSocket,
            Transform configuredCenterSocket,
            Transform configuredShadowSocket,
            Transform configuredOverheadSocket,
            Renderer configuredHeadClosed,
            Renderer configuredHeadUpper,
            Renderer configuredJawLower,
            Renderer configuredMouthBack,
            Renderer configuredEyelidHalf,
            Renderer configuredEyelidClosed,
            Renderer configuredEyelidHungry,
            Renderer configuredHungryBubble,
            Renderer configuredMouthGlow,
            Renderer configuredShadow,
            Renderer[] configuredBodyRenderers,
            Transform[] configuredSmokePuffs)
        {
            stage = configuredStage;
            animator = configuredAnimator;
            rigRoot = configuredRigRoot;
            headBone = configuredHeadBone;
            jawBone = configuredJawBone;
            tailBone = configuredTailBone;
            mouthSocket = configuredMouthSocket;
            centerSocket = configuredCenterSocket;
            shadowSocket = configuredShadowSocket;
            overheadSocket = configuredOverheadSocket;
            headClosedRenderer = configuredHeadClosed;
            headUpperRenderer = configuredHeadUpper;
            jawLowerRenderer = configuredJawLower;
            mouthBackRenderer = configuredMouthBack;
            eyelidHalfRenderer = configuredEyelidHalf;
            eyelidClosedRenderer = configuredEyelidClosed;
            eyelidHungryRenderer = configuredEyelidHungry;
            hungryBubbleRenderer = configuredHungryBubble;
            mouthGlowRenderer = configuredMouthGlow;
            shadowRenderer = configuredShadow;
            bodyRenderers = configuredBodyRenderers;
            smokePuffVisuals = configuredSmokePuffs;
        }

        public void ApplySnapshot(in DragonPresentationSnapshot snapshot)
        {
            EnsureInit();

            if (HasRecovery && (snapshot.Stage != stage || snapshot.SpeciesId != FireDragonSpeciesContract.SpeciesId))
            {
                EmitEvent(DragonRigEventKind.CueRejectedStageRule, string.Empty, currentState);
                return;
            }

            // Latest revision wins; ignore stale revisions for the same dragon instance.
            if (hasSnapshot && snapshot.DragonId == dragonId && snapshot.Revision < appliedRevision)
            {
                EmitEvent(DragonRigEventKind.CueRejectedStale, string.Empty, currentState);
                return;
            }

            if (snapshot.DragonId != dragonId)
            {
                seenOperationQueue.Clear();
                seenOperationSet.Clear();
                if (HasRecovery)
                {
                    recovery.ResetPhase();
                    ClearTransientVisuals();
                }
            }

            DragonVisualState sanitizedState = snapshot.State;
            if (!FireDragonSpeciesContract.IsStateAllowedForStage(stage, sanitizedState))
            {
                // GDB §5.1 / §9.5 / §12.3: Baby strictly cannot enter CombatFly, CombatAttack, or Death.
                sanitizedState = DragonVisualState.Idle;
                EmitEvent(DragonRigEventKind.CueRejectedStageRule, string.Empty, sanitizedState);
            }

            lastSnapshot = new DragonPresentationSnapshot(
                snapshot.DragonId,
                snapshot.SpeciesId,
                snapshot.ElementId,
                stage,
                sanitizedState,
                snapshot.Facing,
                snapshot.Expression,
                snapshot.MoveSpeed,
                snapshot.Grounded,
                snapshot.Revision);
            hasSnapshot = true;

            ApplySnapshotInternal(lastSnapshot, forceAnimatorRebind: false);
            DrawRecovery(0f);
            EmitEvent(DragonRigEventKind.SnapshotApplied, string.Empty, currentState);
        }

        void ApplySnapshotInternal(in DragonPresentationSnapshot snapshot, bool forceAnimatorRebind)
        {
            dragonId = snapshot.DragonId;
            appliedRevision = snapshot.Revision;
            facing = snapshot.Facing;
            expression = snapshot.Expression;
            currentState = snapshot.State;

            if (HasRecovery && currentState == DragonVisualState.Death && !isDeathDissolving)
            {
                isDeathDissolving = true;
                deathElapsed = 0f;
            }

            if (currentState != DragonVisualState.Death)
            {
                isDeathDissolving = false;
                deathElapsed = 0f;
                ResetSmokePuffs();
            }

            if (currentState != DragonVisualState.CombatAttack)
            {
                isAttackVisualActive = false;
                activeAttackOperationId = string.Empty;
                attackVisualElapsed = 0f;
                attackLaunchEventEmitted = false;
                attackAimDirection = Vector2.zero;
                SetMouthGlow(0f);
            }

            ApplyFacingScale();

            if (forceAnimatorRebind && animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }

            ApplyAnimatorParameters(currentState, snapshot.MoveSpeed, snapshot.Grounded);
            ApplyTintAndGlow(isDeathDissolving ? Mathf.Clamp01(1f - deathElapsed / DeathFadeDuration) : 1f, 0f);
            UpdateShadowForState();
        }

        public bool TryDispatchCue(in DragonPresentationCue cue)
        {
            EnsureInit();

            if (hasSnapshot && cue.DragonId != Guid.Empty && cue.DragonId != dragonId)
                return false;

            if (hasSnapshot && cue.Revision > 0 && cue.Revision < appliedRevision)
            {
                EmitEvent(DragonRigEventKind.CueRejectedStale, cue.OperationId, currentState);
                return false;
            }

            if (!FireDragonSpeciesContract.IsCueAllowedForStage(stage, cue.Kind))
            {
                EmitEvent(DragonRigEventKind.CueRejectedStageRule, cue.OperationId, currentState);
                return false;
            }

            if (HasRecovery && cue.Kind == DragonCueKind.AttackStart && currentState == DragonVisualState.Death)
                return false;

            if (HasRecovery && (cue.Kind is DragonCueKind.AttackLaunch or DragonCueKind.AttackFinish or DragonCueKind.AttackCancel)
                && (!isAttackVisualActive || cue.OperationId != activeAttackOperationId))
                return false;

            if (!string.IsNullOrEmpty(cue.OperationId) && cue.Kind != DragonCueKind.ResetToSnapshot)
            {
                // Recovery accepts different lifecycle phases of the same attack but rejects phase replays.
                string key = HasRecovery ? ((int)cue.Kind).ToString() + ":" + cue.OperationId : cue.OperationId;
                if (seenOperationSet.Contains(key))
                {
                    EmitEvent(DragonRigEventKind.CueIgnoredDuplicate, cue.OperationId, currentState);
                    return false;
                }
                RememberOperation(key);
            }

            switch (cue.Kind)
            {
                case DragonCueKind.BlinkNow:
                    TriggerBlinkNow();
                    return true;

                case DragonCueKind.EatStart:
                    currentState = DragonVisualState.Eat;
                    ApplyAnimatorParameters(currentState, 0f, true);
                    UpdateShadowForState();
                    return true;

                case DragonCueKind.AttackStart:
                    if (stage != DragonVisualStage.Adult)
                        return false;
                    isDeathDissolving = false;
                    ResetSmokePuffs();
                    isAttackVisualActive = true;
                    activeAttackOperationId = cue.OperationId;
                    attackVisualElapsed = 0f;
                    attackLaunchEventEmitted = false;
                    attackAimDirection = cue.AimDirection;
                    currentState = DragonVisualState.CombatAttack;
                    expression = DragonExpression.Fierce;
                    // Set State = CombatAttack (7) so AnyState->CombatFly (State == 6) never hijacks it!
                    ApplyAnimatorParameters(DragonVisualState.CombatAttack, 0f, false);
                    if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                    {
                        animator.ResetTrigger(AttackCancelHash);
                        animator.SetTrigger(AttackTriggerHash);
                    }
                    UpdateShadowForState();
                    return true;

                case DragonCueKind.AttackLaunch:
                    if (stage != DragonVisualStage.Adult)
                        return false;
                    if (!attackLaunchEventEmitted)
                    {
                        attackLaunchEventEmitted = true;
                        if (HasRecovery)
                        {
                            attackVisualElapsed = Mathf.Max(attackVisualElapsed, FireMotionSheet.Release);
                            DrawRecovery(0f);
                        }
                        EmitEvent(DragonRigEventKind.AttackLaunchMarker, cue.OperationId, currentState);
                    }
                    return true;

                case DragonCueKind.AttackFinish:
                    if (stage != DragonVisualStage.Adult)
                        return false;
                    CompleteAttackVisual(cue.OperationId);
                    return true;

                case DragonCueKind.AttackCancel:
                    if (stage != DragonVisualStage.Adult)
                        return false;
                    isAttackVisualActive = false;
                    activeAttackOperationId = string.Empty;
                    attackVisualElapsed = 0f;
                    attackLaunchEventEmitted = false;
                    attackAimDirection = Vector2.zero;
                    currentState = DragonVisualState.CombatFly;
                    expression = DragonExpression.Neutral;
                    SetMouthGlow(0f);
                    if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                    {
                        animator.ResetTrigger(AttackTriggerHash);
                        animator.SetTrigger(AttackCancelHash);
                    }
                    ApplyAnimatorParameters(currentState, 0f, false);
                    return true;

                case DragonCueKind.DeathStart:
                    if (stage != DragonVisualStage.Adult)
                        return false;
                    isAttackVisualActive = false;
                    SetMouthGlow(0f);
                    currentState = DragonVisualState.Death;
                    isDeathDissolving = true;
                    deathElapsed = 0f;
                    ApplyAnimatorParameters(DragonVisualState.CombatFly, 0f, false);
                    return true;

                case DragonCueKind.ResetToSnapshot:
                    ClearTransientVisuals();
                    if (hasSnapshot)
                        ApplySnapshotInternal(lastSnapshot, forceAnimatorRebind: true);
                    else
                    {
                        currentState = DragonVisualState.Idle;
                        ApplyAnimatorParameters(currentState, 0f, true);
                        ApplyTintAndGlow(1f, 0f);
                    }
                    return true;

                default:
                    return false;
            }
        }

        public bool TryGetSocketWorldPose(DragonSocketRole role, out Vector3 worldPosition, out Vector2 forwardDirection)
        {
            EnsureInit();
            Vector2 baseForward = facing == DragonFacing.Left ? Vector2.left : Vector2.right;
            Transform socket = ResolveSocket(role);

            if (socket == null)
            {
                worldPosition = transform.position;
                forwardDirection = baseForward;
                return false;
            }

            worldPosition = socket.position;
            if (role == DragonSocketRole.Mouth && HasRecovery && recovery.TryMouth(attackVisualElapsed, out Vector3 recoveredMouth))
                worldPosition = recoveredMouth;

            if (role == DragonSocketRole.Mouth)
            {
                if (attackAimDirection.sqrMagnitude > 0.0001f)
                {
                    Vector2 norm = attackAimDirection.normalized;
                    // Keep forward direction consistent with current facing hemisphere
                    if ((facing == DragonFacing.Left && norm.x <= 0.15f) ||
                        (facing == DragonFacing.Right && norm.x >= -0.15f))
                    {
                        forwardDirection = norm;
                        return true;
                    }
                }

                // Derive forward from socket local -X (art faces Left) transformed to world
                if (HasRecovery && recovery.MotionAvailable)
                {
                    forwardDirection = baseForward;
                    return true;
                }

                Vector3 worldDir = socket.TransformDirection(Vector3.left);
                Vector2 dir2 = new Vector2(worldDir.x, worldDir.y);
                forwardDirection = dir2.sqrMagnitude > 0.0001f ? dir2.normalized : baseForward;
                return true;
            }

            forwardDirection = baseForward;
            return true;
        }

        public void SetWorldTint(Color tint)
        {
            EnsureInit();
            worldTint = tint;
            float alpha = isDeathDissolving ? Mathf.Clamp01(1f - deathElapsed / DeathFadeDuration) : 1f;
            float glow = isAttackVisualActive ? EvaluateAttackGlow(attackVisualElapsed) : 0f;
            ApplyTintAndGlow(alpha, glow);
            DrawRecovery(0f);
        }

        public void TriggerBlinkNow()
        {
            blinkTimer = 0f;
        }

        /// <summary>
        /// Deterministic pose evaluation helper used by Editor QA tooling and unit verification.
        /// </summary>
        public void ForceVisualStateForPreview(DragonVisualState state, DragonFacing newFacing, bool forceEyesClosed = false, float attackSampleTime = -1f)
        {
            EnsureInit();
            DragonVisualState sanitized = FireDragonSpeciesContract.IsStateAllowedForStage(stage, state)
                ? state
                : DragonVisualState.Idle;
            facing = newFacing;
            currentState = sanitized;
            isDeathDissolving = sanitized == DragonVisualState.Death;
            deathElapsed = isDeathDissolving ? DeathFadeDuration * 0.45f : 0f;
            isAttackVisualActive = sanitized == DragonVisualState.CombatAttack;
            attackVisualElapsed = isAttackVisualActive
                ? (attackSampleTime >= 0f
                    ? attackSampleTime
                    : FireDragonSpeciesContract.AdultAttackClipDuration * FireDragonSpeciesContract.AdultAttackLaunchNormalizedTime)
                : 0f;
            ApplyFacingScale();
            ApplyAnimatorParameters(sanitized, sanitized == DragonVisualState.Walk ? 1f : 0f,
                sanitized != DragonVisualState.Fly && sanitized != DragonVisualState.CombatFly && sanitized != DragonVisualState.CombatAttack);

            bool sleepOrRest = forceEyesClosed || sanitized == DragonVisualState.Rest || sanitized == DragonVisualState.Sleep;
            bool hungry = !sleepOrRest && sanitized == DragonVisualState.Hungry;
            SetEyelidState(false, sleepOrRest, hungry);
            UpdateHungryBubble(hungry, 0.35f);
            float glow = isAttackVisualActive ? EvaluateAttackGlow(attackVisualElapsed) : 0f;
            SetMouthGlow(glow);
            ApplyTintAndGlow(isDeathDissolving ? 0.55f : 1f, glow * 0.25f);
            UpdateShadowForState();
            if (isDeathDissolving)
                UpdateSmokePuffs(deathElapsed / DeathFadeDuration);
            else
                ResetSmokePuffs();
            SyncHeadJawSlot();
            DrawRecovery(0f, Mathf.Max(attackSampleTime, 0f));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateBlink(dt);
            UpdateHungryBubble(currentState == DragonVisualState.Hungry || expression == DragonExpression.Hungry, Time.time);
            UpdateAttackVisual(dt);
            UpdateDeathVisual(dt);
            DrawRecovery(dt);
        }

        void LateUpdate()
        {
            if (HasRecovery && recovery.MotionAvailable)
                return;
            UpdateHeadAimAdditive();
            SyncHeadJawSlot();
        }

        void DrawRecovery(float dt, float sample = -1f)
        {
            if (recovery == null) return;
            bool closed = currentState == DragonVisualState.Sleep || currentState == DragonVisualState.Rest
                || expression == DragonExpression.Relaxed;
            bool hungry = currentState == DragonVisualState.Hungry || expression == DragonExpression.Hungry;
            recovery.SetTint(new Color(worldTint.r, worldTint.g, worldTint.b, worldTint.a * recoveryAlpha));
            recovery.Draw(rigRoot, stage, currentState, dt, attackVisualElapsed, blinkTimer, closed, hungry, recoveryCharge, sample, attackAimDirection);
            if (animator != null)
                animator.enabled = !recovery.MotionAvailable;
            if (bodyRenderers != null)
                foreach (Renderer renderer in bodyRenderers)
                    HideBehindRecovery(renderer);
            HideBehindRecovery(hungryBubbleRenderer);
            HideBehindRecovery(mouthGlowRenderer);
            if (recovery.MotionAvailable)
                UpdateShadowForState();
        }

        void HideBehindRecovery(Renderer renderer)
        {
            if (renderer != null && renderer != shadowRenderer)
                renderer.forceRenderingOff = recovery.MotionAvailable;
        }

        /// <summary>
        /// Swaps seamlessly between the unbroken approved closed-smile head (when jaw angle &lt;= 4.5°)
        /// and the true split-jaw upper skull + articulated lower jaw + tongue (when jaw opens in Eat / Attack).
        /// Guarantees 100% intact closed silhouette with zero missing chin AND genuine articulated jaw opening!
        /// </summary>
        public void SyncHeadJawSlot()
        {
            if (headClosedRenderer == null || headUpperRenderer == null)
                return;

            float jawDeg = 0f;
            if (jawBone != null)
            {
                jawDeg = jawBone.localEulerAngles.z;
                if (jawDeg > 180f) jawDeg -= 360f;
            }

            bool mouthOpen = jawDeg > 4.5f;
            headClosedRenderer.enabled = !mouthOpen;
            headUpperRenderer.enabled = mouthOpen;
            if (jawLowerRenderer != null)
                jawLowerRenderer.enabled = mouthOpen;
            if (mouthBackRenderer != null)
                mouthBackRenderer.enabled = mouthOpen;
        }

        void UpdateBlink(float dt)
        {
            bool forcedClosed = currentState == DragonVisualState.Sleep
                || currentState == DragonVisualState.Rest
                || expression == DragonExpression.Relaxed;

            if (forcedClosed)
            {
                blinkTimer = -1f;
                SetEyelidState(false, true);
                return;
            }

            if (isAttackVisualActive || currentState == DragonVisualState.Death)
            {
                blinkTimer = -1f;
                SetEyelidState(false, false);
                return;
            }

            bool hungry = currentState == DragonVisualState.Hungry || expression == DragonExpression.Hungry;
            if (hungry)
            {
                if (blinkTimer >= 0f)
                {
                    blinkTimer += dt;
                    float tHalf1 = BlinkHalfSeconds;
                    float tClosed = tHalf1 + BlinkClosedSeconds;
                    float tTotal = tClosed + BlinkHalfSeconds;
                    if (blinkTimer < tHalf1) SetEyelidState(true, false, false);
                    else if (blinkTimer < tClosed) SetEyelidState(false, true, false);
                    else if (blinkTimer < tTotal) SetEyelidState(true, false, false);
                    else { blinkTimer = -1f; SetEyelidState(false, false, true); ScheduleNextBlink(); }
                    return;
                }
                SetEyelidState(false, false, true);
                if (!autoBlink) return;
                nextBlinkCountdown -= dt;
                if (nextBlinkCountdown <= 0f) blinkTimer = 0f;
                return;
            }

            if (blinkTimer >= 0f)
            {
                blinkTimer += dt;
                float tHalf1 = BlinkHalfSeconds;
                float tClosed = tHalf1 + BlinkClosedSeconds;
                float tTotal = tClosed + BlinkHalfSeconds;

                if (blinkTimer < tHalf1)
                    SetEyelidState(true, false, false);
                else if (blinkTimer < tClosed)
                    SetEyelidState(false, true, false);
                else if (blinkTimer < tTotal)
                    SetEyelidState(true, false, false);
                else
                {
                    blinkTimer = -1f;
                    SetEyelidState(false, false, false);
                    ScheduleNextBlink();
                }
                return;
            }

            SetEyelidState(false, false, false);
            if (!autoBlink) return;

            nextBlinkCountdown -= dt;
            if (nextBlinkCountdown <= 0f)
                blinkTimer = 0f;
        }

        void UpdateAttackVisual(float dt)
        {
            if (!isAttackVisualActive) return;

            attackVisualElapsed += dt;
            float duration = HasRecovery ? recovery.AttackDuration : FireDragonSpeciesContract.AdultAttackClipDuration;
            float launch = HasRecovery ? FireMotionSheet.Release : duration * FireDragonSpeciesContract.AdultAttackLaunchNormalizedTime;

            float glow = EvaluateAttackGlow(attackVisualElapsed);
            SetMouthGlow(glow);
            ApplyTintAndGlow(1f, glow * 0.42f);

            if (!attackLaunchEventEmitted && attackVisualElapsed >= launch)
            {
                attackLaunchEventEmitted = true;
                DrawRecovery(0f);
                EmitEvent(DragonRigEventKind.AttackLaunchMarker, activeAttackOperationId, currentState);
            }

            if (attackVisualElapsed >= duration)
            {
                CompleteAttackVisual(activeAttackOperationId);
            }
        }

        void CompleteAttackVisual(string operationId)
        {
            isAttackVisualActive = false;
            activeAttackOperationId = string.Empty;
            attackVisualElapsed = 0f;
            attackAimDirection = Vector2.zero;
            currentState = DragonVisualState.CombatFly;
            expression = DragonExpression.Neutral;
            SetMouthGlow(0f);
            ApplyTintAndGlow(1f, 0f);
            ApplyAnimatorParameters(currentState, 0f, false);
            EmitEvent(DragonRigEventKind.AttackVisualFinished, operationId, currentState);
        }

        void UpdateDeathVisual(float dt)
        {
            if (!isDeathDissolving) return;

            deathElapsed += dt;
            float t = Mathf.Clamp01(deathElapsed / DeathFadeDuration);
            float bodyAlpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0f, 1f, t * 1.15f));
            ApplyTintAndGlow(bodyAlpha, 0f);
            UpdateSmokePuffs(t);

            if (shadowRenderer != null)
                shadowRenderer.enabled = bodyAlpha > 0.05f;
        }

        void UpdateHeadAimAdditive()
        {
            if (headBone == null) return;

            float targetDeg = 0f;
            if (isAttackVisualActive && attackAimDirection.sqrMagnitude > 0.0001f)
            {
                Vector2 dir = attackAimDirection.normalized;
                float localX = facing == DragonFacing.Left ? -dir.x : dir.x;
                float angle = Mathf.Atan2(dir.y, Mathf.Max(0.25f, localX)) * Mathf.Rad2Deg;
                // Because art faces -X, pitching nose UP is negative Z rotation in local space
                targetDeg = Mathf.Clamp(-angle, -MaxHeadAimDegrees, MaxHeadAimDegrees);
            }

            currentHeadAimOffsetDeg = Mathf.MoveTowards(currentHeadAimOffsetDeg, targetDeg, Time.deltaTime * 220f);
            if (Mathf.Abs(currentHeadAimOffsetDeg) > 0.01f)
            {
                headBone.localRotation *= Quaternion.Euler(0f, 0f, currentHeadAimOffsetDeg);
            }
        }

        float EvaluateAttackGlow(float elapsed)
        {
            if (HasRecovery)
            {
                float release = FireMotionSheet.Release;
                return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, release, elapsed))
                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(release, .78f, elapsed)));
            }
            float norm = Mathf.Clamp01(elapsed / FireDragonSpeciesContract.AdultAttackClipDuration);
            if (norm < 0.14f || norm > 0.72f) return 0f;
            if (norm < 0.48f)
                return Mathf.SmoothStep(0f, 1f, (norm - 0.14f) / 0.34f);
            return Mathf.SmoothStep(1f, 0f, (norm - 0.48f) / 0.24f);
        }

        void ApplyFacingScale()
        {
            if (rigRoot == null) return;
            Vector3 s = rigRoot.localScale;
            float magX = Mathf.Max(0.001f, Mathf.Abs(s.x));
            s.x = facing == DragonFacing.Left ? magX : -magX;
            rigRoot.localScale = s;
        }

        void ApplyAnimatorParameters(DragonVisualState state, float moveSpeed, bool grounded)
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
                return;

            animator.SetInteger(StateHash, (int)state);
            animator.SetFloat(MoveSpeedHash, moveSpeed);
            animator.SetBool(GroundedHash, grounded);
        }

        void SetEyelidState(bool halfVisible, bool closedVisible, bool hungryVisible = false)
        {
            if (eyelidHalfRenderer != null)
                eyelidHalfRenderer.enabled = halfVisible;
            if (eyelidClosedRenderer != null)
                eyelidClosedRenderer.enabled = closedVisible;
            if (eyelidHungryRenderer != null)
                eyelidHungryRenderer.enabled = hungryVisible && !halfVisible && !closedVisible;
        }

        void UpdateHungryBubble(bool visible, float t)
        {
            if (hungryBubbleRenderer == null) return;
            bool show = visible && !isDeathDissolving && !isAttackVisualActive;
            hungryBubbleRenderer.enabled = show;
            if (!show) return;
            float bob = Mathf.Sin(t * 2.4f) * 0.032f;
            float pulse = 1f + Mathf.Sin(t * 4.8f) * 0.045f;
            hungryBubbleRenderer.transform.localPosition = new Vector3(0.02f, 0.12f + bob, -0.04f);
            // Keep bubble unflipped horizontally so the meat/thought icon reads naturally both Left & Right
            float flipX = (rigRoot != null && rigRoot.localScale.x < 0f) ? -1f : 1f;
            hungryBubbleRenderer.transform.localScale = new Vector3(0.28f * pulse * flipX, 0.28f * pulse, 1f);
        }

        void SetMouthGlow(float intensity)
        {
            recoveryCharge = intensity;
            if (mouthGlowRenderer == null) return;
            bool visible = intensity > 0.02f;
            mouthGlowRenderer.enabled = visible;
            if (!visible) return;

            float scale = Mathf.Lerp(0.18f, 0.56f, intensity);
            mouthGlowRenderer.transform.localScale = new Vector3(scale, scale, 1f);
            tintBlock.Clear();
            tintBlock.SetColor(ColorPropId, new Color(1f, 0.86f, 0.35f, Mathf.Clamp01(intensity * 0.88f)));
            tintBlock.SetFloat(GlowIntensityPropId, intensity * 0.95f);
            mouthGlowRenderer.SetPropertyBlock(tintBlock);
        }

        void ApplyTintAndGlow(float alphaMultiplier, float glowIntensity)
        {
            recoveryAlpha = alphaMultiplier;
            if (bodyRenderers == null) return;
            Color finalColor = new Color(worldTint.r, worldTint.g, worldTint.b, worldTint.a * alphaMultiplier);

            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                Renderer r = bodyRenderers[i];
                if (r == null) continue;
                tintBlock.Clear();
                tintBlock.SetColor(ColorPropId, finalColor);
                tintBlock.SetFloat(GlowIntensityPropId, glowIntensity);
                r.SetPropertyBlock(tintBlock);
            }
        }

        void UpdateShadowForState()
        {
            if (shadowRenderer == null) return;
            if (isDeathDissolving) return;

            shadowRenderer.enabled = true;
            bool flying = currentState == DragonVisualState.Fly
                || currentState == DragonVisualState.CombatFly
                || currentState == DragonVisualState.CombatAttack;
            float liftNorm = (HasRecovery && recovery.MotionAvailable)
                ? recovery.CurrentLiftNormalized
                : (flying ? 1f : 0f);
            float factor = Mathf.Lerp(1.0f, 0.64f, liftNorm);
            Vector3 baseScale = shadowScaleCaptured ? baseShadowScale : new Vector3(0.86f, 0.22f, 1f);
            shadowRenderer.transform.localScale = new Vector3(baseScale.x * factor, baseScale.y * factor, 1f);

            if (shadowScaleCaptured)
            {
                float xShift = (HasRecovery && recovery.MotionAvailable)
                    ? recovery.CurrentBodyOffsetX * 0.65f * (facing == DragonFacing.Right ? -1f : 1f)
                    : 0f;
                shadowRenderer.transform.localPosition = new Vector3(baseShadowLocalPos.x + xShift, baseShadowLocalPos.y, baseShadowLocalPos.z);
            }

            tintBlock.Clear();
            tintBlock.SetColor(ColorPropId, new Color(0.05f, 0.03f, 0.05f, Mathf.Lerp(0.44f, 0.21f, liftNorm)));
            tintBlock.SetFloat(GlowIntensityPropId, 0f);
            shadowRenderer.SetPropertyBlock(tintBlock);
        }

        void UpdateSmokePuffs(float t)
        {
            if (smokePuffVisuals == null || smokePuffVisuals.Length == 0) return;

            for (int i = 0; i < smokePuffVisuals.Length; i++)
            {
                Transform puff = smokePuffVisuals[i];
                if (puff == null) continue;
                var r = puff.GetComponent<Renderer>();
                if (r == null) continue;

                r.enabled = t > 0.01f && t < 0.99f;
                float angle = i * (Mathf.PI * 2f / smokePuffVisuals.Length) + 0.45f;
                float radius = Mathf.SmoothStep(0.05f, 0.68f, t) * (0.75f + (i % 2) * 0.35f);
                puff.localPosition = new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * 0.72f + t * 0.38f,
                    -0.05f);
                float puffScale = Mathf.Lerp(0.35f, 1.35f, Mathf.SmoothStep(0f, 1f, t));
                puff.localScale = new Vector3(puffScale, puffScale, 1f);

                float alpha = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.85f;
                tintBlock.Clear();
                tintBlock.SetColor(ColorPropId, new Color(0.92f, 0.86f, 0.82f, alpha));
                r.SetPropertyBlock(tintBlock);
            }
        }

        void ResetSmokePuffs()
        {
            if (smokePuffVisuals == null) return;
            for (int i = 0; i < smokePuffVisuals.Length; i++)
            {
                if (smokePuffVisuals[i] == null) continue;
                var r = smokePuffVisuals[i].GetComponent<Renderer>();
                if (r != null) r.enabled = false;
                smokePuffVisuals[i].localPosition = Vector3.zero;
                smokePuffVisuals[i].localScale = Vector3.one * 0.35f;
            }
        }

        void ClearTransientVisuals()
        {
            blinkTimer = -1f;
            isAttackVisualActive = false;
            activeAttackOperationId = string.Empty;
            attackVisualElapsed = 0f;
            attackLaunchEventEmitted = false;
            attackAimDirection = Vector2.zero;
            currentHeadAimOffsetDeg = 0f;
            isDeathDissolving = false;
            deathElapsed = 0f;
            SetEyelidState(false, false, false);
            UpdateHungryBubble(false, 0f);
            SetMouthGlow(0f);
            ResetSmokePuffs();
        }

        void ScheduleNextBlink()
        {
            float lo = Mathf.Max(0.8f, minBlinkInterval);
            float hi = Mathf.Max(lo + 0.2f, maxBlinkInterval);
            nextBlinkCountdown = UnityEngine.Random.Range(lo, hi);
        }

        void RememberOperation(string opId)
        {
            seenOperationSet.Add(opId);
            seenOperationQueue.Enqueue(opId);
            while (seenOperationQueue.Count > MaxOperationHistory)
            {
                string oldest = seenOperationQueue.Dequeue();
                seenOperationSet.Remove(oldest);
            }
        }

        Transform ResolveSocket(DragonSocketRole role)
        {
            switch (role)
            {
                case DragonSocketRole.Mouth: return mouthSocket;
                case DragonSocketRole.Center: return centerSocket;
                case DragonSocketRole.Shadow: return shadowSocket;
                case DragonSocketRole.Overhead: return overheadSocket;
                default: return centerSocket;
            }
        }

        void EmitEvent(DragonRigEventKind kind, string operationId, DragonVisualState state)
        {
            TryGetSocketWorldPose(
                kind == DragonRigEventKind.AttackLaunchMarker ? DragonSocketRole.Mouth : DragonSocketRole.Center,
                out Vector3 pos,
                out Vector2 fwd);
            OnRigVisualEvent?.Invoke(new DragonRigEvent(dragonId, operationId, kind, state, pos, fwd));
        }
    }
}
