using System;
using System.Collections.Generic;
using System.Linq;

namespace DragonIslandReborn
{
    internal enum DragonCombatRole { Front, Middle, Rear }
    internal enum DragonMovementType { Ground, Flying }
    internal enum DragonHitEffect { None, AttackSlow, Stun, MovementSlow }
    internal enum DragonAttackDelivery { Contact, Projectile }

    internal sealed class CommonDragonSpecies
    {
        internal string SpeciesId { get; }
        internal string ElementId { get; }
        internal DragonCombatRole Role { get; }
        internal DragonMovementType Movement { get; }
        internal int MaxHealth { get; }
        internal int Damage { get; }
        internal int AttackIntervalMilliseconds { get; }
        internal double AttackRange { get; }
        internal DragonAttackDelivery Delivery { get; }
        internal DragonHitEffect Effect { get; }
        internal int EffectDurationMilliseconds { get; }
        internal int EffectBasisPoints { get; }

        internal CommonDragonSpecies(string speciesId, string elementId, DragonCombatRole role,
            DragonMovementType movement, int maxHealth, int damage, int interval, double range,
            DragonAttackDelivery delivery, DragonHitEffect effect = DragonHitEffect.None,
            int effectDuration = 0, int effectBasisPoints = 0)
        {
            SpeciesId = speciesId;
            ElementId = elementId;
            Role = role;
            Movement = movement;
            MaxHealth = maxHealth;
            Damage = damage;
            AttackIntervalMilliseconds = interval;
            AttackRange = range;
            Delivery = delivery;
            Effect = effect;
            EffectDurationMilliseconds = effectDuration;
            EffectBasisPoints = effectBasisPoints;
        }
    }

    internal static class CommonDragonCatalog
    {
        // HP, damage, range and status magnitudes are local playtest balance, not numbers transcribed from screenshots.
        static readonly IReadOnlyList<CommonDragonSpecies> Species = Array.AsReadOnly(new[]
        {
            new CommonDragonSpecies("earth_dragon", "earth", DragonCombatRole.Front, DragonMovementType.Ground,
                140, 12, 1450, 1.15, DragonAttackDelivery.Contact),
            new CommonDragonSpecies("plant_dragon", "plant", DragonCombatRole.Middle, DragonMovementType.Ground,
                110, 16, 1500, 3.00, DragonAttackDelivery.Projectile, DragonHitEffect.AttackSlow, 2000, 2500),
            new CommonDragonSpecies("thunder_dragon", "thunder", DragonCombatRole.Middle, DragonMovementType.Flying,
                105, 13, 1500, 3.00, DragonAttackDelivery.Projectile, DragonHitEffect.Stun, 450),
            new CommonDragonSpecies("fire_dragon", "fire", DragonCombatRole.Rear, DragonMovementType.Flying,
                100, 22, 1600, 5.00, DragonAttackDelivery.Projectile),
            new CommonDragonSpecies("ice_dragon", "ice", DragonCombatRole.Rear, DragonMovementType.Flying,
                100, 12, 1550, 5.00, DragonAttackDelivery.Projectile, DragonHitEffect.MovementSlow, 2000, 3500)
        });

        internal static IReadOnlyList<CommonDragonSpecies> All => Species;

        internal static CommonDragonSpecies Find(string speciesId) =>
            Species.FirstOrDefault(species => species.SpeciesId == speciesId);
    }
}
