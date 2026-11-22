using System;
using UnityEngine;

namespace DragonIslandReborn.Contracts
{
    /// <summary>
    /// Shared presentation stage mirroring gameplay Baby/Adult rules (GDB §5.1).
    /// Baby is strictly restricted to island presentation states and never enters combat.
    /// </summary>
    public enum DragonVisualStage
    {
        Baby = 0,
        Adult = 1
    }

    /// <summary>
    /// Horizontal 2D facing convention (GDB §3.4). Approved Fire Dragon art faces Left by default.
    /// </summary>
    public enum DragonFacing
    {
        Left = 0,
        Right = 1
    }

    /// <summary>
    /// Authoritative visual presentation states driven by gameplay snapshots and cues.
    /// </summary>
    public enum DragonVisualState
    {
        Idle = 0,
        Walk = 1,
        Fly = 2,
        Eat = 3,
        Rest = 4,
        Sleep = 5,
        CombatFly = 6,
        CombatAttack = 7,
        Death = 8,
        Hungry = 9
    }

    /// <summary>
    /// Expressive visual overlays layered cleanly over base skeletal states.
    /// </summary>
    public enum DragonExpression
    {
        Neutral = 0,
        Happy = 1,
        Surprised = 2,
        Relaxed = 3,
        Fierce = 4,
        Hungry = 5
    }

    /// <summary>
    /// Named rig sockets exposed to VFX, projectile spawning and UI anchoring.
    /// </summary>
    public enum DragonSocketRole
    {
        Mouth = 0,
        Center = 1,
        Shadow = 2,
        Overhead = 3
    }

    /// <summary>
    /// One-shot visual cue kinds dispatched from gameplay or integration adapters.
    /// </summary>
    public enum DragonCueKind
    {
        AttackStart = 0,
        AttackLaunch = 1,
        AttackFinish = 2,
        AttackCancel = 3,
        EatStart = 4,
        BlinkNow = 5,
        DeathStart = 6,
        ResetToSnapshot = 7
    }

    /// <summary>
    /// Visual-only diagnostic and synchronization markers emitted by a dragon rig presenter.
    /// Presentation never mutates gameplay state or calculates combat outcomes.
    /// </summary>
    public enum DragonRigEventKind
    {
        SnapshotApplied = 0,
        AttackLaunchMarker = 1,
        AttackVisualFinished = 2,
        CueIgnoredDuplicate = 3,
        CueRejectedStageRule = 4,
        CueRejectedStale = 5
    }

    /// <summary>
    /// Immutable presentation snapshot owned by gameplay/integration and consumed by dragon rigs.
    /// Re-applied on enable/reconnect so visual state recovers cleanly with latest revision winning.
    /// </summary>
    public readonly struct DragonPresentationSnapshot
    {
        public Guid DragonId { get; }
        public string SpeciesId { get; }
        public string ElementId { get; }
        public DragonVisualStage Stage { get; }
        public DragonVisualState State { get; }
        public DragonFacing Facing { get; }
        public DragonExpression Expression { get; }
        public float MoveSpeed { get; }
        public bool Grounded { get; }
        public long Revision { get; }

        public DragonPresentationSnapshot(
            Guid dragonId,
            string speciesId,
            string elementId,
            DragonVisualStage stage,
            DragonVisualState state,
            DragonFacing facing,
            DragonExpression expression,
            float moveSpeed,
            bool grounded,
            long revision)
        {
            DragonId = dragonId;
            SpeciesId = string.IsNullOrEmpty(speciesId) ? FireDragonSpeciesContract.SpeciesId : speciesId;
            ElementId = string.IsNullOrEmpty(elementId) ? FireDragonSpeciesContract.ElementId : elementId;
            Stage = stage;
            State = state;
            Facing = facing;
            Expression = expression;
            MoveSpeed = Mathf.Max(0f, moveSpeed);
            Grounded = grounded;
            Revision = revision;
        }
    }

