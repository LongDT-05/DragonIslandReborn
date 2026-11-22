using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace DragonIslandReborn
{
    internal enum DragonStage { Baby, Adult }
    internal enum DragonLocation { Bag, Island }
    internal enum RosterResult
    {
        Applied, NoChange, StaleRevision, UnknownDragon, InvalidData, WrongLocation,
        IslandFull, HungerNotMet, AdultRequired, CapacityAtMaximum, SaveUnavailable
    }

    [DataContract]
    internal sealed class OwnedDragon
    {
        [DataMember(IsRequired = true)] public Guid Id { get; private set; }
        [DataMember(IsRequired = true)] public string SpeciesId { get; private set; }
        [DataMember(IsRequired = true)] public string ElementId { get; private set; }
        [DataMember(IsRequired = true)] public DragonStage Stage { get; private set; }
        [DataMember(IsRequired = true)] public int Stars { get; private set; }
        [DataMember(IsRequired = true)] public string DisplayName { get; private set; }
        [DataMember(IsRequired = true)] public DragonLocation Location { get; private set; }
        [DataMember(IsRequired = true)] public bool HasBeenBlessed { get; private set; }

        internal OwnedDragon(Guid id, string speciesId, string elementId, DragonStage stage,
            int stars, string displayName, DragonLocation location, bool hasBeenBlessed)
        {
            Id = id;
            SpeciesId = speciesId;
            ElementId = elementId;
            Stage = stage;
            Stars = stars;
            DisplayName = displayName;
            Location = location;
            HasBeenBlessed = hasBeenBlessed;
        }

        internal bool IsValid => Id != Guid.Empty && !string.IsNullOrWhiteSpace(SpeciesId)
            && !string.IsNullOrWhiteSpace(ElementId) && !string.IsNullOrWhiteSpace(DisplayName)
            && Enum.IsDefined(typeof(DragonStage), Stage) && Enum.IsDefined(typeof(DragonLocation), Location)
            && Stars >= 1 && Stars <= 30;

        internal OwnedDragon With(string name, DragonLocation location) =>
            new OwnedDragon(Id, SpeciesId, ElementId, Stage, Stars, name, location, HasBeenBlessed);
    }

    internal sealed class RosterSnapshot
    {
        public long Revision { get; }
        public int IslandCapacity { get; }
        public int IslandCount { get; }
        public Guid? ChampionId { get; }
        public IReadOnlyList<OwnedDragon> Dragons { get; }
        public IReadOnlyList<OwnedDragon> TeamCandidates { get; }

        internal RosterSnapshot(RosterSave save)
        {
            Revision = save.Revision;
            IslandCapacity = save.Capacity;
            IslandCount = save.IslandCount;
            ChampionId = save.ChampionId;
            Dragons = Array.AsReadOnly(save.Dragons.ToArray());
            TeamCandidates = Array.AsReadOnly(save.Dragons.Where(dragon => dragon.Stage == DragonStage.Adult).ToArray());
        }
    }

    [DataContract]
    internal sealed class RosterSave
    {
        internal const int CurrentVersion = 1;
        internal const int InitialCapacity = 6;
        internal const int MaximumCapacity = 9;

        [DataMember(IsRequired = true)] internal int Version = CurrentVersion;
        [DataMember(IsRequired = true)] internal long Revision;
        [DataMember(IsRequired = true)] internal int Capacity = InitialCapacity;
        [DataMember(IsRequired = true)] internal Guid? ChampionId;
        [DataMember(IsRequired = true)] internal List<OwnedDragon> Dragons = new List<OwnedDragon>();
        [DataMember] internal string ConstructionV1Archive;

        internal int IslandCount => Dragons.Count(dragon => dragon.Location == DragonLocation.Island);

        internal bool IsValid()
        {
            if (Version != CurrentVersion || Revision < 0 || Capacity < InitialCapacity
                || Capacity > MaximumCapacity || Dragons == null)
                return false;

            var ids = new HashSet<Guid>();
            foreach (OwnedDragon dragon in Dragons)
                if (dragon == null || !dragon.IsValid || !ids.Add(dragon.Id)) return false;

            return IslandCount <= Capacity && (!ChampionId.HasValue || Dragons.Any(
                dragon => dragon.Id == ChampionId && dragon.Stage == DragonStage.Adult));
        }
    }

    // Gameplay owns the roster. Only trusted gameplay callers grant dragons or capacity upgrades.
    internal sealed class DragonRoster
    {
        readonly DragonRosterStore store;
        readonly Func<Guid, bool> meetsHungerCondition;

        internal DragonRoster(DragonRosterStore store, Func<Guid, bool> meetsHungerCondition = null)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.meetsHungerCondition = meetsHungerCondition;
        }

        internal RosterSnapshot Read() => new RosterSnapshot(store.Read());

        internal RosterResult Grant(long revision, string speciesId, string elementId, DragonStage stage,
            int stars, string name, DragonLocation location, bool hasBeenBlessed = false) =>
            store.Change(revision, state =>
            {
                var dragon = new OwnedDragon(Guid.NewGuid(), speciesId, elementId, stage, stars,
                    name?.Trim(), location, hasBeenBlessed);
                if (!dragon.IsValid) return RosterResult.InvalidData;
                if (location == DragonLocation.Island && state.IslandCount == state.Capacity)
                    return RosterResult.IslandFull;
                state.Dragons.Add(dragon);
                return RosterResult.Applied;
            });

        internal RosterResult Rename(long revision, Guid id, string name) =>
            ChangeDragon(revision, id, (state, index, dragon) =>
            {
                if (string.IsNullOrWhiteSpace(name)) return RosterResult.InvalidData;
                string trimmed = name.Trim();
                if (dragon.DisplayName == trimmed) return RosterResult.NoChange;
                state.Dragons[index] = dragon.With(trimmed, dragon.Location);
                return RosterResult.Applied;
            });

        internal RosterResult MoveToBag(long revision, Guid id) =>
            ChangeDragon(revision, id, (state, index, dragon) =>
            {
                if (dragon.Location != DragonLocation.Island) return RosterResult.WrongLocation;
                if (meetsHungerCondition?.Invoke(id) != true) return RosterResult.HungerNotMet;
                state.Dragons[index] = dragon.With(dragon.DisplayName, DragonLocation.Bag);
                return RosterResult.Applied;
            });

        internal RosterResult PlaceOnIsland(long revision, Guid id) =>
            ChangeDragon(revision, id, (state, index, dragon) =>
            {
                if (dragon.Location != DragonLocation.Bag) return RosterResult.WrongLocation;
                if (state.IslandCount == state.Capacity) return RosterResult.IslandFull;
                state.Dragons[index] = dragon.With(dragon.DisplayName, DragonLocation.Island);
                return RosterResult.Applied;
            });

        internal RosterResult SetChampion(long revision, Guid id) =>
            ChangeDragon(revision, id, (state, index, dragon) =>
            {
                if (dragon.Stage != DragonStage.Adult) return RosterResult.AdultRequired;
                if (state.ChampionId == id) return RosterResult.NoChange;
                state.ChampionId = id;
                return RosterResult.Applied;
            });

        // Called after the log upgrade is authorized by gameplay. This method does not charge a price.
        internal RosterResult ApplyLogUpgrade(long revision) =>
            store.Change(revision, state =>
            {
                if (state.Capacity == RosterSave.MaximumCapacity) return RosterResult.CapacityAtMaximum;
                state.Capacity++;
                return RosterResult.Applied;
            });

        RosterResult ChangeDragon(long revision, Guid id, Func<RosterSave, int, OwnedDragon, RosterResult> command) =>
            store.Change(revision, state =>
            {
                int index = state.Dragons.FindIndex(dragon => dragon.Id == id);
                return index < 0 ? RosterResult.UnknownDragon : command(state, index, state.Dragons[index]);
            });
    }
}
