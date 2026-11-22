using System;
using System.Collections.Generic;
using System.Linq;

namespace DragonIslandReborn
{
    internal enum BreedingMaterial { Amber, Quartz, Ruby, MysticCrystal }
    internal enum BreedingRarity { Common, Rare, VeryRare, Material, Event }

    internal sealed class BreedingSpecies
    {
        internal string Id { get; }
        internal string Name { get; }
        internal string Element { get; }
        internal string SecondaryElement { get; }
        internal BreedingRarity Rarity { get; }
        internal int Weight { get; }
        internal (string, string, string, string, BreedingRarity, int) Signature =>
            (Id, Name, Element, SecondaryElement, Rarity, Weight);

        internal BreedingSpecies(string id, string name, string element, string secondaryElement,
            BreedingRarity rarity, int weight)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(element)
                || !Enum.IsDefined(typeof(BreedingRarity), rarity) || weight <= 0
                || (rarity == BreedingRarity.Common ? secondaryElement != null
                    : string.IsNullOrWhiteSpace(secondaryElement) || secondaryElement == element))
                throw new ArgumentException("Invalid breeding species.");

            Id = id;
            Name = name;
            Element = element;
            SecondaryElement = secondaryElement;
            Rarity = rarity;
            Weight = weight;
        }
    }

    internal sealed class BreedingRules
    {
        internal const int MaxEggLevel = 12;
        static readonly int[] Weights = { 10, 20, 40, 20, 10 };
        readonly int[] limits;
        readonly BreedingSpecies[] species;

        internal BreedingRules(IEnumerable<int> eggLimits, IEnumerable<BreedingSpecies> species)
        {
            limits = eggLimits.ToArray();
            if (limits.Length != MaxEggLevel || limits[0] != 10 || limits[MaxEggLevel - 1] != 28
                || !limits.SequenceEqual(limits.OrderBy(limit => limit)))
                throw new ArgumentException("Invalid egg limits.", nameof(eggLimits));

            this.species = species.ToArray();
            if (this.species.Any(entry => entry == null)
                || this.species.Select(entry => entry.Id).Distinct(StringComparer.Ordinal).Count() != this.species.Length
                || this.species.Sum(entry => (long)entry.Weight) > int.MaxValue)
                throw new ArgumentException("Invalid breeding catalog.", nameof(species));
        }

        // The five known common species and the Living GDD's proposed star caps. Add hybrid rows when confirmed.
        internal static BreedingRules CreatePlaytest() => new BreedingRules(
            new[] { 10, 12, 14, 16, 18, 20, 22, 24, 25, 26, 27, 28 }, new[]
            {
                new BreedingSpecies("fire_dragon", "Rồng Lửa", "fire", null, BreedingRarity.Common, 1),
                new BreedingSpecies("thunder_dragon", "Rồng Sấm", "thunder", null, BreedingRarity.Common, 1),
                new BreedingSpecies("ice_dragon", "Rồng Băng", "ice", null, BreedingRarity.Common, 1),
                new BreedingSpecies("earth_dragon", "Rồng Đất", "earth", null, BreedingRarity.Common, 1),
                new BreedingSpecies("plant_dragon", "Rồng Cây", "plant", null, BreedingRarity.Common, 1)
            });

        internal BreedingSpecies[] Outcomes(OwnedDragon first, OwnedDragon second) => species.Where(entry =>
            entry.Rarity != BreedingRarity.Event && (entry.SecondaryElement == null
                ? HasElement(first, entry.Element) || HasElement(second, entry.Element)
                : (HasElement(first, entry.Element) && HasElement(second, entry.SecondaryElement))
                    || (HasElement(second, entry.Element) && HasElement(first, entry.SecondaryElement)))).ToArray();

        static bool HasElement(OwnedDragon dragon, string element) =>
            dragon.ElementId == element || dragon.SecondaryElementId == element;

        internal (BreedingMaterial Material, int Cost, IReadOnlyList<int> StarWeights) Price(int eggLevel, int first, int second)
        {
            int total = first + second;
            int cap = limits[eggLevel - 1];
            int center = Math.Min(cap, total / 2);
            int highest = Math.Min(cap, center + 2);
            var starWeights = new int[highest + 1];
            for (int i = 0; i < Weights.Length; i++)
                starWeights[Math.Max(1, Math.Min(cap, center + i - 2))] += Weights[i];

            if (highest >= 25) return (BreedingMaterial.Ruby, 1000 - 50 * (60 - total), Array.AsReadOnly(starWeights));
            if (highest >= 16) return (BreedingMaterial.Quartz, Math.Max(1, 300 + 35 * (total - 29)), Array.AsReadOnly(starWeights));
            int amber = total <= 6 ? (70 * total + 5) / 6 : 95 + (150 * (total - 7) + 12) / 13;
            return (BreedingMaterial.Amber, amber, Array.AsReadOnly(starWeights));
        }
    }
}
