using System.Collections.Generic;
using System.IO;
using System.Linq;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Services;
using ErccDev.Foundation.Core.Tutorial;
using MagicVillageDash.Data;
using MagicVillageDash.EditorTools;
using MagicVillageDash.Missions;
using MagicVillageDash.Tutorial;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class FoundationMigrationTests
    {
        private const string FileName = "playerdata.json";

        // Foundation 1.1.0 wrote only {"jsonData": [...]}, one entry per object in BuildObjects() order.
        private const string LegacyJson =
            "{\"jsonData\":[" +
            "\"{\\\"tutorialCompleted\\\":true,\\\"languageCode\\\":\\\"en\\\"}\"," +   // playerProfile
            "\"{\\\"bestScore\\\":20062}\"," +                                          // runStats
            "\"{\\\"musicVolume\\\":0.3,\\\"qualityLevel\\\":2}\"," +                   // settings
            "\"{\\\"unlockedIds\\\":[]}\"," +                                           // achievements
            "\"{\\\"discoveredIds\\\":[]}\"," +                                         // collectionProgress
            "\"{\\\"placements\\\":[]}\"" +                                             // denPlacement
            "]}";

        private ISaveService _previousSave;
        private string _tempDir;
        private float _previousTimeScale;
        private readonly List<Object> _created = new();

        [SetUp]
        public void SetUp()
        {
            _previousSave = SaveService.Default;
            _previousTimeScale = Time.timeScale;
            _tempDir = Path.Combine(Path.GetTempPath(), "mvd_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            SaveService.SetDefault(new JsonFileSaveService(_tempDir));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _previousTimeScale;
            SaveService.SetDefault(_previousSave);
            foreach (var o in _created) if (o) Object.DestroyImmediate(o);
            _created.Clear();
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }

        private MissionProgressData missions;   // of the last save set

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _created.Add(o);
            return o;
        }

        private List<ScriptableObject> NewSaveSet(out PlayerProfileData profile, out SettingsData settings)
        {
            profile = Make<PlayerProfileData>();
            settings = Make<SettingsData>();
            missions = Make<MissionProgressData>();
            // Same order as GameDataService.BuildObjects(): saves are index-based.
            return new List<ScriptableObject>
            {
                profile, Make<RunStatsData>(), settings, Make<AchievementData>(),
                Make<CollectionProgressData>(), Make<DenPlacementData>(), missions
            };
        }

        [Test]
        public void LegacyIndexSave_LoadsIntoGameTypes()
        {
            File.WriteAllText(Path.Combine(_tempDir, FileName), LegacyJson);

            var set = NewSaveSet(out var profile, out var settings);
            SaveService.LoadAllSO(set, FileName);

            Assert.IsTrue(profile.TutorialCompleted);
            Assert.AreEqual(0.3f, settings.MusicVolume, 1e-4f);

            // Save + reload keeps both values.
            SaveService.SaveAllSO(set, FileName);
            var reloaded = NewSaveSet(out var profile2, out var settings2);
            SaveService.LoadAllSO(reloaded, FileName);

            Assert.IsTrue(profile2.TutorialCompleted);
            Assert.AreEqual(0.3f, settings2.MusicVolume, 1e-4f);
        }

        // The whole path of an update: the file of 0.1.2 has six objects, saved by key.
        [Test]
        public void SaveFromBeforeTheMissions_KeepsEverythingAndGetsTheFirstThree()
        {
            var old = NewSaveSet(out var profile, out var settings);
            old.RemoveAt(old.Count - 1);
            Name(old);
            profile.TutorialCompleted = true;
            settings.MusicVolume = 0.3f;
            var stats = (RunStatsData)old[1];
            stats.RegisterRun(score: 900, distanceMeters: 120f, coins: 45);
            ((CollectionProgressData)old[4]).Discover("tent");
            ((DenPlacementData)old[5]).PlaceAt("slot", "tent");
            SaveService.SaveAllSO(old, FileName);
            StringAssert.DoesNotContain("MissionProgressData", File.ReadAllText(Path.Combine(_tempDir, FileName)));

            var updated = NewSaveSet(out var profile2, out var settings2);
            Name(updated);
            SaveService.LoadAllSO(updated, FileName);

            Assert.IsTrue(profile2.TutorialCompleted);
            Assert.AreEqual(0.3f, settings2.MusicVolume, 1e-4f);
            Assert.AreEqual(900, ((RunStatsData)updated[1]).bestScore);
            Assert.IsTrue(((CollectionProgressData)updated[4]).IsDiscovered("tent"));
            Assert.AreEqual("tent", ((DenPlacementData)updated[5]).EntryAt("slot"));

            var catalog = AssetDatabase.LoadAssetAtPath<MissionCatalog>("Assets/Settings/Missions/MissionCatalog.asset");
            var board = new MissionBoard(catalog, missions);
            CollectionAssert.AreEqual(new[] { "close_5", "coins_100", "crash_3" }, board.Current.Select(m => m.mission.id));
            Assert.AreEqual(0, missions.completed);
        }

        // Saves match by name and type.
        private static void Name(List<ScriptableObject> set)
        {
            foreach (var o in set) o.name = o.GetType().Name;
        }

        [Test]
        public void DeleteSaveFile_LeavesNoBackupToRestore()
        {
            // Two saves, so the first one becomes the .bak that Foundation restores automatically.
            var set = NewSaveSet(out var profile, out _);
            profile.TutorialCompleted = true;
            SaveService.SaveAllSO(set, FileName);
            SaveService.SaveAllSO(set, FileName);
            Assert.IsTrue(File.Exists(Path.Combine(_tempDir, FileName + ".bak")));

            TestDataResetter.DeleteSaveFile();

            Assert.IsEmpty(Directory.GetFiles(_tempDir));
            SaveService.LoadAllSO(NewSaveSet(out var reloaded, out _), FileName);
            Assert.IsFalse(reloaded.TutorialCompleted);
        }

        [Test]
        public void ExistingDataAssets_ResolveToGameTypes()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SettingsData>("Assets/Data/SettingsData.asset"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<PlayerProfileData>("Assets/Data/PlayerProfileData.asset"));
        }

        // ---------- Tutorial ----------

        private sealed class FlagCondition : TutorialCondition
        {
            public bool Done;
            public override void Initialize(IServiceContext context) { }
            public override bool IsCompleted() => Done;
            public override void Cleanup() { }
        }

        private sealed class TestTutorial : TutorialManager
        {
            public void Boot(List<TutorialStep> s) { steps = s; stepsWaitForNextStep = true; Awake(); }
            public void Tick() => Update();
        }

        [Test]
        public void Tutorial_PausesOnlyWhileStepIsActive()
        {
            var conditions = new[] { Make<FlagCondition>(), Make<FlagCondition>() };
            var stepList = new List<TutorialStep>();
            foreach (var c in conditions)
            {
                var step = Make<TutorialStep>();
                step.condition = c;
                stepList.Add(step);
            }

            var go = new GameObject("tutorial");
            _created.Add(go);
            var tutorial = go.AddComponent<TestTutorial>();
            tutorial.Boot(stepList);

            float scaleAtEnd = -1f;
            tutorial.OnTutorialEnded += () => scaleAtEnd = Time.timeScale;

            Time.timeScale = 1f;
            tutorial.StartTutorial();
            Assert.AreEqual(1f, Time.timeScale, "Waiting between steps must not pause.");

            tutorial.NextStep();
            Assert.AreEqual(0f, Time.timeScale, "An active step pauses.");

            conditions[0].Done = true;
            tutorial.Tick();
            Assert.AreEqual(1f, Time.timeScale, "Completing the step resumes.");

            tutorial.NextStep();
            Assert.AreEqual(0f, Time.timeScale);

            conditions[1].Done = true;
            tutorial.Tick();
            Assert.AreEqual(1f, scaleAtEnd, "OnTutorialEnded must fire with time already running.");
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
