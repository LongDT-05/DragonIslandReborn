using System;

namespace DragonIslandReborn
{
    internal enum FoodKind { Fruit, Meat, BonBon, Kobe }
    internal enum DigestionPotion { HalfHour, OneHour, ThreeHours }
    internal enum FoodUpgradeCurrency { Gold, Diamonds }

    internal static class FoodBoatBalance
    {
        internal static bool IsOrdinary(FoodKind food) => food == FoodKind.Fruit || food == FoodKind.Meat;
        internal static bool IsCandy(FoodKind food) => food == FoodKind.BonBon || food == FoodKind.Kobe;

        internal static (long DragonXp, int DigestionSeconds, long ReferenceXp, int GoldPerMinute,
            long TotalGold, long EffectivePlayerLevel) Stats(FoodKind food, int level)
        {
            if (food == FoodKind.BonBon) return (1000, 15, 0, 0, 0, 0);
            if (food == FoodKind.Kobe) return (500000, 15, 0, 0, 0, 0);
            if (level < 1 || !IsOrdinary(food)) throw new ArgumentOutOfRangeException(nameof(level));
            // Preserve the supplied anchors and extend the missing levels as tuning defaults.
            if (food == FoodKind.Fruit)
                return (Math.Min(300L, 50L * level), 1800, Math.Max(0L, 20L * level - 20),
                    25, 750, 3L * level);

            long referenceXp = level <= 101
                ? 1466615L * level / 101
                : 1466615L + 43999L * (level - 101L);
            return (Math.Min(11600L, 11600L * level / 101), 43200, referenceXp, 20, 14400, 3L * level);
        }

        internal static (long MinimumPlayerLevel, long Price) Upgrade(FoodKind food, int targetLevel,
            FoodUpgradeCurrency currency)
        {
            long target = targetLevel;
            long goldGate = 3 * target + (food == FoodKind.Meat ? 17 : 0);
            return currency == FoodUpgradeCurrency.Gold
                ? (goldGate, food == FoodKind.Fruit ? 50000L * target / 7 : 132500000L * target / 102)
                : (Math.Max(1, goldGate - 2), food == FoodKind.Fruit ? Math.Max(1, 12 * target / 7)
                    : Math.Max(1, 249 * target / 102));
        }

        internal static int ReliefSeconds(DigestionPotion potion) => potion switch
        {
            DigestionPotion.HalfHour => 1800,
            DigestionPotion.OneHour => 3600,
            DigestionPotion.ThreeHours => 10800,
            _ => 0
        };

        internal static long DefaultGrowthTarget(OwnedDragon dragon) => 1000L * dragon.Stars * dragon.Stars;

        internal static long CandyCount(long remainingXp, FoodKind candy) =>
            1 + (remainingXp - 1) / Stats(candy, 1).DragonXp;
    }
}
