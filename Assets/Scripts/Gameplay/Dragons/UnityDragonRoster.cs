using System;
using UnityEngine;

namespace DragonIslandReborn
{
    internal static class UnityDragonRoster
    {
        internal const string LegacyKey = "DragonIsland.Reborn.Construction.v1";

        // Call on the Unity main thread from the gameplay composition root.
        internal static DragonRoster Open(Func<Guid, bool> meetsHungerCondition = null) =>
            new DragonRoster(new DragonRosterStore(Application.persistentDataPath, () =>
                PlayerPrefs.HasKey(LegacyKey) ? PlayerPrefs.GetString(LegacyKey) : null), meetsHungerCondition);
    }
}
