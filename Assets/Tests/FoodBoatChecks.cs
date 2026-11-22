using System;
using System.IO;
using System.Linq;

namespace DragonIslandReborn
{
    internal static class FoodBoatChecks
    {
        internal static void Run(Action<string> report)
        {
            string path = Path.Combine(Path.GetTempPath(), "food-boat-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            try
            {
                MigrationAndSelection(Path.Combine(path, "profile"));
                report("FOOD-001 PROFILE PASS");
                BalanceAndUpgrades(Path.Combine(path, "food"));
                report("FOOD-001 BALANCE PASS");
                Feeding(Path.Combine(path, "feeding"));
                report("FOOD-001 FEEDING PASS");
                Incubation(Path.Combine(path, "incubation"));
                report("FOOD-001 INCUBATION PASS");
            }
            finally { Directory.Delete(path, true); }
            report("FOOD-001 PASS 4/4");
        }

        static void MigrationAndSelection(string path)
        {
            Directory.CreateDirectory(path);
            string file = Path.Combine(path, "dragon-roster.json");
            Guid id = Guid.NewGuid();
            File.WriteAllText(file, "{\"Version\":1,\"Revision\":8,\"Capacity\":7,\"ChampionId\":null,\"Dragons\":["
                + $"{{\"Id\":\"{id}\",\"SpeciesId\":\"fire\",\"ElementId\":\"fire\",\"Stage\":0,\"Stars\":1,"
                + "\"DisplayName\":\"Rồng Lửa\",\"Location\":0,\"HasBeenBlessed\":false}]}");
            var store = new DragonRosterStore(path);
            var boat = new FoodBoat(store, () => 1, () => 1, skin => skin == "rainbow");
            Require(boat.Read().FruitLevel == 1 && boat.Read().MeatLevel == 1 && boat.Read().Revision == 8, "V1 defaults.");
            Require(boat.SelectFood(8, FoodKind.Kobe) == RosterResult.Applied, "Food selection.");
            Require(boat.SelectSkin(9, "locked") == RosterResult.InvalidData, "Locked skin accepted.");
            Require(boat.SelectSkin(9, "rainbow") == RosterResult.Applied, "Owned skin rejected.");
            Require(boat.SelectPotion(10, DigestionPotion.ThreeHours) == RosterResult.Applied, "Potion selection.");
            var loaded = new FoodBoat(new DragonRosterStore(path), () => 1, () => 1).Read();
            Require(loaded.Food == FoodKind.Kobe && loaded.Skin == "rainbow" &&
                loaded.Potion == DigestionPotion.ThreeHours, "Selection did not persist.");
            Require(new DragonRoster(store).Read().Dragons.Single().Id == id &&
                File.ReadAllText(file).Contains("\"Version\":2"), "Migration lost dragon or version.");
            Require(File.ReadAllText(file + ".bak").Contains("\"Version\":2"), "Transactions did not retain prior save.");
        }

        static void BalanceAndUpgrades(string path)
        {
            Require(FoodBoatBalance.Stats(FoodKind.Fruit, 6) == (300L, 1800, 100L, 25, 750L, 18L), "Fruit 6.");
            Require(FoodBoatBalance.Stats(FoodKind.Fruit, 7) == (300L, 1800, 120L, 25, 750L, 21L), "Fruit 7.");
            Require(FoodBoatBalance.Stats(FoodKind.Meat, 101) == (11600L, 43200, 1466615L, 20, 14400L, 303L), "Meat 101.");
            Require(FoodBoatBalance.Stats(FoodKind.Meat, 102) == (11600L, 43200, 1510614L, 20, 14400L, 306L), "Meat 102.");
            Require(FoodBoatBalance.Upgrade(FoodKind.Meat, 102, FoodUpgradeCurrency.Diamonds) == (321L, 249L), "Meat quote.");
            Require(FoodBoatBalance.Upgrade(FoodKind.Fruit, 7, FoodUpgradeCurrency.Gold) == (21L, 50000L), "Fruit quote.");
            Require(FoodBoatBalance.Upgrade(FoodKind.Meat, int.MaxValue, FoodUpgradeCurrency.Gold).Price > int.MaxValue,
                "High level was capped or overflowed.");
            long playerLevel = 1;
            var boat = new FoodBoat(new DragonRosterStore(path), () => playerLevel, () => 1);
            var price = FoodBoatBalance.Upgrade(FoodKind.Fruit, 2, FoodUpgradeCurrency.Gold);
            Require(boat.QuoteFoodUpgrade(FoodKind.Fruit, FoodUpgradeCurrency.Gold)?.MeetsPlayerLevel == false &&
                !boat.QuoteFoodUpgrade(FoodKind.BonBon, FoodUpgradeCurrency.Gold).HasValue, "Wrong upgrade preview.");
            Require(boat.ApplyFoodUpgrade(0, FoodKind.Fruit, FoodUpgradeCurrency.Gold, price.Price)
                == RosterResult.PlayerLevelTooLow, "Player level ignored.");
            playerLevel = price.MinimumPlayerLevel;
            Require(boat.ApplyFoodUpgrade(0, FoodKind.Fruit, FoodUpgradeCurrency.Gold, 0)
                == RosterResult.UpgradeNotAuthorized, "Unauthorized upgrade.");
            Require(boat.ApplyFoodUpgrade(0, FoodKind.Fruit, FoodUpgradeCurrency.Gold, price.Price)
                == RosterResult.Applied && boat.Read().FruitLevel == 2 && boat.Read().MeatLevel == 1, "Upgrade did not persist.");
        }

        static void Feeding(string path)
        {
            long time = 1000;
            var store = new DragonRosterStore(path);
            var roster = new DragonRoster(store);
            var boat = new FoodBoat(store, () => 1, () => 1, clock: () => time);
            Guid id = Grant(roster, 30, DragonLocation.Island);
            Require(boat.Feed(1, id, FoodKind.Meat) == RosterResult.Applied, "Feed meat.");
            Require(boat.Feed(2, id, FoodKind.Fruit) == RosterResult.HungerNotMet, "Fed before hungry.");
            foreach (DigestionPotion potion in Enum.GetValues(typeof(DigestionPotion)))
            {
                Require(boat.GrantPotion(boat.Read().Revision, potion, 1) == RosterResult.Applied, "Grant potion.");
                long before = roster.Read().Dragons.Single().DigestionRemaining(time);
                Require(boat.UsePotion(boat.Read().Revision, id, potion) == RosterResult.Applied &&
                    roster.Read().Dragons.Single().DigestionRemaining(time) ==
                        before - FoodBoatBalance.ReliefSeconds(potion), "Incorrect digestion relief.");
            }
            time = roster.Read().Dragons.Single().DigestUntil;
            Require(boat.UsePotion(boat.Read().Revision, id, DigestionPotion.OneHour)
                == RosterResult.NotDigesting, "Used potion on hungry dragon.");
            Require(boat.GrantCandy(boat.Read().Revision, FoodKind.Kobe, 1) == RosterResult.Applied, "Grant Kobe.");
            Require(boat.Feed(boat.Read().Revision, id, FoodKind.Kobe) == RosterResult.ConfirmationRequired
                && boat.Read().Kobe == 1, "Candy was consumed without approval.");
            var preview = boat.PreviewCandy(id, FoodKind.Kobe);
            Require(preview.Confirmation.Experience == 500000 && boat.ConfirmCandy(preview.Confirmation)
                == RosterResult.Applied, "Kobe confirmation.");
            Require(boat.ConfirmCandy(preview.Confirmation) == RosterResult.StaleRevision &&
                roster.Read().Dragons.Single().DigestionRemaining(time) == 15, "Repeat confirm or wrong timer.");
            Guid baby = Grant(roster, 1, DragonLocation.Island);
            Require(boat.GrantCandy(boat.Read().Revision, FoodKind.BonBon, 1) == RosterResult.Applied, "Grant BonBon.");
            var bonBon = boat.PreviewCandy(baby, FoodKind.BonBon).Confirmation;
            Require(bonBon.Experience == 1000 && boat.ConfirmCandy(bonBon) == RosterResult.Applied, "BonBon.");
            var mature = roster.Read().Dragons.Single(dragon => dragon.Id == baby);
            Require(mature.Stage == DragonStage.Adult && mature.Stars == 2 && mature.DigestionRemaining(time) == 15, "Immediate growth.");
            Require(boat.GrantPotion(boat.Read().Revision, DigestionPotion.HalfHour, 1) == RosterResult.Applied, "Grant clamping potion.");
            Require(boat.UsePotion(boat.Read().Revision, baby, DigestionPotion.HalfHour) == RosterResult.Applied
                && roster.Read().Dragons.Single(dragon => dragon.Id == baby).DigestionRemaining(time) == 0, "Potions clamp at zero.");
        }

        static void Incubation(string path)
        {
            long time = 1000;
            var store = new DragonRosterStore(path);
            var roster = new DragonRoster(store);
            var boat = new FoodBoat(store, () => 100, () => 1, clock: () => time);
            Guid id = Grant(roster, 1, DragonLocation.Bag);
            Guid other = Grant(roster, 30, DragonLocation.Bag);
            Require(boat.GrantCandy(2, FoodKind.BonBon, 1) == RosterResult.Applied, "Grant BonBon.");
            Require(boat.GrantCandy(3, FoodKind.Kobe, 2) == RosterResult.Applied, "Grant Kobe.");
            var locked = boat.QuoteIncubation(id, 1)[0];
            Require(!locked.CanStart && boat.StartIncubation(locked) == RosterResult.SlotUnavailable, "Locked pod.");
            var offers = boat.QuoteIncubation(id, 0);
            Require(offers.Length == 2 && offers.All(offer => offer.CanStart && offer.MissingXp == 1000)
                && offers[0].Count == 1 && offers[0].Seconds == 5, "Low star quote.");
            Require(boat.StartIncubation(offers[0]) == RosterResult.Applied && boat.Read().BonBon == 0
                && boat.Read().Kobe == 2, "Wrong stock debited.");
            Require(boat.StartIncubation(offers[1]) == RosterResult.StaleRevision, "Second offer charged.");
            var reopened = new FoodBoat(new DragonRosterStore(path), () => 100, () => 1, clock: () => time);
            Require(reopened.CollectIncubation(5, id, 0) == RosterResult.NotReady, "Collected too early.");
            time += 5;
            Require(reopened.CollectIncubation(5, id, 0) == RosterResult.Applied &&
                reopened.CollectIncubation(6, id, 0) == RosterResult.WrongLocation, "Collect replay after restart.");
            var high = reopened.QuoteIncubation(other, 0);
            Require(high[0].Count == 900 && !high[0].CanStart && high[1].Count == 2 && high[1].CanStart, "High star quote.");
            Require(reopened.StartIncubation(high[1]) == RosterResult.Applied, "Start Kobe.");
            time += high[1].Seconds;
            Require(reopened.CollectIncubation(7, other, 0) == RosterResult.Applied, "Collect Kobe.");
            var adult = roster.Read().Dragons.Single(dragon => dragon.Id == other);
            Require(adult.Stars == 30 && adult.Stage == DragonStage.Adult && adult.Location == DragonLocation.Bag, "Star cap.");
            var authorizedRoster = new DragonRoster(store, _ => true, () => time);
            var discounted = new FoodBoat(store, () => 100, () => 2, clock: () => time,
                lifeDiscountBasisPoints: () => (1000, 300));
            Guid partial = Grant(roster, 2, DragonLocation.Island);
            Require(discounted.Feed(9, partial, FoodKind.Fruit) == RosterResult.Applied, "Partial XP feed.");
            time += 1800;
            Require(authorizedRoster.MoveToBag(10, partial) == RosterResult.Applied, "Move fed dragon to bag.");
            var partialOffers = discounted.QuoteIncubation(partial, 1);
            Require(partialOffers[0].MissingXp == 3950 && partialOffers[0].Count == 4 && partialOffers[0].Seconds == 18
                && partialOffers[1].Count == 1 && partialOffers[1].Seconds == 14, "Missing XP or Life Tower discount.");
        }

        static Guid Grant(DragonRoster roster, int stars, DragonLocation location)
        {
            var snapshot = roster.Read();
            Require(roster.Grant(snapshot.Revision, "fire", "fire", DragonStage.Baby, stars,
                "Rồng Lửa", location) == RosterResult.Applied, "Grant dragon.");
            return roster.Read().Dragons.Last().Id;
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
