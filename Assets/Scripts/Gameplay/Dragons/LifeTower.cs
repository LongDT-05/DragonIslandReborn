using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace DragonIslandReborn
{
    internal enum FairyMedicine { Common, Rare, VeryRare, Event }
    internal enum BreakthroughRewardSource { EventExchange, Achievement }

    [DataContract]
    internal sealed class LifeTowerSave
    {
        [DataMember(IsRequired = true)] internal int Level = 1;
        [DataMember(IsRequired = true)] internal long Experience;
        [DataMember(IsRequired = true)] internal int Rank;
        [DataMember(IsRequired = true)] internal long FairyDust;
        [DataMember(IsRequired = true)] internal long BreakthroughStones;
        [DataMember(IsRequired = true)] internal long[] Medicines = new long[4];
        [DataMember(IsRequired = true)] internal HashSet<Guid> ClaimedRewards = new HashSet<Guid>();

        internal int UnlockedSlots => Math.Max(1, Math.Min(3, Rank));

        internal (int Time, int BonBon) Discounts
        {
            get
            {
                int basic = (Math.Min(Level, 70) - 1) * 1050 / 69;
                return (basic + LifeTower.BreakthroughBonus((Rank + 1) / 2),
                    basic + LifeTower.BreakthroughBonus(Rank / 2));
            }
        }

        internal bool IsValid() => Level >= 1 && Experience >= 0
            && Experience < LifeTower.RequiredExperience(Level) && Rank >= 0 && Rank <= LifeTower.MaxRank
            && FairyDust >= 0 && BreakthroughStones >= 0 && Medicines != null && Medicines.Length == 4
            && Medicines.All(quantity => quantity >= 0) && ClaimedRewards != null && !ClaimedRewards.Contains(Guid.Empty);
    }

    internal sealed class LifeTowerSnapshot
    {
        internal long Revision { get; }
        internal int Level { get; }
        internal long Experience { get; }
        internal long NextLevelExperience { get; }
        internal int Rank { get; }
        internal long FairyDust { get; }
        internal long BreakthroughStones { get; }
        internal IReadOnlyList<long> Medicines { get; }
        internal int UnlockedSlots { get; }
        internal (int Time, int BonBon) Discounts { get; }
        internal (int Dust, int Stones)? NextRankCost { get; }

        internal LifeTowerSnapshot(RosterSave state)
        {
            var tower = state.LifeTower;
            Revision = state.Revision;
            Level = tower.Level;
            Experience = tower.Experience;
            NextLevelExperience = LifeTower.RequiredExperience(Level);
            Rank = tower.Rank;
            FairyDust = tower.FairyDust;
            BreakthroughStones = tower.BreakthroughStones;
            Medicines = Array.AsReadOnly(tower.Medicines);
            UnlockedSlots = tower.UnlockedSlots;
            Discounts = tower.Discounts;
            NextRankCost = Rank == LifeTower.MaxRank ? null : LifeTower.BreakthroughCost(Rank + 1);
        }
    }

    internal sealed class LifeTower
    {
        internal const int MaxRank = 8;
        static readonly int[] MedicineExperience = { 20, 100, 500, 2000 };
        static readonly int[] CumulativeBonus = { 0, 300, 1000, 2100, 3600 };
        readonly DragonRosterStore store;

        internal LifeTower(DragonRosterStore store) =>
            this.store = store ?? throw new ArgumentNullException(nameof(store));

        internal LifeTowerSnapshot Read() => new LifeTowerSnapshot(store.Read());

        internal static long RequiredExperience(int level) =>
            (long)Math.Min(long.MaxValue, 20m * Math.Ceiling(11m * level * level / 35m));

        internal static int BreakthroughBonus(int numberOfUpgrades) => CumulativeBonus[numberOfUpgrades];

        internal static (int Dust, int Stones) BreakthroughCost(int rank) => (50 * rank, rank);

        // Called by trusted reward systems. Reward id identifies one completed exchange or achievement.
        internal RosterResult GrantBreakthroughReward(long revision, Guid rewardId, BreakthroughRewardSource source,
            long fairyDust, long breakthroughStones) => store.Change(revision, state =>
        {
            var tower = state.LifeTower;
            if (rewardId == Guid.Empty || !Enum.IsDefined(typeof(BreakthroughRewardSource), source)
                || fairyDust < 0 || breakthroughStones < 0 || (fairyDust == 0 && breakthroughStones == 0))
                return RosterResult.InvalidData;
            if (tower.ClaimedRewards.Contains(rewardId)) return RosterResult.NoChange;
            if (fairyDust > long.MaxValue - tower.FairyDust || breakthroughStones > long.MaxValue - tower.BreakthroughStones)
                return RosterResult.InvalidData;

            tower.ClaimedRewards.Add(rewardId);
            tower.FairyDust += fairyDust;
            tower.BreakthroughStones += breakthroughStones;
            return RosterResult.Applied;
        });

        internal RosterResult GrantMedicine(long revision, FairyMedicine medicine, long quantity) =>
            store.Change(revision, state =>
            {
                if (!Enum.IsDefined(typeof(FairyMedicine), medicine) || quantity <= 0
                    || quantity > long.MaxValue - state.LifeTower.Medicines[(int)medicine])
                    return RosterResult.InvalidData;
                state.LifeTower.Medicines[(int)medicine] += quantity;
                return RosterResult.Applied;
            });

        internal RosterResult UseMedicine(long revision, FairyMedicine medicine, long quantity = 1) =>
            store.Change(revision, state =>
            {
                if (!Enum.IsDefined(typeof(FairyMedicine), medicine) || quantity <= 0)
                    return RosterResult.InvalidData;
                var tower = state.LifeTower;
                int index = (int)medicine;
                if (tower.Medicines[index] < quantity) return RosterResult.OutOfStock;
                int experience = MedicineExperience[index];
                if (quantity > (long.MaxValue - tower.Experience) / experience)
                    return RosterResult.InvalidData;

                long progress = tower.Experience + quantity * experience;
                int level = tower.Level;
                long required = RequiredExperience(level);
                while (progress >= required)
                {
                    if (level == int.MaxValue) return RosterResult.InvalidData;
                    progress -= required;
                    required = RequiredExperience(++level);
                }
                tower.Medicines[index] -= quantity;
                tower.Level = level;
                tower.Experience = progress;
                return RosterResult.Applied;
            });

        internal RosterResult BreakThrough(long revision) => store.Change(revision, state =>
        {
            var tower = state.LifeTower;
            if (tower.Rank == MaxRank) return RosterResult.BreakthroughAtMaximum;
            int nextRank = tower.Rank + 1;
            var cost = BreakthroughCost(nextRank);
            if (tower.FairyDust < cost.Dust || tower.BreakthroughStones < cost.Stones)
                return RosterResult.OutOfStock;
            tower.FairyDust -= cost.Dust;
            tower.BreakthroughStones -= cost.Stones;
            tower.Rank = nextRank;
            return RosterResult.Applied;
        });
    }
}
