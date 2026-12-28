using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Collection;
using MagicVillageDash.Achievements;
using MagicVillageDash.Collectibles;
using MagicVillageDash.Collections;
using MagicVillageDash.Localization;
using MagicVillageDash.Missions;
using MagicVillageDash.World.Biomes;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MagicVillageDash.Tests
{
    /// <summary>Catches content that is wired wrong: copied achievements, unobtainable structures, stray lanes and biomes.</summary>
    public sealed class ContentValidationTests
    {
        private Scene _runner;

        [OneTimeSetUp]
        public void OpenRunner() => _runner = EditorSceneManager.OpenPreviewScene("Assets/Scenes/RunnerScene.unity");

        [OneTimeTearDown]
        public void CloseRunner() => EditorSceneManager.ClosePreviewScene(_runner);

        [Test]
        public void Achievements_DoNotShareConditionsOrRewards()
        {
            var achievements = Achievements();
            CollectionAssert.AllItemsAreUnique(achievements.Select(a => a.condition), "Two achievements use the same condition.");
            CollectionAssert.AllItemsAreUnique(achievements.SelectMany(a => a.rewards), "Two achievements give the same reward.");
        }

        [Test]
        public void Achievements_AreToldApart()
        {
            var achievements = Achievements();
            CollectionAssert.AllItemsAreUnique(achievements.Select(a => a.title), "Two achievements have the same title.");
            CollectionAssert.AllItemsAreUnique(achievements.Select(a => a.icon), "Two achievements show the same medal.");
        }

        // LocalizationTests checks that every key of the table is translated.
        [Test]
        public void EveryNameAndDescription_IsInTheTranslations()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CollectionCatalog>("Assets/Settings/Collection/CollectionCatalog.asset");
            var keys = LocalizationEditorSettings.GetStringTableCollection(ContentText.Table).SharedData;

            CollectionAssert.IsEmpty(Achievements().SelectMany(a => new[] { a.title, a.description })
                .Concat(References<CollectionEntryDefinition>(catalog, "entries").SelectMany(e => new[] { e.title, e.description }))
                .Where(text => !keys.Contains(text)));
        }

        [Test]
        public void EveryMission_IsInTheTranslations()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MissionCatalog>("Assets/Settings/Missions/MissionCatalog.asset");
            var keys = LocalizationEditorSettings.GetStringTableCollection(ContentText.Table).SharedData;

            CollectionAssert.IsEmpty(catalog.Missions.Select(m => m.text).Append("Mission complete!").Where(text => !keys.Contains(text)));
        }

        [TestCase("New Best Score!")]
        [TestCase("New Best Distance!")]
        [TestCase("New Coin Record!")]
        public void EveryRecordToast_IsInTheTranslations(string text)
            => Assert.IsTrue(LocalizationEditorSettings.GetStringTableCollection(ContentText.Table).SharedData.Contains(text));

        [Test]
        public void AchievementCatalog_MatchesTheManager()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AchievementCatalog>("Assets/Settings/Achievements/AchievementCatalog.asset");
            CollectionAssert.AreEquivalent(Achievements(), References<AchievementDefinition>(catalog, "achievements"));
        }

        [Test]
        public void EveryCollectionEntry_CanBeObtained()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CollectionCatalog>("Assets/Settings/Collection/CollectionCatalog.asset");

            var obtainable = Achievements().SelectMany(a => a.rewards)
                .Select(r => new SerializedObject(r).FindProperty("entryId")?.stringValue)
                .Concat(References<CollectionEntryDefinition>(InRunner<RelicRailFiller>().Single(), "catalog").Select(e => e.entryId))
                .ToHashSet();

            CollectionAssert.IsEmpty(References<CollectionEntryDefinition>(catalog, "entries")
                .Select(e => e.entryId).Where(id => !obtainable.Contains(id)));
        }

        [Test]
        public void RunnerScene_HasAnActiveCollection()
            => Assert.IsTrue(InRunner<CollectionManager>().Single().gameObject.activeInHierarchy, "Relics do not spawn without it.");

        [Test]
        public void RunnerScene_UsesOneLaneWidth()
        {
            var widths = InRunner<MonoBehaviour>()
                .Where(c => c)
                .Select(c => (c.name, width: new SerializedObject(c).FindProperty("laneWidth")))
                .Where(x => x.width is { propertyType: SerializedPropertyType.Float })
                .Select(x => (x.name, x.width.floatValue))
                .ToList();

            Assert.IsNotEmpty(widths);
            Assert.AreEqual(1, widths.Select(w => w.floatValue).Distinct().Count(), string.Join(", ", widths));
        }

        [Test]
        public void InstalledBiomes_AreTheReachableOnes()
        {
            var start = References<BiomeDefinition>(InRunner<BiomeDirector>().Single(), "startingBiome").Single();
            var reachable = new HashSet<BiomeDefinition> { start };
            var pending = new Queue<BiomeDefinition>(reachable);
            while (pending.Count > 0)
                foreach (var t in pending.Dequeue().transitions)
                    if (t.toBiome && reachable.Add(t.toBiome)) pending.Enqueue(t.toBiome);

            CollectionAssert.AreEquivalent(reachable, References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes"));
        }

        // ---------- Helpers ----------

        private static List<AchievementDefinition> Achievements()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AchievementManager.prefab");
            return References<AchievementDefinition>(prefab.GetComponent<AchievementManager>(), "achievements");
        }

        private IEnumerable<T> InRunner<T>() where T : Component
            => _runner.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));

        /// <summary>Reads a serialized reference, or a list of them, whatever its access level.</summary>
        private static List<T> References<T>(Object owner, string field) where T : Object
        {
            var p = new SerializedObject(owner).FindProperty(field);
            if (!p.isArray) return new List<T> { (T)p.objectReferenceValue };
            return Enumerable.Range(0, p.arraySize).Select(i => (T)p.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
        }
    }
}
