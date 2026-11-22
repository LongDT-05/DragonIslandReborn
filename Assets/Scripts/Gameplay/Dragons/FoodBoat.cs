using System;
using System.Linq;
using System.Runtime.Serialization;

namespace DragonIslandReborn
{
    [DataContract]
    internal sealed class FoodBoatSave
    {
        [DataMember(IsRequired = true)] internal int FruitLevel = 1;
        [DataMember(IsRequired = true)] internal int MeatLevel = 1;
        [DataMember(IsRequired = true)] internal FoodKind SelectedFood = FoodKind.Fruit;
        [DataMember(IsRequired = true)] internal string SelectedSkin = "default";
        [DataMember(IsRequired = true)] internal DigestionPotion? SelectedPotion;
        [DataMember(IsRequired = true)] internal long[] Stock = new long[5];

        internal int Level(FoodKind food) => food == FoodKind.Fruit ? FruitLevel : food == FoodKind.Meat ? MeatLevel : 1;

        internal bool IsValid() => FruitLevel > 0 && MeatLevel > 0
            && Enum.IsDefined(typeof(FoodKind), SelectedFood) && !string.IsNullOrWhiteSpace(SelectedSkin)
            && (!SelectedPotion.HasValue || FoodBoatBalance.ReliefSeconds(SelectedPotion.Value) > 0)
            && Stock != null && Stock.Length == 5 && Stock.All(count => count >= 0);
    }

    internal readonly struct IncubationOffer
    {
        internal long Revision { get; }
        internal Guid DragonId { get; }
        internal int Slot { get; }
        internal FoodKind Candy { get; }
        internal long MissingXp { get; }
        internal long Count { get; }
        internal long Seconds { get; }
        internal long InStock { get; }
        internal bool CanStart { get; }

        internal IncubationOffer(long revision, Guid id, int slot, FoodKind candy, long xp, long count,
            long seconds, long stock, bool slotAvailable)
        {
            Revision = revision;
            DragonId = id;
            Slot = slot;
            Candy = candy;
            MissingXp = xp;
            Count = count;
            Seconds = seconds;
            InStock = stock;
            CanStart = slotAvailable && stock >= count;
        }
    }

    internal sealed class FoodBoat
    {
        readonly DragonRosterStore store;
        readonly Func<long> now;
        readonly Func<OwnedDragon, long> growthTarget;
        readonly Func<string, bool> ownsSkin;
        readonly Func<long> playerLevel;
        readonly Func<int> unlockedSlots;
        readonly Func<(int Time, int BonBon)> lifeDiscountBasisPoints;

        internal FoodBoat(DragonRosterStore store, Func<long> playerLevel, Func<int> unlockedSlots,
            Func<string, bool> ownsSkin = null, Func<OwnedDragon, long> growthTarget = null, Func<long> clock = null,
            Func<(int Time, int BonBon)> lifeDiscountBasisPoints = null)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.playerLevel = playerLevel ?? throw new ArgumentNullException(nameof(playerLevel));
            this.unlockedSlots = unlockedSlots ?? throw new ArgumentNullException(nameof(unlockedSlots));
            this.ownsSkin = ownsSkin;
            this.growthTarget = growthTarget ?? FoodBoatBalance.DefaultGrowthTarget;
            this.lifeDiscountBasisPoints = lifeDiscountBasisPoints;
            now = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        // Read a detached copy of the three selections and their inventory from one revision.
        internal (long Revision, int FruitLevel, int MeatLevel, FoodKind Food, string Skin,
            DigestionPotion? Potion, long BonBon, long Kobe, long Potion30, long Potion60, long Potion180) Read()
        {
            RosterSave state = store.Read();
            var food = state.Food;
            return (state.Revision, food.FruitLevel, food.MeatLevel, food.SelectedFood, food.SelectedSkin,
                food.SelectedPotion, food.Stock[0], food.Stock[1], food.Stock[2], food.Stock[3], food.Stock[4]);
        }