    /// <summary>
    /// Deduplicated presentation cue carrying an OperationId so retries never replay VFX/attacks twice.
    /// </summary>
    public readonly struct DragonPresentationCue
    {
        public Guid DragonId { get; }
        public string OperationId { get; }
        public DragonCueKind Kind { get; }
        public long Revision { get; }
        public Vector2 AimDirection { get; }

        public DragonPresentationCue(
            Guid dragonId,
            string operationId,
            DragonCueKind kind,
            long revision,
            Vector2 aimDirection = default)
        {
            DragonId = dragonId;
            OperationId = operationId ?? string.Empty;
            Kind = kind;
            Revision = revision;
            AimDirection = aimDirection;
        }
    }

    /// <summary>
    /// Read-only notification emitted when a visual marker is reached or a cue is rejected/deduplicated.
    /// </summary>
    public readonly struct DragonRigEvent
    {
        public Guid DragonId { get; }
        public string OperationId { get; }
        public DragonRigEventKind Kind { get; }
        public DragonVisualState State { get; }
        public Vector3 SocketWorldPosition { get; }
        public Vector2 SocketForward { get; }

        public DragonRigEvent(
            Guid dragonId,
            string operationId,
            DragonRigEventKind kind,
            DragonVisualState state,
            Vector3 socketWorldPosition,
            Vector2 socketForward)
        {
            DragonId = dragonId;
            OperationId = operationId ?? string.Empty;
            Kind = kind;
            State = state;
            SocketWorldPosition = socketWorldPosition;
            SocketForward = socketForward;
        }
    }

    /// <summary>
    /// Shared presentation contract implemented by articulated dragon rig prefabs.
    /// Gameplay owns rules, damage, cooldowns, positioning and persistence;
    /// the rig presenter only mirrors state, plays clips, exposes sockets and reports visual markers.
    /// </summary>
    public interface IDragonRigPresenter
    {
        Guid DragonId { get; }
        DragonVisualStage Stage { get; }
        DragonFacing Facing { get; }
        DragonVisualState CurrentState { get; }
        long AppliedRevision { get; }
        bool IsAttackVisualActive { get; }

        void ApplySnapshot(in DragonPresentationSnapshot snapshot);
        bool TryDispatchCue(in DragonPresentationCue cue);
        bool TryGetSocketWorldPose(DragonSocketRole role, out Vector3 worldPosition, out Vector2 forwardDirection);
        void SetWorldTint(Color tint);

        event Action<DragonRigEvent> OnRigVisualEvent;
    }

    /// <summary>
    /// Shared constants and Animator parameter contract for Fire Dragon Adult and Baby rigs (FIRE-RIG-001).
    /// </summary>
    public static class FireDragonSpeciesContract
    {
        public const string SpeciesId = "fire_dragon";
        public const string ElementId = "fire";

        // Provisional display scales recorded in GDB §9.1.
        public const float AdultDisplayScale = 1.50f;
        public const float BabyDisplayScale = 0.96f;

        // Normalized launch peak in Adult_CombatAttack.anim (mouth fully open at visual lunge peak).
        public const float AdultAttackLaunchNormalizedTime = 0.48f;
        public const float AdultAttackClipDuration = 0.95f;

        // Animator parameter names shared across FireDragonAdult.controller and FireDragonBaby.controller.
        public const string ParamState = "State";
        public const string ParamMoveSpeed = "MoveSpeed";
        public const string ParamGrounded = "Grounded";
        public const string ParamAttackTrigger = "AttackTrigger";
        public const string ParamAttackCancel = "AttackCancel";

        public static bool IsStateAllowedForStage(DragonVisualStage stage, DragonVisualState state)
        {
            if (stage == DragonVisualStage.Baby)
            {
                return state != DragonVisualState.CombatFly
                    && state != DragonVisualState.CombatAttack
                    && state != DragonVisualState.Death;
            }
            return true;
        }

        public static bool IsCueAllowedForStage(DragonVisualStage stage, DragonCueKind kind)
        {
            if (stage == DragonVisualStage.Baby)
            {
                return kind != DragonCueKind.AttackStart
                    && kind != DragonCueKind.AttackLaunch
                    && kind != DragonCueKind.AttackFinish
                    && kind != DragonCueKind.AttackCancel
                    && kind != DragonCueKind.DeathStart;
            }
            return true;
        }
    }
}
