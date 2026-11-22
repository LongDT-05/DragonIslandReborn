using System;
using System.IO;
using System.Linq;

namespace DragonIslandReborn
{
    internal static class DragonBreedingChecks
    {
        internal static void Run(Action<string> report)
        {
            string path = Path.Combine(Path.GetTempPath(), "dragon-breeding-" + Guid.NewGuid().ToString("N"));
            try
            {
                Pricing();
                report("BREED-001 PRICING PASS");
                Transactions(Path.Combine(path, "transactions"));
                report("BREED-001 TRANSACTIONS PASS");
                HybridGrowth(Path.Combine(path, "growth"));
                report("BREED-001 GROWTH PASS");
                Migration(Path.Combine(path, "migration"));
                report("BREED-001 MIGRATION PASS");
            }
            finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
            report("BREED-001 PASS 4/4");
        }

        static void Pricing()
        {
            var rules = BreedingRules.CreatePlaytest();
            foreach (var (first, second, level, material, cost) in new[]
            {
                (3, 3, 1, BreedingMaterial.Amber, 70), (4, 3, 1, BreedingMaterial.Amber, 95),
                (10, 10, 2, BreedingMaterial.Amber, 245), (16, 13, 4, BreedingMaterial.Quartz, 300),
                (24, 20, 8, BreedingMaterial.Quartz, 825), (13, 24, 8, BreedingMaterial.Quartz, 580),
                (30, 30, 12, BreedingMaterial.Ruby, 1000)
            })
            {
                var quote = rules.Price(level, first, second);
                Require(quote.Material == material && quote.Cost == cost && quote.StarWeights.Sum() == 100, "Price anchor.");
                Require(rules.Price(level, second, first).StarWeights.SequenceEqual(quote.StarWeights), "Symmetric odds.");
            }
            var lowCap = rules.Price(1, 1, 30);
            Require(lowCap.Cost == 372 && lowCap.StarWeights.Skip(8).SequenceEqual(new[] { 10, 20, 70 }),
                "Egg level 1 cap.");
            Require(rules.Price(1, 1, 1).StarWeights[1] == 70, "A one-star pair can make a one-star Baby.");
            for (int level = 1; level <= 12; level++)
            for (int first = 1; first <= 30; first++)
            for (int second = 1; second <= 30; second++)
            {
                var quote = rules.Price(level, first, second);
                Require(quote.Cost > 0 && quote.StarWeights[0] == 0 && quote.StarWeights.Sum() == 100
                    && quote.StarWeights.Count <= 29, "Odds and cost across supported levels and stars.");
            }
        }