        internal RosterResult SelectFood(long revision, FoodKind food) => store.Change(revision, state =>
        {
            if (!Enum.IsDefined(typeof(FoodKind), food)) return RosterResult.InvalidData;
            if (state.Food.SelectedFood == food) return RosterResult.NoChange;
            state.Food.SelectedFood = food;
            return RosterResult.Applied;
        });

        internal RosterResult SelectSkin(long revision, string skin) => store.Change(revision, state =>
        {
            if (string.IsNullOrWhiteSpace(skin) || (skin != "default" && ownsSkin?.Invoke(skin) != true))
                return RosterResult.InvalidData;
            if (state.Food.SelectedSkin == skin) return RosterResult.NoChange;
            state.Food.SelectedSkin = skin;
            return RosterResult.Applied;
        });

        internal RosterResult SelectPotion(long revision, DigestionPotion potion) => store.Change(revision, state =>
        {
            if (FoodBoatBalance.ReliefSeconds(potion) == 0) return RosterResult.InvalidData;
            if (state.Food.SelectedPotion == potion) return RosterResult.NoChange;
            state.Food.SelectedPotion = potion;
            return RosterResult.Applied;
        });

        // Trusted inventory grants and UI actions use the same stock, under the roster transaction.
        internal RosterResult GrantCandy(long revision, FoodKind candy, long count) =>
            FoodBoatBalance.IsCandy(candy) ? GrantStock(revision, CandyIndex(candy), count) : RosterResult.InvalidData;

        internal RosterResult GrantPotion(long revision, DigestionPotion potion, long count) =>
            FoodBoatBalance.ReliefSeconds(potion) != 0 ? GrantStock(revision, PotionIndex(potion), count) : RosterResult.InvalidData;

        RosterResult GrantStock(long revision, int index, long count) => store.Change(revision, state =>
        {
            if (count <= 0 || count > long.MaxValue - state.Food.Stock[index]) return RosterResult.InvalidData;
            state.Food.Stock[index] += count;
            return RosterResult.Applied;
        });

        internal (long Revision, int CurrentLevel, int TargetLevel, long RequiredPlayerLevel, long Price,
            bool MeetsPlayerLevel)? QuoteFoodUpgrade(FoodKind food, FoodUpgradeCurrency currency)
        {
            if (!FoodBoatBalance.IsOrdinary(food) || !Enum.IsDefined(typeof(FoodUpgradeCurrency), currency)) return null;
            RosterSave state = store.Read();
            int level = state.Food.Level(food);
            if (level == int.MaxValue) return null;
            var quote = FoodBoatBalance.Upgrade(food, level + 1, currency);
            return (state.Revision, level, level + 1, quote.MinimumPlayerLevel, quote.Price,
                playerLevel() >= quote.MinimumPlayerLevel);
        }

        // Only a gameplay economy caller may pass an authorized upgrade. The prototype wallet is a separate save.
        internal RosterResult ApplyFoodUpgrade(long revision, FoodKind food, FoodUpgradeCurrency currency,
            long authorizedPrice) => store.Change(revision, state =>
        {
            if (!FoodBoatBalance.IsOrdinary(food) || !Enum.IsDefined(typeof(FoodUpgradeCurrency), currency)
                || state.Food.Level(food) == int.MaxValue) return RosterResult.InvalidData;

            int nextLevel = state.Food.Level(food) + 1;
            var quote = FoodBoatBalance.Upgrade(food, nextLevel, currency);
            if (playerLevel() < quote.MinimumPlayerLevel) return RosterResult.PlayerLevelTooLow;
            if (authorizedPrice != quote.Price) return RosterResult.UpgradeNotAuthorized;
            if (food == FoodKind.Fruit) state.Food.FruitLevel = nextLevel;
            else state.Food.MeatLevel = nextLevel;
            return RosterResult.Applied;
        });

        internal sealed class CandyConfirmation
        {
            internal long Revision { get; }
            internal Guid DragonId { get; }
            internal FoodKind Food { get; }
            internal long Experience => FoodBoatBalance.Stats(Food, 1).DragonXp;

