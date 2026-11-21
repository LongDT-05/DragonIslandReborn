using System;
using System.Collections.Generic;

namespace DragonIslandReborn
{
    // Sample state for the Island01 approval pass. It lives for one play session.
    internal sealed class BreedingReview
    {
        internal enum Page { Pair, Result, Sale, Upgrade, Incubate, Life, Breakthrough }

        internal sealed class Dragon
        {
            public readonly string Name;
            public int Stars { get; private set; }
            public bool Blessed { get; private set; }
            public bool IsAdult { get; private set; }

            public Dragon(string name, int stars)
            {
                Name = name;
                Stars = stars;
            }

            public bool Bless()
            {
                if (IsAdult || Blessed || Stars >= 29) return false;
                Stars++;
                Blessed = true;
                return true;
            }
            public void Mature()
            {
                Stars = Math.Min(Stars+1,MaxDragonStars);
                IsAdult = true;
            }
        }

        internal enum PodState { Locked, Empty, Selected, Incubating, Ready }
        internal enum UpgradeResult { Success, Failed, InsufficientFunds, MaxLevel }

        sealed class Incubator
        {
            public Dragon Dragon;
            public double EndsAt;
        }

        public const int MaxLevel = 12;
        public const int MaxDragonStars = 30;
        public const float CastDuration = 1.45f;
        public const int BlessingCost = 162_395;
        public const int BaseBonBonCost = 212;
        public const int KobeCost = 1;
        public const int ReviewIncubationSeconds = 15;
        public static readonly int[] Limits = { 10, 12, 14, 16, 18, 20, 22, 24, 25, 26, 27, 28 };
        public static readonly int[] Gold = {
            2_000_000, 5_000_000, 12_000_000, 25_000_000, 50_000_000, 100_000_000,
            180_000_000, 300_000_000, 500_000_000, 800_000_000, 1_200_000_000
        };
        public static readonly int[] Diamonds = { 300, 500, 900, 1500, 2500, 4000, 5500, 7500, 10000, 13000, 16000 };
        public static readonly Dragon[] Adults = {
            new Dragon("Hỏa Vũ", 1), new Dragon("Than Hồng", 20),
            new Dragon("Tro Đỏ", 28), new Dragon("Viêm Vũ", 29)
        };
        public static readonly string[] Breakthroughs = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };
        public static readonly int[] Bonuses = { 3, 3, 7, 7, 11, 11, 15, 15 };
        public static readonly string[] Medicines = { "Phổ biến", "Hiếm", "Cực hiếm", "Event" };
        public static readonly int[] MedicineAmounts = { 24, 79, 10, 10 };

        readonly int[] parents = { -1, -1 };
        readonly List<Dragon> bag = new List<Dragon> { new Dragon("Baby hệ Lửa", 1) };
        readonly Incubator[] pods = { new Incubator(), new Incubator(), new Incubator() };
        long gold = 5_000_000_000;
        long diamonds = 100_000;
        int pendingStars;
        float castStart;

        public Page CurrentPage { get; private set; }
        public int Level { get; private set; } = 1;
        public Dragon Baby { get; private set; }
        public IReadOnlyList<Dragon> Bag => bag;
        public int ActivePod { get; private set; }
        public int ActiveMedicine { get; set; }
        public int InspectedBreakthrough { get; set; } = 1;
        public int Rank { get; private set; } = 1;
        public int Crystals { get; private set; } = 1648;
        public int BonBon { get; private set; } = 23_759;
        public int Kobe { get; private set; } = 22;
        public int GoldMedicine { get; private set; } = 47;
        public int RedShards { get; private set; } = 4;
        public bool Casting => pendingStars != 0;
        public bool HasPair => parents[0] >= 0 && parents[1] >= 0;
        public int SalePrice => Baby == null ? 0 : Baby.Stars * 1000;
        public int TimeBonus => Rank >= 3 ? 7 : 3;
        public int CandyBonus => Rank >= 2 ? 3 : 0;
        public int BonBonCost => (int)Math.Ceiling(BaseBonBonCost*(1 - (.105m + CandyBonus/100m)));

        public int Parent(int index) => parents[index];
        public bool IsSelected(int index) => Array.IndexOf(parents,index) >= 0;
        public Dragon Pod(int index) => pods[index].Dragon;
        public double Remaining(int index,double now) => Math.Max(0,pods[index].EndsAt-now);
        public bool IsReserved(Dragon dragon) => Array.Exists(pods,pod => pod.Dragon == dragon);
        public float CastAge(float now) => Casting ? Math.Max(0, now - castStart) : 0;

        public void Show(Page next)
        {
            if (Casting) return;
            CurrentPage = next;
            if (next == Page.Breakthrough) InspectedBreakthrough = Math.Min(Rank, Breakthroughs.Length-1);
        }

        public void ShowMain() => Show(Baby == null ? Page.Pair : Page.Result);

