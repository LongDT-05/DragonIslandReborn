using System;

namespace DragonIslandReborn
{
    public static class BuildingEconomy
    {
        public const int MaxLevel = 30;
        public static readonly int[] BuildPrices = { 1000, 10000, 10000, 20000 };
        public static readonly int[] Cycle = { 60, 180, 900, 900 };
        static readonly double GoldMultiplier = Math.Pow(2500, 1d / 28);
        static readonly int[] Ore = MakeOre();

        static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

        static int[] MakeOre()
        {
            var table = new int[MaxLevel + 1];
            table[1] = 1;
            for (int level = 2; level <= MaxLevel; level++)
                table[level] = Math.Max(table[level - 1] + 1, Round(Math.Pow(365, (level - 1d) / 29)));
            return table;
        }

        public static int Output(int kind, int level)
        {
            if (kind == 0) return Round(87 * Math.Pow(12731d / 87, (level - 1d) / 29));
            if (kind == 1) return level == 1 ? 5 : Round(8 * Math.Pow(2084d / 8, (level - 2d) / 28));
            return Ore[level];
        }

        public static long Capacity(int kind, int level)
        {
            long seconds = 14400L + 244800L * (level - 1) / 29;
            return seconds / Cycle[kind] * Output(kind, level);
        }

        public static int Price(int level, bool diamonds)
        {
            if (level == MaxLevel) return 0;
            if (diamonds) return level < 10 ? 200 : level < 20 ? 500 : 750;
            return Round(100 * Math.Pow(GoldMultiplier, level - 1)) * 1000;
        }

        public static int Chance(int level, bool diamonds)
        {
            if (level == MaxLevel) return 0;
            if (diamonds) return level < 10 ? 100 : level < 20 ? 95 : 90;
            return Math.Max(10, 110 - 10 * level);
        }

        // Return both amount and the start of the next cycle, preserving a partial cycle
        // unless the warehouse is full.
        public static (long amount, long since) Accrue(int kind, int level, long amount, long since, long now)
        {
            if (since <= 0) return (amount, now);
            if (now < since) return (amount, since);
            long cap = Capacity(kind, level);
            if (amount >= cap) return (cap, now);
            int period = Cycle[kind], output = Output(kind, level);
            long elapsed = (now - since) / period;
            long needed = (cap - amount + output - 1) / output;
            if (elapsed >= needed) return (cap, now);
            return (amount + elapsed * output, since + elapsed * period);
        }
    }
}
