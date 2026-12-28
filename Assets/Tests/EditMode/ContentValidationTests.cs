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

        [Test]
        public void InstalledBiomes_HaveTheirOwnIdAndAtmosphere()
        {
            var biomes = References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes");
            CollectionAssert.AllItemsAreUnique(biomes.Select(b => b.biomeId), "Two biomes have the same id.");
            CollectionAssert.AllItemsAreUnique(biomes.Select(b => b.atmosphere), "Two biomes look the same.");
        }

        [Test]
        public void StartingBiome_KeepsTheLookOfTheScene()
        {
            var start = References<BiomeDefinition>(InRunner<BiomeDirector>().Single(), "startingBiome").Single();
            Assert.AreEqual(BiomeAtmosphere.Default, start.atmosphere);

            var saved = LookOfTheRunner();
            Same(saved.fogColor, start.atmosphere.fogColor, "fog color");
            Assert.AreEqual(saved.fogDensity, start.atmosphere.fogDensity, 1e-5f, "fog density");
            Same(saved.ambientColor, start.atmosphere.ambientColor, "ambient");
            Same(saved.sunColor, start.atmosphere.sunColor, "sun color");
            Assert.AreEqual(saved.sunIntensity, start.atmosphere.sunIntensity, .001f, "sun intensity");
            Same(saved.skyTint, start.atmosphere.skyTint, "sky tint");
            Assert.AreEqual(saved.skyExposure, start.atmosphere.skyExposure, .001f, "sky exposure");
            Same(saved.mountainColor, start.atmosphere.mountainColor, "mountains");
        }

        [Test]
        public void InstalledBiomes_ShowTheMountains()
        {
            foreach (var biome in References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes"))
            {
                Assert.AreEqual(1f, biome.atmosphere.mountainColor.a, biome.name);
                Assert.Greater(biome.atmosphere.mountainColor.maxColorComponent, .1f, biome.name);
            }
        }

        [Test]
        public void Desert_IsInstalled()
            => CollectionAssert.Contains(References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes").Select(b => b.biomeId), "Desert");

        [Test]
        public void SnowAndDesert_AreNeverNeighbors()
        {
            var biomes = References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes").ToDictionary(b => b.biomeId);
            CollectionAssert.IsSubsetOf(new[] { "IceForest", "Desert" }, biomes.Keys);
            CollectionAssert.DoesNotContain(biomes["IceForest"].transitions.Select(t => t.toBiome), biomes["Desert"]);
            CollectionAssert.DoesNotContain(biomes["Desert"].transitions.Select(t => t.toBiome), biomes["IceForest"]);
        }

        [Test]
        public void Swamp_IsInstalled()
            => CollectionAssert.Contains(References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes").Select(b => b.biomeId), "Swamp");

        [Test]
        public void Swamp_OnlyTouchesForestAndRiver()
        {
            var biomes = References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes");
            var fromSwamp = biomes.Where(b => b.biomeId == "Swamp").SelectMany(b => b.transitions).Select(t => t.toBiome.biomeId);
            var toSwamp = biomes.Where(b => b.transitions.Any(t => t.toBiome && t.toBiome.biomeId == "Swamp")).Select(b => b.biomeId);

            CollectionAssert.AreEquivalent(new[] { "Forest", "River" }, fromSwamp);
            CollectionAssert.AreEquivalent(new[] { "Forest", "River" }, toSwamp);
        }

        [Test]
        public void EveryInstalledBiome_HasItsParticles()
        {
            var ambiences = References<BiomeAmbience>(InRunner<BiomeAmbienceController>().Single(), "ambiences");
            foreach (var biome in References<BiomeDefinition>(InRunner<ChunkFactoryInstaller>().Single(), "biomes"))
                Assert.AreEqual(1, ambiences.Count(a => a.Handles(biome)), biome.name);
        }

        // ---------- Helpers ----------

        /// <summary>RenderSettings only reads the active scene, and a preview scene cannot be active.</summary>
        private static BiomeAtmosphere LookOfTheRunner()
        {
            const string path = "Assets/Scenes/RunnerScene.unity";
            var active = SceneManager.GetActiveScene();
            var runner = SceneManager.GetSceneByPath(path);
            bool wasOpen = runner.isLoaded;
            if (!wasOpen) runner = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(runner);
                var mountains = runner.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true))
                    .Single(s => s.name == "MountainsBackground");
                return new BiomeAtmosphere
                {
                    fogColor = RenderSettings.fogColor,
                    fogDensity = RenderSettings.fogDensity,
                    ambientColor = RenderSettings.ambientLight,
                    sunColor = RenderSettings.sun.color,
                    sunIntensity = RenderSettings.sun.intensity,
                    skyTint = RenderSettings.skybox.GetColor("_Tint"),
                    skyExposure = RenderSettings.skybox.GetFloat("_Exposure"),
                    mountainColor = mountains.color * mountains.sharedMaterial.GetColor("_Color"),
                };
            }
            finally
            {
                SceneManager.SetActiveScene(active);
                if (!wasOpen) EditorSceneManager.CloseScene(runner, true);
            }
        }

        private static void Same(Color expected, Color actual, string what)
        {
            for (int i = 0; i < 4; i++) Assert.AreEqual(expected[i], actual[i], .001f, what);
        }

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
