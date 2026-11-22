using System;
using System.Linq;

namespace DragonIslandReborn
{
    internal static class CommonDragonCombatChecks
    {
        internal static void Run(Action<string> log)
        {
            CatalogAndDeployment();
            log("COMMON-COMBAT-001 CATALOG PASS");
            DamageAndContact();
            log("COMMON-COMBAT-001 IMPACT PASS");
            AttackSlow();
            log("COMMON-COMBAT-001 ATTACK-SLOW PASS");
            StunAndMovementSlow();
            log("COMMON-COMBAT-001 STATUS PASS");
            log("COMMON-COMBAT-001 PASS 4/4");
        }

        static void CatalogAndDeployment()
        {
            Check(CommonDragonCatalog.All.Count == 5, "Five common species");
            Check(CommonDragonCatalog.All.Select(species => species.MaxHealth).SequenceEqual(new[] { 140, 110, 105, 100, 100 }),
                "Playtest HP by species");
            var battle = new CommonDragonCombat();
            var baby = Dragon("fire", DragonStage.Baby);
            Check(battle.Deploy(baby, CombatSide.Ally) == CombatResult.InvalidDragon, "Baby deployment rejected");
            var adult = Dragon("fire");
            Check(battle.Deploy(adult, CombatSide.Ally) == CombatResult.Applied, "Adult from bag can fight");
            Check(battle.Deploy(adult, CombatSide.Opponent) == CombatResult.AlreadyDeployed, "No duplicate deployment");
            Check(Read(battle, adult, 0).Health == 100, "Adult starts at full species HP");
        }

        static void DamageAndContact()
        {
            var battle = new CommonDragonCombat();
            var fire = Add(battle, "fire", CombatSide.Ally);
            var ally = Add(battle, "earth", CombatSide.Ally);
            var target = Add(battle, "ice", CombatSide.Opponent);
            Check(battle.TryBeginAttack(fire.Id, ally.Id, 1, 0, out _) == CombatResult.TargetUnavailable,
                "Cannot target an ally");
            Check(battle.TryBeginAttack(fire.Id, target.Id, 6, 0, out _) == CombatResult.OutOfRange,
                "Range is checked at launch");
            Check(battle.ResolveAttack(Begin(battle, ally, target, 0), true, 0) == CombatResult.Applied,
                "Earth contact can resolve immediately");
            var projectile = Begin(battle, fire, target, 0);
            Check(Read(battle, target, 0).Health == 88, "No fire damage at launch");
            Check(battle.ResolveAttack(projectile, true, 0) == CombatResult.InvalidTime, "Fire projectile has travel time");
            Check(new CommonDragonCombat().ResolveAttack(projectile, true, 1) == CombatResult.InvalidAttack,
                "A different battle cannot resolve the hit");
            Check(battle.ResolveAttack(projectile, true, 1) == CombatResult.Applied, "Fire damages on impact");
            Check(battle.ResolveAttack(projectile, true, 2) == CombatResult.AttackResolved, "A hit applies only once");
            var hit = Read(battle, target, 2);
            Check(hit.Health == 66 && hit.MoveRateBasisPoints == 10000 && hit.AttackRateBasisPoints == 10000 && !hit.IsStunned,
                "Earth and Fire deal damage without an extra debuff");
            Check(battle.ResolveAttack(Begin(battle, fire, target, 1600), false, 1601) == CombatResult.Missed,
                "A missed projectile deals no damage");
            Check(Read(battle, target, 1601).Health == 66, "HP after miss");
            for (int time = 3200; time <= 6400; time += 1600)
                Check(battle.ResolveAttack(Begin(battle, fire, target, time), true, time + 1) == CombatResult.Applied,
                    "Fire attack after cooldown");
            Check(Read(battle, target, 6401).Health == 0, "Lethal damage stops at zero HP");
            Check(battle.TryBeginAttack(fire.Id, target.Id, 1, 8000, out _) == CombatResult.TargetUnavailable,
                "Defeated target cannot be attacked");
        }

        static void AttackSlow()
        {
            var battle = new CommonDragonCombat();
            var fire = Add(battle, "fire", CombatSide.Ally);
            var plant = Add(battle, "plant", CombatSide.Opponent);
            Begin(battle, fire, plant, 0);
            var attack = Begin(battle, plant, fire, 0);
            Check(Read(battle, fire, 99).AttackRateBasisPoints == 10000, "No slow before the hit");
            Check(battle.ResolveAttack(attack, true, 100) == CombatResult.Applied, "Plant hit");
            var afflicted = Read(battle, fire, 100);
            Check(afflicted.AttackRateBasisPoints == 7500 && afflicted.MoveRateBasisPoints == 10000,
                "Plant only slows attacks");
            Check(!Read(battle, fire, 2099).CanStartAttack, "Slow extends an active cooldown");
            var recovered = Read(battle, fire, 2100);
            Check(recovered.CanStartAttack && recovered.AttackRateBasisPoints == 10000, "Cooldown and slow expire at boundary");
        }

        static void StunAndMovementSlow()
        {
            var battle = new CommonDragonCombat();
            var earth = Add(battle, "earth", CombatSide.Ally);
            var thunder = Add(battle, "thunder", CombatSide.Opponent);
            var ice = Add(battle, "ice", CombatSide.Opponent);
            var iceAttack = Begin(battle, ice, earth, 0);
            Check(battle.ResolveAttack(Begin(battle, thunder, earth, 0), true, 100) == CombatResult.Applied,
                "Thunder hit");
            Check(battle.ResolveAttack(iceAttack, true, 101) == CombatResult.Applied, "Ice hit during stun");
            var afflicted = Read(battle, earth, 549);
            Check(afflicted.IsStunned && afflicted.MoveRateBasisPoints == 0 && !afflicted.CanStartAttack,
                "Stun blocks movement and new attacks");
            Check(battle.TryBeginAttack(earth.Id, thunder.Id, 1, 549, out _) == CombatResult.Stunned,
                "The command enforces stun");
            var recovered = Read(battle, earth, 550);
            Check(!recovered.IsStunned && recovered.MoveRateBasisPoints == 6500 && recovered.CanStartAttack,
                "Stun ends while movement slow is still active");
            Check(Read(battle, earth, 2100).MoveRateBasisPoints == 6500, "Movement slow persists until expiry");
            Check(Read(battle, earth, 2101).MoveRateBasisPoints == 10000, "Movement restored exactly at expiry");
        }

        static OwnedDragon Dragon(string element, DragonStage stage = DragonStage.Adult) =>
            new OwnedDragon(Guid.NewGuid(), element + "_dragon", element, stage, 1, element, DragonLocation.Bag, false);

        static OwnedDragon Add(CommonDragonCombat battle, string element, CombatSide side)
        {
            var dragon = Dragon(element);
            Check(battle.Deploy(dragon, side) == CombatResult.Applied, "Deploy " + element);
            return dragon;
        }

        static CommonDragonCombat.Attack Begin(CommonDragonCombat battle, OwnedDragon attacker, OwnedDragon target, long now)
        {
            Check(battle.TryBeginAttack(attacker.Id, target.Id, 1, now, out var attack) == CombatResult.Applied,
                "Start attack for " + attacker.ElementId);
            return attack;
        }

        static CommonDragonCombatSnapshot Read(CommonDragonCombat battle, OwnedDragon dragon, long now)
        {
            Check(battle.TryRead(dragon.Id, now, out var snapshot), "Read battle state");
            return snapshot;
        }

        static void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
        }
    }
}
