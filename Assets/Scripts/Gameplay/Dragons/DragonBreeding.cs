using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace DragonIslandReborn
{
    [DataContract]
    internal sealed class BreedingSave
    {
        [DataMember(IsRequired = true)] internal int EggLevel = 1;
        [DataMember(IsRequired = true)] internal long[] Materials = new long[4];
        [DataMember(IsRequired = true)] internal HashSet<Guid> Completed = new HashSet<Guid>();

        internal bool IsValid() => EggLevel >= 1 && EggLevel <= BreedingRules.MaxEggLevel
            && Materials != null && Materials.Length == 4 && Materials.All(amount => amount >= 0)
            && Completed != null && !Completed.Contains(Guid.Empty);
    }

    internal sealed class BreedingQuote
    {
        internal long Revision { get; }
        internal Guid First { get; }
        internal Guid Second { get; }
        internal BreedingMaterial Material { get; }
        internal int Cost { get; }
        internal IReadOnlyList<int> StarWeights { get; }
        internal IReadOnlyList<BreedingSpecies> Outcomes { get; }

        internal BreedingQuote(long revision, Guid first, Guid second, BreedingMaterial material, int cost,
            IReadOnlyList<int> starWeights, BreedingSpecies[] outcomes)
        {
            Revision = revision;
            First = first;
            Second = second;
            Material = material;
            Cost = cost;
            StarWeights = starWeights;
            Outcomes = Array.AsReadOnly(outcomes);
        }
    }

    internal sealed class DragonBreeding
    {
        readonly DragonRosterStore store;
        readonly BreedingRules rules;
        readonly Func<int, int> roll;
        readonly Func<int, long?> blessingCost;

        internal DragonBreeding(DragonRosterStore store, BreedingRules rules, Func<int, int> roll = null,
            Func<int, long?> blessingCost = null)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            this.roll = roll ?? new Random().Next;
            this.blessingCost = blessingCost;
        }

        internal (long Revision, int EggLevel, IReadOnlyList<long> Materials) Read()
        {
            var state = store.Read();
            return (state.Revision, state.Breeding.EggLevel, Array.AsReadOnly(state.Breeding.Materials));
        }

        internal RosterResult Quote(Guid first, Guid second, out BreedingQuote quote) => Quote(store.Read(), first, second, out quote);

        internal RosterResult Breed(BreedingQuote quote, Guid operation, out Guid babyId)
        {
            babyId = Guid.Empty;
            if (quote == null) return RosterResult.InvalidData;
            Guid created = Guid.Empty;
            RosterResult result = Execute(quote.Revision, operation, state =>
            {
                var status = Quote(state, quote.First, quote.Second, out BreedingQuote current);
                if (status != RosterResult.Applied) return status;
                if (current.Material != quote.Material || current.Cost != quote.Cost
                    || !current.StarWeights.SequenceEqual(quote.StarWeights)
                    || !current.Outcomes.Select(species => species.Signature)
                        .SequenceEqual(quote.Outcomes.Select(species => species.Signature))) return RosterResult.InvalidData;
                int material = (int)current.Material;
                if (state.Breeding.Materials[material] < current.Cost) return RosterResult.OutOfStock;

                int starRoll = roll(100);
                int speciesTotal = current.Outcomes.Sum(entry => entry.Weight);
                int speciesRoll = roll(speciesTotal);
                if (starRoll < 0 || starRoll >= 100 || speciesRoll < 0 || speciesRoll >= speciesTotal)
                    return RosterResult.InvalidData;
                int stars = 1;
                while ((starRoll -= current.StarWeights[stars]) >= 0) stars++;
                int index = 0;
                while ((speciesRoll -= current.Outcomes[index].Weight) >= 0) index++;
                BreedingSpecies species = current.Outcomes[index];

                created = Guid.NewGuid();
                state.Breeding.Materials[material] -= current.Cost;
                state.Dragons.Add(new OwnedDragon(created, species.Id, species.Element, DragonStage.Baby, stars,
                    species.Name, DragonLocation.Bag, false, secondaryElementId: species.SecondaryElement));
                return RosterResult.Applied;
            });
            if (result == RosterResult.Applied) babyId = created;
            return result;
        }

        internal RosterResult QuoteBlessing(Guid id, out long revision, out long cost)
        {
            var state = store.Read();
            revision = state.Revision;
            return QuoteBlessing(state.Dragons.Find(dragon => dragon.Id == id), out cost);
        }

        internal RosterResult Bless(long revision, Guid operation, Guid id, long quotedCost) => Execute(revision, operation, state =>
        {
            int index = state.Dragons.FindIndex(dragon => dragon.Id == id);
            var status = QuoteBlessing(index < 0 ? null : state.Dragons[index], out long cost);
            if (status != RosterResult.Applied) return status;
            if (quotedCost != cost) return RosterResult.InvalidData;
            int material = (int)BreedingMaterial.MysticCrystal;
            if (state.Breeding.Materials[material] < cost) return RosterResult.OutOfStock;
            state.Breeding.Materials[material] -= cost;
            state.Dragons[index] = state.Dragons[index].Blessed();
            return RosterResult.Applied;
        });

        // Trusted gameplay has already authorized the upgrade. Its economy remains outside this service.
        internal RosterResult ApplyAuthorizedEggUpgrade(long revision, Guid operation) => Execute(revision, operation, state =>
        {
            if (state.Breeding.EggLevel == BreedingRules.MaxEggLevel) return RosterResult.EggAtMaximum;
            state.Breeding.EggLevel++;
            return RosterResult.Applied;
        });

        internal RosterResult GrantMaterial(long revision, Guid operation, BreedingMaterial material, long quantity) =>
            Execute(revision, operation, state =>
            {
                if (!Enum.IsDefined(typeof(BreedingMaterial), material) || quantity <= 0) return RosterResult.InvalidData;
                int index = (int)material;
                if (quantity > long.MaxValue - state.Breeding.Materials[index]) return RosterResult.InvalidData;
                state.Breeding.Materials[index] += quantity;
                return RosterResult.Applied;
            });

        RosterResult Execute(long revision, Guid operation, Func<RosterSave, RosterResult> command)
        {
            if (operation == Guid.Empty) return RosterResult.InvalidData;
            return store.Change(revision, state =>
            {
                if (state.Breeding.Completed.Contains(operation)) return RosterResult.NoChange;
                RosterResult result = command(state);
                if (result == RosterResult.Applied) state.Breeding.Completed.Add(operation);
                return result;
            });
        }

        RosterResult Quote(RosterSave state, Guid first, Guid second, out BreedingQuote quote)
        {
            quote = null;
            if (first == second) return RosterResult.InvalidData;
            var left = state.Dragons.Find(dragon => dragon.Id == first);
            var right = state.Dragons.Find(dragon => dragon.Id == second);
            if (left == null || right == null) return RosterResult.UnknownDragon;
            if (left.Stage != DragonStage.Adult || right.Stage != DragonStage.Adult) return RosterResult.AdultRequired;
            var outcomes = rules.Outcomes(left, right);
            if (outcomes.Length == 0) return RosterResult.NoBreedingOutcome;
            var price = rules.Price(state.Breeding.EggLevel, left.Stars, right.Stars);
            quote = new BreedingQuote(state.Revision, first, second, price.Material, price.Cost, price.StarWeights, outcomes);
            return RosterResult.Applied;
        }

        RosterResult QuoteBlessing(OwnedDragon dragon, out long cost)
        {
            cost = 0;
            if (dragon == null) return RosterResult.UnknownDragon;
            if (dragon.Stage != DragonStage.Baby) return RosterResult.BabyRequired;
            if (dragon.HasBeenBlessed) return RosterResult.NoChange;
            if (dragon.Location == DragonLocation.Incubator) return RosterResult.WrongLocation;
            if (dragon.Stars == 30) return RosterResult.InvalidData;
            long? configured = blessingCost?.Invoke(dragon.Stars);
            if (!configured.HasValue || configured.Value <= 0) return RosterResult.UpgradeNotAuthorized;
            cost = configured.Value;
            return RosterResult.Applied;
        }
    }
}