        public bool SelectParent(int index)
        {
            if (Casting || Baby != null || index < 0 || index >= Adults.Length || IsSelected(index) || HasPair)
                return false;
            parents[parents[0] < 0 ? 0 : 1] = index;
            return true;
        }

        public void ClearParent(int slot)
        {
            if (!Casting && Baby == null) parents[slot] = -1;
        }

        public bool TryStart(float now)
        {
            if (!HasPair || Casting || Baby != null) return false;
            int sample = Math.Min(Adults[parents[0]].Stars, Adults[parents[1]].Stars);
            pendingStars = Math.Min(sample, Limits[Level - 1]);
            castStart = now;
            return true;
        }

        public void Advance(float now)
        {
            if (!Casting || CastAge(now) < CastDuration) return;
            Baby = new Dragon("Baby hệ Lửa", pendingStars);
            pendingStars = 0;
            CurrentPage = Page.Result;
        }

        public void CancelCast() => pendingStars = 0;

        public bool StoreBaby()
        {
            if (Baby == null) return false;
            bag.Add(Baby);
            Finish();
            return true;
        }

        public int SellBaby()
        {
            if (Baby == null || CurrentPage != Page.Sale) return 0;
            int price = SalePrice;
            gold += price;
            Finish();
            return price;
        }

        void Finish()
        {
            Baby = null;
            parents[0] = parents[1] = -1;
            CurrentPage = Page.Pair;
        }

        public bool TryBless()
        {
            if (Baby == null || Crystals < BlessingCost || !Baby.Bless()) return false;
            Crystals -= BlessingCost;
            return true;
        }

        public static int UpgradeChance(int level,bool payDiamonds)
        {
            if (level >= MaxLevel) return 0;
            return payDiamonds ? Math.Max(80,100-5*(level-1)) : BuildingEconomy.Chance(level,false);
        }

        public UpgradeResult TryUpgrade(bool payDiamonds,int roll)
        {
            if (Level >= MaxLevel) return UpgradeResult.MaxLevel;
            int cost = (payDiamonds ? Diamonds : Gold)[Level-1];
            if ((payDiamonds ? diamonds : gold) < cost) return UpgradeResult.InsufficientFunds;
            if (payDiamonds) diamonds -= cost;
            else gold -= cost;
            if (roll >= UpgradeChance(Level,payDiamonds)) return UpgradeResult.Failed;
            Level++;
            return UpgradeResult.Success;
        }

        public PodState Status(int index,double now)
        {
            if (index >= Rank) return PodState.Locked;
            var pod = pods[index];
            if (pod.Dragon == null) return PodState.Empty;
            if (pod.EndsAt <= 0) return PodState.Selected;
            return now < pod.EndsAt ? PodState.Incubating : PodState.Ready;
        }

        public void SelectPod(int index)
        {
            if (index >= 0 && index < pods.Length && index < Rank) ActivePod = index;
        }

        public bool CanAssign => pods[ActivePod].EndsAt <= 0;

        public bool AssignToPod(Dragon dragon)
        {
            if (dragon == null || dragon.IsAdult || !bag.Contains(dragon) || IsReserved(dragon) || !CanAssign)
                return false;
            pods[ActivePod].Dragon = dragon;
            return true;
        }

        public bool TryIncubate(double now)
        {
            if (Status(ActivePod,now) != PodState.Selected || BonBon < BonBonCost || Kobe < KobeCost)
                return false;
            BonBon -= BonBonCost;
            Kobe -= KobeCost;
            double reduction = .105 + TimeBonus/100.0;
            pods[ActivePod].EndsAt = now+Math.Ceiling(ReviewIncubationSeconds*(1-reduction));
            return true;
        }

        public bool TryCollect(int index,double now)
        {
            if (Status(index,now) != PodState.Ready) return false;
            var pod = pods[index];
            pod.Dragon.Mature();
            pod.Dragon = null;
            pod.EndsAt = 0;
            return true;
        }

        public static bool TryBreakthroughCost(int rank,out int goldPotions,out int shards)
        {
            // Rank II is the verified reference. Rank III values are only for playtesting.
            goldPotions = rank == 2 ? 100 : rank == 3 ? 150 : 0;
            shards = rank == 2 ? 2 : rank == 3 ? 3 : 0;
            return goldPotions > 0;
        }

        public bool TryBreakthrough()
        {
            int nextRank = Rank+1;
            if (InspectedBreakthrough != Rank || !TryBreakthroughCost(nextRank,out int potions,out int shards)
                || GoldMedicine < potions || RedShards < shards) return false;
            GoldMedicine -= potions;
            RedShards -= shards;
            Rank = nextRank;
            InspectedBreakthrough = Math.Min(Rank,Breakthroughs.Length-1);
            return true;
        }

        public void RefillReviewMaterials()
        {
            Crystals = Math.Max(Crystals,BlessingCost);
            GoldMedicine = Math.Max(GoldMedicine,250);
            RedShards = Math.Max(RedShards,5);
        }
    }
}