            internal CandyConfirmation(long revision, Guid dragonId, FoodKind food)
            {
                Revision = revision;
                DragonId = dragonId;
                Food = food;
            }
        }

        internal RosterResult Feed(long revision, Guid id, FoodKind food) =>
            Feed(revision, id, food, confirmed: false);

        internal (RosterResult Result, CandyConfirmation Confirmation) PreviewCandy(Guid id, FoodKind candy)
        {
            if (!FoodBoatBalance.IsCandy(candy)) return (RosterResult.InvalidData, null);
            RosterSave state = store.Read();
            OwnedDragon dragon = state.Dragons.Find(entry => entry.Id == id);
            RosterResult eligibility = CanFeed(dragon, now());
            if (eligibility != RosterResult.Applied) return (eligibility, null);
            if (state.Food.Stock[CandyIndex(candy)] == 0) return (RosterResult.OutOfStock, null);
            return (RosterResult.ConfirmationRequired, new CandyConfirmation(state.Revision, id, candy));
        }

        internal RosterResult ConfirmCandy(CandyConfirmation confirmation) =>
            confirmation == null || !FoodBoatBalance.IsCandy(confirmation.Food) ? RosterResult.InvalidData
                : Feed(confirmation.Revision, confirmation.DragonId, confirmation.Food, confirmed: true);

        RosterResult Feed(long revision, Guid id, FoodKind food, bool confirmed) =>
            ChangeDragon(revision, id, (state, index, dragon) =>
            {
                bool candy = FoodBoatBalance.IsCandy(food);
                if (!candy && !FoodBoatBalance.IsOrdinary(food)) return RosterResult.InvalidData;
                long time = now();
                RosterResult eligibility = CanFeed(dragon, time);
                if (eligibility != RosterResult.Applied) return eligibility;
                if (candy)
                {
                    if (!confirmed) return RosterResult.ConfirmationRequired;
                    if (state.Food.Stock[CandyIndex(food)] == 0) return RosterResult.OutOfStock;
                    state.Food.Stock[CandyIndex(food)]--;
                }

                var stats = FoodBoatBalance.Stats(food, state.Food.Level(food));
                long xp = dragon.Experience + Math.Min(long.MaxValue - dragon.Experience, stats.DragonXp);
                bool mature = dragon.Stage == DragonStage.Baby && xp >= GrowthTarget(dragon);
                state.Dragons[index] = dragon.Nourished(xp, time + stats.DigestionSeconds, mature, dragon.Location);
                return RosterResult.Applied;
            });

        internal RosterResult UsePotion(long revision, Guid id, DigestionPotion potion) =>
            ChangeDragon(revision, id, (state, index, dragon) =>
            {
                int seconds = FoodBoatBalance.ReliefSeconds(potion);
                if (seconds == 0) return RosterResult.InvalidData;
                if (dragon.Location != DragonLocation.Island) return RosterResult.WrongLocation;
                long time = now();
                if (dragon.DigestionRemaining(time) == 0) return RosterResult.NotDigesting;
                int stockIndex = PotionIndex(potion);
                if (state.Food.Stock[stockIndex] == 0) return RosterResult.OutOfStock;
                state.Food.Stock[stockIndex]--;
                state.Dragons[index] = dragon.Nourished(dragon.Experience,
                    Math.Max(time, dragon.DigestUntil - seconds), false, dragon.Location);
                return RosterResult.Applied;
            });

        internal IncubationOffer[] QuoteIncubation(Guid id, int slot)
        {
            RosterSave state = store.Read();
            OwnedDragon dragon = state.Dragons.Find(entry => entry.Id == id);
            if (dragon?.Stage != DragonStage.Baby || dragon.Location != DragonLocation.Bag)
                return Array.Empty<IncubationOffer>();
            bool available = SlotAvailable(state, slot);
            long target = GrowthTarget(dragon);
            var discount = lifeDiscountBasisPoints?.Invoke() ?? default;
            return new[] { Quote(state, dragon, target, slot, FoodKind.BonBon, available, discount),
                Quote(state, dragon, target, slot, FoodKind.Kobe, available, discount) };
        }

