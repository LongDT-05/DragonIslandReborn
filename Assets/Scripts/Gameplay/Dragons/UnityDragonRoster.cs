using System;
using UnityEngine;

namespace DragonIslandReborn
{
    internal static class UnityDragonRoster
    {
        internal const string LegacyKey = "DragonIsland.Reborn.Construction.v1";

        // Compose services on the Unity main thread. They use the same profile and revision.
        internal static DragonRoster Open(Func<Guid, bool> meetsHungerCondition = null) =>
            new DragonRoster(OpenStore(), meetsHungerCondition);

        internal static FoodBoat OpenFoodBoat(Func<long> playerLevel, Func<string, bool> ownsSkin = null) =>
            new FoodBoat(OpenStore(), playerLevel, ownsSkin);

        internal static LifeTower OpenLifeTower() => new LifeTower(OpenStore());

        internal static DragonBreeding OpenBreeding(BreedingRules rules, Func<int, long?> blessingCost = null) =>
            new DragonBreeding(OpenStore(), rules, blessingCost: blessingCost);

        static DragonRosterStore OpenStore() => new DragonRosterStore(Application.persistentDataPath, () =>
            PlayerPrefs.HasKey(LegacyKey) ? PlayerPrefs.GetString(LegacyKey) : null);
    }
}
