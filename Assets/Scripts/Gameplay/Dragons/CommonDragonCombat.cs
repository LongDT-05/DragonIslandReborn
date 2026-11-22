using System;
using System.Collections.Generic;

namespace DragonIslandReborn
{
    internal enum CombatSide { Ally, Opponent }

    internal enum CombatResult
    {
        Applied, InvalidDragon, AlreadyDeployed, InvalidTime, InvalidDistance, TargetUnavailable, OutOfRange,
        AttackerUnavailable, Stunned, CoolingDown, InvalidAttack, AttackResolved, Missed
    }

    internal readonly struct CommonDragonCombatSnapshot
    {
        internal int Health { get; }
        internal int MaxHealth { get; }
        internal bool IsAlive => Health > 0;
        internal bool IsStunned { get; }
        internal int MoveRateBasisPoints { get; }
        internal int AttackRateBasisPoints { get; }
        internal bool CanStartAttack { get; }

        internal CommonDragonCombatSnapshot(int health, int maxHealth, bool stunned, int moveRate, int attackRate,
            bool canStartAttack)
        {
            Health = health;
            MaxHealth = maxHealth;
            IsStunned = stunned;
            MoveRateBasisPoints = moveRate;
            AttackRateBasisPoints = attackRate;
            CanStartAttack = canStartAttack;
        }
    }

    // One battle owns its health, timers and hit resolution. The caller supplies positions and contact events.
    internal sealed class CommonDragonCombat
    {
        const int NormalRate = 10000;

        sealed class Fighter
        {
            internal CommonDragonSpecies Species { get; }
            internal CombatSide Side { get; }
            internal int Health;
            internal long StunUntil;
            internal long MovementSlowUntil;
            internal int MovementSlowBasisPoints;
            internal long AttackSlowUntil;
            internal int AttackSlowBasisPoints;
            internal long CooldownWork;
            internal long CooldownAt;

            internal Fighter(CommonDragonSpecies species, CombatSide side)
            {
                Species = species;
                Side = side;
                Health = species.MaxHealth;
            }

            internal void UpdateCooldown(long now)
            {
                if (CooldownWork > 0)
                {
                    // Clamp elapsed to work remaining before multiplying rates. This keeps large clock jumps safe.
                    long elapsed = Math.Min(now - CooldownAt, CooldownWork);
                    long slow = Math.Max(0, Math.Min(elapsed, AttackSlowUntil - CooldownAt));
                    CooldownWork = Math.Max(0, CooldownWork - slow * (NormalRate - AttackSlowBasisPoints)
                        - (elapsed - slow) * NormalRate);
                }
                CooldownAt = now;
            }
        }

        internal sealed class Attack
        {
            readonly object owner;
            internal Guid TargetId { get; }
            internal CommonDragonSpecies Species { get; }
            internal long StartedAt { get; }
            internal bool Resolved { get; private set; }
            internal DragonAttackDelivery Delivery => Species.Delivery;

            internal Attack(object owner, Guid targetId, CommonDragonSpecies species, long startedAt)
            {
                this.owner = owner;
                TargetId = targetId;
                Species = species;
                StartedAt = startedAt;
            }

            internal bool BelongsTo(object key) => ReferenceEquals(owner, key);

            internal void MarkResolved(object key)
            {
                if (BelongsTo(key)) Resolved = true;
            }
        }

        readonly Dictionary<Guid, Fighter> fighters = new Dictionary<Guid, Fighter>();
        readonly object attackOwner = new object();
        long clock;

        internal CombatResult Deploy(OwnedDragon dragon, CombatSide side)
        {
            if (dragon == null || !dragon.IsValid || dragon.Stage != DragonStage.Adult
                || !Enum.IsDefined(typeof(CombatSide), side))
                return CombatResult.InvalidDragon;

            var species = CommonDragonCatalog.Find(dragon.SpeciesId);
            if (species == null || species.ElementId != dragon.ElementId) return CombatResult.InvalidDragon;
            if (fighters.ContainsKey(dragon.Id)) return CombatResult.AlreadyDeployed;
            fighters.Add(dragon.Id, new Fighter(species, side));
            return CombatResult.Applied;
        }