        internal RosterResult StartIncubation(IncubationOffer selected) =>
            ChangeDragon(selected.Revision, selected.DragonId, (state, index, dragon) =>
            {
                if (!FoodBoatBalance.IsCandy(selected.Candy)) return RosterResult.InvalidData;
                if (dragon.Stage != DragonStage.Baby) return RosterResult.BabyRequired;
                if (dragon.Location != DragonLocation.Bag) return RosterResult.WrongLocation;
                if (!SlotAvailable(state, selected.Slot)) return RosterResult.SlotUnavailable;

                long target = GrowthTarget(dragon);
                var quote = Quote(state, dragon, target, selected.Slot, selected.Candy, true,
                    lifeDiscountBasisPoints?.Invoke() ?? default);
                if (selected.Count != quote.Count || selected.Seconds != quote.Seconds || selected.MissingXp != quote.MissingXp)
                    return RosterResult.StaleRevision;
                if (!quote.CanStart) return RosterResult.OutOfStock;
                state.Food.Stock[CandyIndex(quote.Candy)] -= quote.Count;
                state.Dragons[index] = dragon.Incubate(quote.Slot, now() + quote.Seconds,
                    Math.Max(dragon.Experience, target));
                return RosterResult.Applied;
            });

        internal RosterResult CollectIncubation(long revision, Guid id, int slot) =>
            ChangeDragon(revision, id, (state, index, dragon) =>
            {
                if (dragon.Location != DragonLocation.Incubator || dragon.IncubatorSlot != slot)
                    return RosterResult.WrongLocation;
                if (now() < dragon.IncubationEnds) return RosterResult.NotReady;
                state.Dragons[index] = dragon.Nourished(dragon.Experience, dragon.DigestUntil, true, DragonLocation.Bag);
                return RosterResult.Applied;
            });

        static IncubationOffer Quote(RosterSave state, OwnedDragon dragon, long target, int slot, FoodKind candy,
            bool slotAvailable, (int Time, int BonBon) discount)
        {
            long missing = Math.Max(0, target - dragon.Experience);
            long baseCount = missing == 0 ? 0 : FoodBoatBalance.CandyCount(missing, candy);
            long count = candy == FoodKind.BonBon && baseCount > 0
                ? Math.Max(1, Discount(baseCount, discount.BonBon)) : baseCount;
            long baseDuration = baseCount * (candy == FoodKind.BonBon ? 5 : 15);
            long duration = Math.Max(5, Discount(baseDuration, discount.Time));
            return new IncubationOffer(state.Revision, dragon.Id, slot, candy, missing, count, duration,
                state.Food.Stock[CandyIndex(candy)], slotAvailable);
        }

        static long Discount(long amount, int basisPoints) =>
            (long)Math.Ceiling(amount * ((10000 - Math.Max(0, Math.Min(10000, basisPoints))) / 10000m));

        bool SlotAvailable(RosterSave state, int slot) => slot >= 0 && slot < Math.Min(3, unlockedSlots())
            && state.Dragons.All(dragon => dragon.IncubatorSlot != slot);

        long GrowthTarget(OwnedDragon dragon) => Math.Max(1, growthTarget(dragon));

        static RosterResult CanFeed(OwnedDragon dragon, long time)
        {
            if (dragon == null) return RosterResult.UnknownDragon;
            if (dragon.Location != DragonLocation.Island) return RosterResult.WrongLocation;
            return dragon.DigestionRemaining(time) == 0 ? RosterResult.Applied : RosterResult.HungerNotMet;
        }

        RosterResult ChangeDragon(long revision, Guid id, Func<RosterSave, int, OwnedDragon, RosterResult> change) =>
            store.Change(revision, state =>
            {
                int index = state.Dragons.FindIndex(dragon => dragon.Id == id);
                return index < 0 ? RosterResult.UnknownDragon : change(state, index, state.Dragons[index]);
            });

        static int CandyIndex(FoodKind candy) => candy == FoodKind.BonBon ? 0 : 1;
        static int PotionIndex(DigestionPotion potion) => (int)potion + 2;
    }
}