        static void Transactions(string path)
        {
            var store = new DragonRosterStore(path);
            var roster = new DragonRoster(store);
            Guid first = Grant(roster, "fire_dragon", "fire", DragonStage.Adult, 3, DragonLocation.Island);
            Guid second = Grant(roster, "fire_dragon", "fire", DragonStage.Adult, 3);
            Guid existingBaby = Grant(roster, "fire_dragon", "fire", DragonStage.Baby, 1);
            var breeding = new DragonBreeding(store, BreedingRules.CreatePlaytest(), _ => 0);
            Require(breeding.Quote(first, first, out _) == RosterResult.InvalidData, "Duplicate parent.");
            Require(breeding.Quote(Guid.NewGuid(), second, out _) == RosterResult.UnknownDragon, "Unknown parent.");
            Require(breeding.Quote(first, existingBaby, out _) == RosterResult.AdultRequired, "Baby parent.");
            Require(breeding.Quote(first, second, out var quote) == RosterResult.Applied && quote.Cost == 70, "Same-species parents.");
            Guid operation = Guid.NewGuid();
            Require(breeding.Breed(quote, operation, out _) == RosterResult.OutOfStock && roster.Read().Dragons.Count == 3,
                "No Baby without enough materials.");
            Require(breeding.GrantMaterial(quote.Revision, Guid.NewGuid(), quote.Material, 140) == RosterResult.Applied,
                "Seed breeding materials.");
            Require(breeding.Breed(quote, operation, out _) == RosterResult.StaleRevision, "Stale quote rejected.");
            Require(breeding.Quote(first, second, out quote) == RosterResult.Applied, "Requote.");
            var invalidRoll = new DragonBreeding(store, BreedingRules.CreatePlaytest(), limit => limit);
            Require(invalidRoll.Breed(quote, operation, out _) == RosterResult.InvalidData && breeding.Read().Materials[0] == 140,
                "Invalid roll must not charge.");
            string save = Path.Combine(path, "dragon-roster.json");
            string backup = save + ".bak";
            string before = File.ReadAllText(save);
            File.Delete(backup);
            Directory.CreateDirectory(backup);
            Require(breeding.Breed(quote, operation, out Guid blocked) == RosterResult.SaveUnavailable
                && blocked == Guid.Empty && File.ReadAllText(save) == before,
                "A failed replace must leave the debit, Baby and operation uncommitted.");
            Directory.Delete(backup);
            Require(breeding.Breed(quote, operation, out Guid id) == RosterResult.Applied && id != Guid.Empty, "Breed after retry.");

            var resumed = new DragonBreeding(new DragonRosterStore(path), BreedingRules.CreatePlaytest());
            var saved = roster.Read().Dragons.Single(dragon => dragon.Id == id);
            Require(saved.Stage == DragonStage.Baby && saved.Location == DragonLocation.Bag && saved.Stars == 1
                && resumed.Read().Materials[0] == 70, "Committed Baby and debit are durable.");
            Require(resumed.Quote(first, second, out quote) == RosterResult.Applied
                && resumed.Breed(quote, operation, out _) == RosterResult.NoChange
                && resumed.Read().Materials[0] == 70 && roster.Read().Dragons.Count == 4, "Duplicate operation after restart.");
            for (int level = 2; level <= 12; level++)
                Require(resumed.ApplyAuthorizedEggUpgrade(resumed.Read().Revision, Guid.NewGuid()) == RosterResult.Applied, "Egg upgrade.");
            Require(resumed.Read().EggLevel == 12 && resumed.ApplyAuthorizedEggUpgrade(resumed.Read().Revision, Guid.NewGuid())
                == RosterResult.EggAtMaximum, "Egg level 13 blocked.");
        }

        static void HybridGrowth(string path)
        {
            long time = 1000;
            var store = new DragonRosterStore(path);
            var roster = new DragonRoster(store);
            Guid first = Grant(roster, "test_event", "fire", DragonStage.Adult, 1, secondary: "ice");
            Guid second = Grant(roster, "ice_dragon", "ice", DragonStage.Adult, 1);
            var rules = new BreedingRules(new[] { 10, 12, 14, 16, 18, 20, 22, 24, 25, 26, 27, 28 }, new[]
            {
                new BreedingSpecies("test_event", "Test event", "fire", "ice", BreedingRarity.Event, 1),
                new BreedingSpecies("test_hybrid", "Test hybrid", "fire", "ice", BreedingRarity.Rare, 1),
                new BreedingSpecies("ice_dragon", "Rồng Băng", "ice", null, BreedingRarity.Common, 1),
                new BreedingSpecies("earth_dragon", "Rồng Đất", "earth", null, BreedingRarity.Common, 1)
            });
            var breeding = new DragonBreeding(store, rules, _ => 0, stars => stars * 3L);
            Require(breeding.GrantMaterial(2, Guid.NewGuid(), BreedingMaterial.Amber, 24) == RosterResult.Applied, "Seed Amber.");
            Require(breeding.Quote(second, first, out var quote) == RosterResult.Applied
                && quote.Outcomes.Select(species => species.Id).SequenceEqual(new[] { "test_hybrid", "ice_dragon" }),
                "Event parent, eligible hybrid, no Event or unrelated element result.");
            Require(breeding.Breed(quote, Guid.NewGuid(), out Guid id) == RosterResult.Applied, "Hybrid birth.");
            Require(new DragonBreeding(store, rules).QuoteBlessing(id, out _, out _) == RosterResult.UpgradeNotAuthorized,
                "No unspecified free blessing.");
            Require(breeding.Bless(4, Guid.NewGuid(), id, 3) == RosterResult.OutOfStock, "Blessing needs enough stock.");
            Require(breeding.GrantMaterial(4, Guid.NewGuid(), BreedingMaterial.MysticCrystal, 10) == RosterResult.Applied,
                "Seed Mystic Crystals.");
            Require(breeding.QuoteBlessing(id, out long revision, out long cost) == RosterResult.Applied && cost == 3,
                "Blessing price uses actual Baby stars.");
            Require(breeding.Bless(revision, Guid.NewGuid(), id, cost - 1) == RosterResult.InvalidData, "Tampered blessing price.");
            Require(breeding.Bless(revision, Guid.NewGuid(), id, cost) == RosterResult.Applied
                && breeding.Bless(6, Guid.NewGuid(), id, cost) == RosterResult.NoChange
                && breeding.Read().Materials[(int)BreedingMaterial.MysticCrystal] == 7, "Bless once and debit only once.");
            Require(roster.Rename(6, id, "Hybrid") == RosterResult.Applied, "Rename hybrid.");
            var food = new FoodBoat(store, () => 1, clock: () => time);
            var offer = food.QuoteIncubation(id, 0).First();
            Require(food.StartIncubation(offer) == RosterResult.Applied, "Start incubation.");
            var reopened = new FoodBoat(new DragonRosterStore(path), () => 1, clock: () => time);
            time += offer.Seconds;
            Require(reopened.CollectIncubation(8, id, 0) == RosterResult.Applied, "Finish incubation after restart.");
            OwnedDragon adult = roster.Read().Dragons.Single(dragon => dragon.Id == id);
            Require(adult.Stage == DragonStage.Adult && adult.Stars == 3 && adult.ElementId == "fire"
                && adult.SecondaryElementId == "ice" && adult.HasBeenBlessed && adult.DisplayName == "Hybrid", "Hybrid growth state.");
        }