        internal CombatResult TryBeginAttack(Guid attackerId, Guid targetId, double distance, long now, out Attack attack)
        {
            attack = null;
            if (!AdvanceClock(now)) return CombatResult.InvalidTime;
            if (double.IsNaN(distance) || double.IsInfinity(distance) || distance < 0)
                return CombatResult.InvalidDistance;
            if (!fighters.TryGetValue(attackerId, out Fighter attacker) || attacker.Health <= 0)
                return CombatResult.AttackerUnavailable;
            if (!fighters.TryGetValue(targetId, out Fighter target) || target.Health <= 0 || target.Side == attacker.Side)
                return CombatResult.TargetUnavailable;
            if (now < attacker.StunUntil) return CombatResult.Stunned;
            if (distance > attacker.Species.AttackRange) return CombatResult.OutOfRange;
            attacker.UpdateCooldown(now);
            if (attacker.CooldownWork > 0) return CombatResult.CoolingDown;

            attacker.CooldownWork = (long)attacker.Species.AttackIntervalMilliseconds * NormalRate;
            attack = new Attack(attackOwner, targetId, attacker.Species, now);
            return CombatResult.Applied;
        }

        internal CombatResult ResolveAttack(Attack attack, bool madeContact, long now)
        {
            if (attack == null || !attack.BelongsTo(attackOwner)) return CombatResult.InvalidAttack;
            if (attack.Resolved) return CombatResult.AttackResolved;
            if (now < attack.StartedAt
                || (madeContact && attack.Delivery == DragonAttackDelivery.Projectile && now == attack.StartedAt)
                || !AdvanceClock(now))
                return CombatResult.InvalidTime;

            attack.MarkResolved(attackOwner);
            Fighter target = fighters[attack.TargetId];
            if (!madeContact || target.Health <= 0) return CombatResult.Missed;

            CommonDragonSpecies hit = attack.Species;
            target.Health = Math.Max(0, target.Health - hit.Damage);
            if (target.Health > 0) ApplyEffect(target, hit, now);
            return CombatResult.Applied;
        }

        internal bool TryRead(Guid id, long now, out CommonDragonCombatSnapshot snapshot)
        {
            snapshot = default;
            if (!fighters.TryGetValue(id, out Fighter fighter) || !AdvanceClock(now)) return false;

            fighter.UpdateCooldown(now);
            bool alive = fighter.Health > 0;
            bool stunned = alive && now < fighter.StunUntil;
            int moveRate = !alive || stunned ? 0 : NormalRate - (now < fighter.MovementSlowUntil ? fighter.MovementSlowBasisPoints : 0);
            int attackRate = !alive || stunned ? 0 : NormalRate - (now < fighter.AttackSlowUntil ? fighter.AttackSlowBasisPoints : 0);
            snapshot = new CommonDragonCombatSnapshot(fighter.Health, fighter.Species.MaxHealth, stunned,
                moveRate, attackRate, alive && !stunned && fighter.CooldownWork == 0);
            return true;
        }

        bool AdvanceClock(long now)
        {
            if (now < clock || now > long.MaxValue - int.MaxValue) return false;
            clock = now;
            return true;
        }

        static void ApplyEffect(Fighter target, CommonDragonSpecies hit, long now)
        {
            long until = now + hit.EffectDurationMilliseconds;
            switch (hit.Effect)
            {
                case DragonHitEffect.AttackSlow:
                    target.UpdateCooldown(now);
                    target.AttackSlowUntil = Math.Max(target.AttackSlowUntil, until);
                    target.AttackSlowBasisPoints = hit.EffectBasisPoints;
                    break;
                case DragonHitEffect.Stun:
                    target.StunUntil = Math.Max(target.StunUntil, until);
                    break;
                case DragonHitEffect.MovementSlow:
                    target.MovementSlowUntil = Math.Max(target.MovementSlowUntil, until);
                    target.MovementSlowBasisPoints = hit.EffectBasisPoints;
                    break;
            }
        }
    }
}
