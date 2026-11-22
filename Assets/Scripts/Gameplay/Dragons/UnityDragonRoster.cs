using System;
using UnityEngine;

namespace DragonIslandReborn
{
    internal static class UnityDragonRoster
    {
        internal const string LegacyKey = "DragonIsland.Reborn.Construction.v1";

        // Compose both services on the Unity main thread. They use the same profile and revision.
        internal static DragonRoster Open(Func<Guid, bool> meetsHungerCondition = null) =>
            new DragonRoster(OpenStore(), meetsHungerCondition);

        internal static FoodBoat OpenFoodBoat(Func<long> playerLevel, Func<int> unlockedSlots,
            Func<string, bool> ownsSkin = null, Func<OwnedDragon, long> growthTarget = null,
            Func<(int Time, int BonBon)> lifeDiscountBasisPoints = null) =>
            new FoodBoat(OpenStore(), playerLevel, unlockedSlots, ownsSkin, growthTarget,
                lifeDiscountBasisPoints: lifeDiscountBasisPoints);

        static DragonRosterStore OpenStore() => new DragonRosterStore(Application.persistentDataPath, () =>
            PlayerPrefs.HasKey(LegacyKey) ? PlayerPrefs.GetString(LegacyKey) : null);
    }
}