        static void Migration(string path)
        {
            var store = new DragonRosterStore(path);
            var roster = new DragonRoster(store);
            Guid adult = Grant(roster, "fire_dragon", "fire", DragonStage.Adult, 3);
            Require(roster.SetChampion(1, adult) == RosterResult.Applied, "Seed Champion.");
            Require(new LifeTower(store).GrantMedicine(2, FairyMedicine.Event, 4) == RosterResult.Applied, "Seed Tower.");
            Require(new FoodBoat(store, () => 1).GrantCandy(3, FoodKind.BonBon, 11) == RosterResult.Applied, "Seed food.");
            string file = Path.Combine(path, "dragon-roster.json");
            string json = File.ReadAllText(file);
            int start = json.IndexOf("\"Breeding\":", StringComparison.Ordinal);
            int end = json.IndexOf("\"Capacity\":", StringComparison.Ordinal);
            Require(start >= 0 && end > start, "Fixture fields.");
            string v3 = json.Remove(start, end - start).Replace("\"Version\":4", "\"Version\":3");
            File.WriteAllText(file, v3);
            var breeding = new DragonBreeding(new DragonRosterStore(path), BreedingRules.CreatePlaytest());
            Require(breeding.Read().EggLevel == 1 && breeding.Read().Materials.All(amount => amount == 0), "V3 defaults.");
            Require(breeding.GrantMaterial(4, Guid.NewGuid(), BreedingMaterial.Amber, 1) == RosterResult.Applied
                && File.ReadAllText(file + ".bak") == v3 && File.ReadAllText(file).Contains("\"Version\":4"), "Migration backup.");
            Require(roster.Read().ChampionId == adult && roster.Read().Dragons.Single().SecondaryElementId == null
                && new LifeTower(store).Read().Medicines[(int)FairyMedicine.Event] == 4
                && new FoodBoat(store, () => 1).Read().BonBon == 11, "Prior state preserved.");
        }

        static Guid Grant(DragonRoster roster, string species, string element, DragonStage stage, int stars,
            DragonLocation location = DragonLocation.Bag, string secondary = null)
        {
            Require(roster.Grant(roster.Read().Revision, species, element, stage, stars, species, location,
                secondaryElementId: secondary) == RosterResult.Applied, "Grant test dragon.");
            return roster.Read().Dragons.Last().Id;
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
