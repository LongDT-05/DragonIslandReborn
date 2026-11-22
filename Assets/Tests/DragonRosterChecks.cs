using System;
using System.IO;
using System.Linq;

namespace DragonIslandReborn
{
    internal static class DragonRosterChecks
    {
        // Actual before-restart fixture reported by Gemini in the GDB-001 handoff for GDB-002.
        const string ConstructionFixture = "{\"gold\":12000049103,\"diamonds\":19800,\"xp\":0,\"amber\":0,\"quartz\":0,"
            + "\"plots\":[{\"kind\":0,\"level\":2,\"stored\":0,\"since\":1795275108},"
            + "{\"kind\":-1,\"level\":0,\"stored\":0,\"since\":0},"
            + "{\"kind\":-1,\"level\":0,\"stored\":0,\"since\":0},"
            + "{\"kind\":-1,\"level\":0,\"stored\":0,\"since\":0}]}";

        internal static void Run(Action<string> report)
        {
            string directory = Path.Combine(Path.GetTempPath(), "dragon-roster-" + Guid.NewGuid().ToString("N"));
            try
            {
                Check("MIGRATION", () => Migration(Path.Combine(directory, "migration")), report);
                Check("CAPACITY", () => Capacity(Path.Combine(directory, "capacity")), report);
                Check("IDENTITY", () => Identity(Path.Combine(directory, "identity")), report);
                Check("RECOVERY", () => Recovery(Path.Combine(directory, "recovery")), report);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
            report("DRAGON-001 PASS 4/4");
        }

        static void Check(string name, Action test, Action<string> report)
        {
            try { test(); }
            catch (Exception error) { throw new InvalidOperationException("DRAGON-001 " + name + " FAIL", error); }
            report("DRAGON-001 " + name + " PASS");
        }

        static void Migration(string path)
        {
            string source = ConstructionFixture;
            int reads = 0;
            var store = new DragonRosterStore(path, () => { reads++; return source; });
            var first = store.Read();
            Require(first.Dragons.Count == 0 && first.Capacity == 6 && first.Revision == 0,
                "New roster must start empty at six.");
            Require(first.ConstructionV1Archive == ConstructionFixture, "Legacy resource data changed.");
            var reopened = new DragonRosterStore(path, () => throw new Exception("Repeated migration."));
            Require(reopened.Read().ConstructionV1Archive == source && reads == 1, "Migration did not persist exactly.");
            string invalid = Path.Combine(path, "invalid");
            Require(new DragonRoster(new DragonRosterStore(invalid, () => "{}"))
                .ApplyLogUpgrade(0) == RosterResult.SaveUnavailable, "Accepted malformed legacy data.");
            Require(!File.Exists(Path.Combine(invalid, "dragon-roster.json")), "Replaced invalid legacy with default.");
        }

        static void Capacity(string path)
        {
            var roster = new DragonRoster(new DragonRosterStore(path));
            for (int i = 0; i < 6; i++) Require(Grant(roster, DragonStage.Adult) == RosterResult.Applied, "Island filled early.");
            Require(Grant(roster, DragonStage.Adult) == RosterResult.IslandFull, "Allowed a seventh dragon at capacity six.");
            Require(Grant(roster, DragonStage.Adult, DragonLocation.Bag) == RosterResult.Applied, "Island limit constrained bag.");
            Guid id = roster.Read().Dragons.Single(dragon => dragon.Location == DragonLocation.Bag).Id;
            Require(roster.PlaceOnIsland(roster.Read().Revision, id) == RosterResult.IslandFull, "Bag placement bypassed cap.");
            for (int i = 7; i <= 9; i++)
            {
                Require(roster.ApplyLogUpgrade(roster.Read().Revision) == RosterResult.Applied, "Log upgrade failed.");
                if (i == 7)
                    Require(roster.PlaceOnIsland(roster.Read().Revision, id) == RosterResult.Applied, "New slot unavailable.");
                else Require(Grant(roster, DragonStage.Adult) == RosterResult.Applied, "New slot unavailable.");
                Require(roster.Read().IslandCapacity == i && roster.Read().IslandCount == i, "Unexpected cap or occupancy.");
            }
            Require(roster.ApplyLogUpgrade(roster.Read().Revision) == RosterResult.CapacityAtMaximum, "Exceeded nine.");
            Require(Grant(roster, DragonStage.Baby) == RosterResult.IslandFull, "Exceeded nine occupants.");
        }

        static void Identity(string path)
        {
            var store = new DragonRosterStore(path);
            var roster = new DragonRoster(store);
            Require(roster.Grant(0, "fire-dragon", "fire", DragonStage.Baby, 31, "Rồng", DragonLocation.Island)
                == RosterResult.InvalidData, "Accepted more than 30 stars.");
            Require(Grant(roster, DragonStage.Baby) == RosterResult.Applied, "Could not grant Baby.");
            Require(Grant(roster, DragonStage.Adult) == RosterResult.Applied, "Could not grant Adult.");
            RosterSnapshot first = roster.Read();
            Guid baby = first.Dragons[0].Id, adult = first.Dragons[1].Id;
            Require(roster.SetChampion(first.Revision, baby) == RosterResult.AdultRequired, "Baby became Champion.");
            Require(roster.MoveToBag(first.Revision, adult) == RosterResult.HungerNotMet, "Hunger policy default allowed move.");
            var eligible = new DragonRoster(new DragonRosterStore(path), id => id == adult);
            Require(eligible.MoveToBag(first.Revision, adult) == RosterResult.Applied, "Eligible move rejected.");
            Require(roster.Rename(first.Revision, adult, "Tro Đỏ") == RosterResult.StaleRevision, "Accepted stale command.");
            Require(roster.Rename(eligible.Read().Revision, adult, "  Tro Đỏ  ") == RosterResult.Applied, "Rename rejected.");
            Require(roster.SetChampion(roster.Read().Revision, adult) == RosterResult.Applied, "Adult Champion rejected.");
            var beforeRetry = roster.Read();
            Require(roster.MoveToBag(beforeRetry.Revision, adult) == RosterResult.WrongLocation
                && roster.SetChampion(beforeRetry.Revision, adult) == RosterResult.NoChange
                && roster.Read().Revision == beforeRetry.Revision, "Rejected or repeated intent changed revision.");
            RosterSnapshot loaded = new DragonRoster(new DragonRosterStore(path)).Read();
            OwnedDragon candidate = loaded.TeamCandidates.Single();
            Require(candidate.Id == adult && candidate.Location == DragonLocation.Bag && candidate.DisplayName == "Tro Đỏ"
                && loaded.ChampionId == adult && candidate.Stars == 30 && candidate.ElementId == "fire"
                && candidate.SpeciesId == "fire-dragon" && candidate.HasBeenBlessed
                && loaded.Dragons.Count == 2 && loaded.IslandCount == 1
                && first.Dragons[1].Location == DragonLocation.Island, "Identity, snapshots or eligibility changed across reload.");
        }

        static void Recovery(string path)
        {
            var store = new DragonRosterStore(path);
            var roster = new DragonRoster(store);
            Require(Grant(roster, DragonStage.Adult) == RosterResult.Applied, "Could not write primary.");
            var saved = roster.Read();
            string location = Path.Combine(path, "dragon-roster.json");
            string backup = location + ".bak";
            string json = File.ReadAllText(location);
            File.Delete(backup);
            Directory.CreateDirectory(backup);
            Require(roster.ApplyLogUpgrade(saved.Revision) == RosterResult.SaveUnavailable
                && File.ReadAllText(location) == json, "Failed replace changed primary.");
            Directory.Delete(backup);
            Require(roster.ApplyLogUpgrade(saved.Revision) == RosterResult.Applied, "Could not retry failed persistence.");
            var newer = roster.Read();
            string valid = File.ReadAllText(location);
            string adultId = newer.Dragons[0].Id.ToString();
            int start = valid.IndexOf("[{", StringComparison.Ordinal) + 1;
            int end = valid.IndexOf("}]", start, StringComparison.Ordinal) + 1;
            Require(start > 0 && end > start, "Fixture has no serialized roster.");
            string duplicated = valid.Insert(end, "," + valid.Substring(start, end - start));
            foreach (string invalid in new[] { "{broken", duplicated, valid.Replace("\"Version\":" + RosterSave.CurrentVersion, "\"Version\":99"),
                valid.Replace("\"ChampionId\":null", "\"ChampionId\":\"" + Guid.NewGuid() + "\""),
                valid.Replace("\"Id\":\"" + adultId + "\"", "\"Id\":\"" + Guid.Empty + "\"") })
            {
                Require(invalid != valid, "Corruption test could not modify fixture.");
                File.WriteAllText(location, invalid);
                Require(roster.ApplyLogUpgrade(newer.Revision) == RosterResult.SaveUnavailable
                    && File.ReadAllText(location) == invalid, "Invalid primary was overwritten.");
                Require(store.ReadRecoverySnapshot().Revision == saved.Revision, "Backup did not retain prior revision.");
            }
            File.Delete(location);
            Require(roster.ApplyLogUpgrade(0) == RosterResult.SaveUnavailable && !File.Exists(location),
                "Missing primary with surviving backup reset profile.");
        }

        static RosterResult Grant(DragonRoster roster, DragonStage stage, DragonLocation location = DragonLocation.Island) =>
            roster.Grant(roster.Read().Revision, "fire-dragon", "fire", stage, stage == DragonStage.Adult ? 30 : 1,
                "Rồng Lửa", location, stage == DragonStage.Adult);

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
