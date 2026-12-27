using System.Linq;
using MagicVillageDash.Data;
using MagicVillageDash.Settings;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MagicVillageDash.Tests
{
    public sealed class GraphicsQualityTests
    {
        private static readonly string[] Options = { "Low", "Medium", "High" };

        private int _level;

        [SetUp]
        public void SetUp() => _level = QualitySettings.GetQualityLevel();

        [TearDown]
        public void TearDown() => QualitySettings.SetQualityLevel(_level, true);

        // The saved value is the index of the level, and a build drops the levels its platform excludes.
        [TestCase("Android")]
        [TestCase("iPhone")]
        public void EveryOption_HasItsOwnLevelOnAPhone(string platform)
        {
            var levels = QualitySettings.GetActiveQualityLevelsForPlatform(platform);

            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, levels);
            CollectionAssert.AreEqual(Options, levels.Select(i => QualitySettings.names[i]));
            Assert.AreEqual(3, levels.Select(QualitySettings.GetRenderPipelineAssetAt).Distinct().Count(), "Levels share a pipeline asset.");
        }

        [Test]
        public void EachOption_LooksBetterThanTheOneBelow()
        {
            for (int i = 1; i < Options.Length; i++)
            {
                Assert.Greater(Pipeline(i).renderScale, Pipeline(i - 1).renderScale, Options[i]);
                Assert.Greater(LodBias(i), LodBias(i - 1), Options[i]);
            }

            Assert.IsFalse(Pipeline(0).supportsMainLightShadows);
            Assert.IsTrue(Pipeline(1).supportsMainLightShadows);
            Assert.IsTrue(Pipeline(2).supportsSoftShadows);
            Assert.Greater(Pipeline(2).mainLightShadowmapResolution, Pipeline(1).mainLightShadowmapResolution);
            Assert.Greater(Pipeline(2).msaaSampleCount, Pipeline(1).msaaSampleCount);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void Applying_UsesTheLevelAsItIs(int option)
        {
            GraphicsQualityManager.Apply(option);

            Assert.AreEqual(option, QualitySettings.GetQualityLevel());
            Assert.AreEqual(LodBias(option), QualitySettings.lodBias);
            Assert.AreSame(Pipeline(option), QualitySettings.renderPipeline);
        }

        // Saves hold up to 5, and the level after High is the desktop one.
        [Test]
        public void AnUnknownOption_IsHigh()
        {
            GraphicsQualityManager.Apply(5);

            Assert.AreEqual(2, QualitySettings.GetQualityLevel());
        }

        // A new install takes the values of the data asset.
        [Test]
        public void ANewPlayer_StartsAtMedium()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SettingsData>("Assets/Data/SettingsData.asset");
            Assert.AreEqual(1, asset.QualityLevel);

            var created = ScriptableObject.CreateInstance<SettingsData>();
            Assert.AreEqual(1, created.QualityLevel);
            Object.DestroyImmediate(created);
        }

        [Test]
        public void ASavedGame_KeepsItsLevel()
        {
            var data = ScriptableObject.CreateInstance<SettingsData>();
            JsonUtility.FromJsonOverwrite("{\"musicVolume\":0.3,\"qualityLevel\":2}", data);

            Assert.AreEqual(2, data.QualityLevel);
            Object.DestroyImmediate(data);
        }

        // ---------- Helpers ----------

        private static UniversalRenderPipelineAsset Pipeline(int level)
            => (UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(level);

        private static float LodBias(int level)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            return settings.FindProperty("m_QualitySettings").GetArrayElementAtIndex(level).FindPropertyRelative("lodBias").floatValue;
        }
    }
}
