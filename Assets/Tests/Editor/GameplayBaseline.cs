using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn
{
    // Uses the existing predefined Unity assemblies so baseline QA adds no package
    // dependency or new runtime assembly boundary.
    public static class GameplayBaseline
    {
        const string SaveKey = "DragonIsland.Reborn.Construction.v1";

        [MenuItem("Dragon Island/Baseline/Run isolated checks")]
        public static void Run()
        {
            Check("BUILD", CheckBuildings);
            Check("BREED", CheckBreeding);
            Check("INCUBATE", CheckIncubation);
            Check("SAVE", CheckSavePayload);
            Debug.Log("GDB-002 PASS 4/4");
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Dragon Island/Baseline/Export construction test save")]
        public static void ExportConstructionSave()
        {
            if (!PlayerPrefs.HasKey(SaveKey))
            {
                Debug.LogWarning("GDB-002: No construction save to export.");
                return;
            }

            var path = EditorUtility.SaveFilePanel("Export test-profile save", "", "construction-v1", "json");
            if (!string.IsNullOrEmpty(path))
                File.WriteAllText(path, PlayerPrefs.GetString(SaveKey));
        }

        static void Check(string name, Action test)
        {
            try
            {
                test();
                Debug.Log($"GDB-002 {name} PASS");
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"GDB-002 {name} FAIL", error);
            }
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static void CheckBuildings()
        {
            IslandSceneMenu.CheckEconomy();
            Require(BuildingEconomy.MaxLevel == 30, "Building cap differs from GDB.");
            Require(new IslandConstruction.SaveData().plots.Length == 4, "Expected four construction slots.");
            Require(string.Join(",", BuildingEconomy.BuildPrices) == "1000,10000,10000,20000",
                "Construction prices differ from GDB.");

            var partial = BuildingEconomy.Accrue(0, 1, 0, 1000, 1059);
            var fullCycle = BuildingEconomy.Accrue(0, 1, partial.amount, partial.since, 1060);
            var repeated = BuildingEconomy.Accrue(0, 1, fullCycle.amount, fullCycle.since, 1060);
            Require(partial.amount == 0 && fullCycle.amount == BuildingEconomy.Output(0, 1)
                && repeated == fullCycle, "Production boundary or duplicate accrual changed.");
        }

        static BreedingReview CreatePair()
        {
            var review = new BreedingReview();
            Require(review.SelectParent(0), "Could not select first sample parent.");
            Require(!review.SelectParent(0), "Selected the same parent twice.");
            Require(review.SelectParent(1), "Could not select second sample parent.");
            return review;
        }

        static void CheckBreeding()
        {
            var review = CreatePair();
            Require(review.TryStart(0) && !review.TryStart(0), "Duplicate cast was accepted.");
            review.Advance(0);
            Require(review.Baby == null, "Cast finished before its duration.");
            review.CancelCast();
            review.Advance(60);
            Require(!review.Casting && review.Baby == null, "Canceled cast produced a Baby.");

            Require(review.TryStart(60), "Could not retry canceled cast.");
            review.Advance(120);
            Require(review.Baby != null && !review.Baby.IsAdult && review.Baby.Stars == 1,
                "Expected one Baby from sample parents.");
            Require(!review.TryStart(120), "Another cast started with a pending result.");

            review.RefillReviewMaterials();
            var crystals = review.Crystals;
            Require(review.TryBless() && !review.TryBless() && review.Baby.Stars == 2
                && crystals - review.Crystals == BreedingReview.BlessingCost,
                "Duplicate blessing, wrong resource debit or wrong stars.");
            Require(review.SellBaby() == 0 && review.Baby != null, "Sold without confirmation page.");
            review.Show(BreedingReview.Page.Sale);
            var price = review.SalePrice;
            Require(price > 0 && review.SellBaby() == price && review.SellBaby() == 0,
                "Confirmed sale failed or could be repeated.");
        }

        static void CheckIncubation()
        {
            var review = new BreedingReview();
            var baby = review.Bag[0];
            Require(review.AssignToPod(baby) && !review.AssignToPod(baby), "Pod reservation changed.");
            var candy = review.BonBon;
            var kobe = review.Kobe;
            Require(review.TryIncubate(100) && !review.TryIncubate(100)
                && review.BonBon == candy - review.BonBonCost && review.Kobe == kobe - BreedingReview.KobeCost,
                "Incubation failed or charged twice.");
            Require(!review.TryCollect(0, 100) && review.Status(0, 100) == BreedingReview.PodState.Incubating,
                "Collected before ready.");
            var finish = 100 + review.Remaining(0, 100);
            Require(review.Status(0, finish) == BreedingReview.PodState.Ready, "Slot was not ready at its deadline.");
            Require(review.TryCollect(0, finish) && !review.TryCollect(0, finish)
                && baby.IsAdult && baby.Stars == 2 && review.Bag[0] == baby,
                "Incubation stopped preserving the same dragon or granted maturation twice.");
            Require(!review.AssignToPod(baby), "Adult was accepted for incubation.");
        }

        static void CheckSavePayload()
        {
            var save = new IslandConstruction.SaveData { gold = 42001, diamonds = 17, xp = 23, amber = 31, quartz = 37 };
            save.plots[0] = new IslandConstruction.Plot { kind = 0, level = 3, stored = 174, since = 1700000000 };
            var json = JsonUtility.ToJson(save);
            var loaded = JsonUtility.FromJson<IslandConstruction.SaveData>(json);
            var plot = loaded.plots[0];
            Require(IsValid(loaded) && loaded.gold == 42001 && loaded.diamonds == 17 && loaded.xp == 23
                && loaded.amber == 31 && loaded.quartz == 37 && plot.kind == 0 && plot.level == 3
                && plot.stored == 174 && plot.since == 1700000000 && loaded.plots[3].kind == -1,
                "Construction JSON round-trip changed the payload.");

            loaded.plots[1] = new IslandConstruction.Plot { kind = 0, level = 1 };
            Require(IsValid(loaded), "Two buildings of the same type should be valid.");
            loaded.plots[2] = new IslandConstruction.Plot { kind = 0, level = 1 };
            Require(!IsValid(loaded), "Third building of the same type passed validation.");
            loaded.plots[2].kind = 1;
            loaded.plots[2].level = 31;
            Require(!IsValid(loaded), "Over-level building passed validation.");
            loaded.plots[2].level = 30;
            loaded.gold = -1;
            Require(!IsValid(loaded) && !IsValid(null), "Invalid save passed validation.");
            Debug.Log($"GDB-002 synthetic construction fixture: {json}");
        }

        static bool IsValid(IslandConstruction.SaveData save)
        {
            var validate = typeof(IslandConstruction).GetMethod("IsValid", BindingFlags.NonPublic | BindingFlags.Static);
            Require(validate != null, "Construction save validator moved. Update the baseline probe.");
            return (bool)validate.Invoke(null, new object[] { save });
        }
    }
}
