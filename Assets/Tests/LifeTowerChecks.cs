using System;
using System.IO;
using System.Linq;

namespace DragonIslandReborn
{
    internal static class LifeTowerChecks
    {
        internal static void Run(Action<string> report)
        {
            string path = Path.Combine(Path.GetTempPath(), "life-tower-" + Guid.NewGuid().ToString("N"));
            try
            {
                CheckMedicine(Path.Combine(path, "medicine"));
                report("LIFE-001 MEDICINE PASS");
                CheckProgression(Path.Combine(path, "progression"));
                report("LIFE-001 PROGRESSION PASS");
                CheckIncubation(Path.Combine(path, "incubation"));
                report("LIFE-001 INCUBATION PASS");
                CheckMigration(Path.Combine(path, "migration"));
                report("LIFE-001 MIGRATION PASS");
            }
            finally
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            report("LIFE-001 PASS 4/4");
        }

        static void CheckMedicine(string path)
        {
            var store = new DragonRosterStore(path);
            var tower = new LifeTower(store);
            Require(LifeTower.RequiredExperience(70) == 30800 && LifeTower.RequiredExperience(1) == 20,
                "Level XP anchors.");
            Require(store.Change(0, state =>
            {
                state.LifeTower.Level = 69;
                state.LifeTower.Experience = LifeTower.RequiredExperience(69) - 10;
                return RosterResult.Applied;
            }) == RosterResult.Applied, "Level 69 setup.");
            Require(tower.UseMedicine(1, FairyMedicine.Common) == RosterResult.OutOfStock, "Missing medicine accepted.");
            foreach (FairyMedicine medicine in Enum.GetValues(typeof(FairyMedicine)))
            {
                long revision = tower.Read().Revision;
                Require(tower.GrantMedicine(revision, medicine, 1) == RosterResult.Applied, "Grant medicine.");
                Require(tower.UseMedicine(revision + 1, medicine) == RosterResult.Applied, "Use medicine.");
                Require(tower.UseMedicine(revision + 1, medicine) == RosterResult.StaleRevision, "Repeated medicine.");
            }
            var loaded = new LifeTower(new DragonRosterStore(path)).Read();
            Require(loaded.Level == 70 && loaded.Experience == 2610 && loaded.NextLevelExperience == 30800
                && loaded.Discounts == (1050, 1050) && loaded.Medicines.All(amount => amount == 0), "XP rollover/load.");
        }

        static void CheckProgression(string path)
        {
            var tower = new LifeTower(new DragonRosterStore(path));
            Require(tower.BreakThrough(0) == RosterResult.OutOfStock, "Rank advanced without materials.");
            Guid exchange = Guid.NewGuid();
            Require(tower.GrantBreakthroughReward(0, exchange, (BreakthroughRewardSource)99, 50, 1)
                == RosterResult.InvalidData, "Unsupported reward source accepted.");
            Require(tower.GrantBreakthroughReward(0, exchange, BreakthroughRewardSource.EventExchange, 50, 0)
                == RosterResult.Applied && tower.BreakThrough(1) == RosterResult.OutOfStock,
                "Rank I must require one stone.");
            Require(tower.GrantBreakthroughReward(1, exchange, BreakthroughRewardSource.EventExchange, 50, 0)
                == RosterResult.NoChange, "Reward granted twice.");
            Require(tower.GrantBreakthroughReward(1, Guid.NewGuid(), BreakthroughRewardSource.Achievement, 1750, 36)
                == RosterResult.Applied, "Achievement grant.");

            var expected = new[] { (300,0), (300,300), (1000,300), (1000,1000), (2100,1000),
                (2100,2100), (3600,2100), (3600,3600) };
            for (int rank = 1; rank <= 8; rank++)
            {
                var before = tower.Read();
                Require(before.NextRankCost == (50 * rank, rank), "Rank cost.");
                Require(tower.BreakThrough(before.Revision) == RosterResult.Applied, "Rank advancement.");
                var after = tower.Read();
                Require(after.Rank == rank && after.Discounts == expected[rank - 1] &&
                    after.UnlockedSlots == Math.Min(3, rank), "Rank bonus or unlocked slots.");
            }
            var loaded = new LifeTower(new DragonRosterStore(path)).Read();
            Require(loaded.Rank == 8 && loaded.FairyDust == 0 && loaded.BreakthroughStones == 0 &&
                !loaded.NextRankCost.HasValue &&
                tower.BreakThrough(loaded.Revision) == RosterResult.BreakthroughAtMaximum, "Final rank/load.");
        }

        static void CheckIncubation(string path)
        {
            long time = 1000;
            var store = new DragonRosterStore(path);
            var tower = new LifeTower(store);
            var roster = new DragonRoster(store);
            Require(roster.Grant(0, "fire", "fire", DragonStage.Baby, 23, "Rồng Lửa", DragonLocation.Bag)
                == RosterResult.Applied, "Grant baby.");
            var baby = roster.Read().Dragons.Single();
            var boat = new FoodBoat(store, () => 1, clock: () => time);
            var standard = boat.QuoteIncubation(baby.Id, 0);
            Require(standard[0].Count == 477 && standard[1].Count == 1 &&
                standard.All(offer => offer.Seconds == 4600), "23 star calibration.");
            var locked = boat.QuoteIncubation(baby.Id, 2)[1];
            Require(boat.StartIncubation(locked) == RosterResult.SlotUnavailable, "Unopened slot.");
            Require(store.Change(1, state =>
            {
                state.LifeTower.Level = 70;
                return RosterResult.Applied;
            }) == RosterResult.Applied, "Level 70 setup.");
            Require(tower.GrantBreakthroughReward(2, Guid.NewGuid(), BreakthroughRewardSource.Achievement, 300, 6)
                == RosterResult.Applied, "Material reward.");
            for (int i = 0; i < 3; i++)
                Require(tower.BreakThrough(3 + i) == RosterResult.Applied, "Unlock slots.");
            Require(boat.StartIncubation(locked) == RosterResult.StaleRevision, "Old locked quote accepted.");
            Require(boat.GrantCandy(6, FoodKind.Kobe, 1) == RosterResult.Applied, "Candy grant.");
            var quotes = boat.QuoteIncubation(baby.Id, 2);
            Require(quotes[0].Count == 413 && quotes[1].Count == 1 &&
                quotes.All(q => q.Seconds == 3657) && quotes[1].CanStart, "Rank III price or duration.");
            Require(boat.StartIncubation(quotes[1]) == RosterResult.Applied, "Start incubation.");
            var resumed = new FoodBoat(new DragonRosterStore(path), () => 1, clock: () => time);
            Require(resumed.CollectIncubation(8, baby.Id, 2) == RosterResult.NotReady, "Early collect.");
            time += 3657;
            Require(resumed.CollectIncubation(8, baby.Id, 2) == RosterResult.Applied &&
                resumed.CollectIncubation(9, baby.Id, 2) == RosterResult.WrongLocation &&
                resumed.Read().Kobe == 0 && roster.Read().Dragons.Single().Stars == 24, "Collect once after restart.");
        }

        static void CheckMigration(string path)
        {
            var store = new DragonRosterStore(path);
            var boat = new FoodBoat(store, () => 1);
            Require(boat.GrantCandy(0, FoodKind.BonBon, 12) == RosterResult.Applied, "Seed food.");
            string file = Path.Combine(path, "dragon-roster.json");
            string json = File.ReadAllText(file);
            int towerField = json.IndexOf(",\"LifeTower\":", StringComparison.Ordinal);
            int nextField = json.IndexOf(",\"Revision\":", towerField, StringComparison.Ordinal);
            Require(towerField >= 0 && nextField > towerField, "Missing fields in migration fixture.");
            int breedingField = json.IndexOf("\"Breeding\":", StringComparison.Ordinal);
            int capacityField = json.IndexOf("\"Capacity\":", StringComparison.Ordinal);
            Require(breedingField >= 0 && capacityField > breedingField, "Missing breeding fields in migration fixture.");
            File.WriteAllText(file, json.Remove(towerField, nextField - towerField)
                .Remove(breedingField, capacityField - breedingField)
                .Replace("\"Version\":" + RosterSave.CurrentVersion, "\"Version\":2"));
            var tower = new LifeTower(new DragonRosterStore(path));
            Require(tower.Read().Level == 1 && tower.Read().Rank == 0 && boat.Read().BonBon == 12,
                "Version two migration lost food stock.");
            Require(tower.GrantMedicine(1, FairyMedicine.Event, 1) == RosterResult.Applied &&
                File.ReadAllText(file).Contains("\"Version\":" + RosterSave.CurrentVersion) &&
                File.ReadAllText(file + ".bak").Contains("\"Version\":2"), "Migration did not commit with backup.");
            var roster = new DragonRoster(store);
            Require(roster.Grant(2, "fire", "fire", DragonStage.Baby, 3, "Rồng Lửa", DragonLocation.Bag)
                == RosterResult.Applied, "Grant 3-star Baby.");
            Require(boat.QuoteIncubation(roster.Read().Dragons.Single().Id, 0)
                .All(offer => offer.Count == 0 && offer.Seconds == 11 && offer.CanStart), "3-star free offer.");
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
