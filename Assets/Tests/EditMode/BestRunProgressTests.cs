using MagicVillageDash.Achievements;
using MagicVillageDash.Achievements.Conditions;
using MagicVillageDash.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class BestRunProgressTests
    {
        private RunStatsData _stats;

        [SetUp]
        public void SetUp()
        {
            _stats = ScriptableObject.CreateInstance<RunStatsData>();
            _stats.RegisterRun(score: 2500, distanceMeters: 300f, coins: 40);
            _stats.RegisterRun(score: 1, distanceMeters: 1f, coins: 1);   // a bad run changes nothing
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_stats);

        [Test]
        public void Coins()    => Assert.AreEqual(0.4f, Progress<CoinsInRunCondition>("targetCoins", 100), 0.001f);

        [Test]
        public void Distance() => Assert.AreEqual(0.6f, Progress<DistanceReachedCondition>("targetMeters", 500), 0.001f);

        [Test]
        public void Score()    => Assert.AreEqual(0.25f, Progress<ScoreReachedCondition>("targetScore", 10000), 0.001f);

        [Test]
        public void ItNeverPassesTheEnd() => Assert.AreEqual(1f, Progress<CoinsInRunCondition>("targetCoins", 10));

        private float Progress<T>(string field, int target) where T : ScriptableObject, IBestRunProgress
        {
            var condition = ScriptableObject.CreateInstance<T>();
            var serialized = new SerializedObject(condition);
            var property = serialized.FindProperty(field);
            if (property.propertyType == SerializedPropertyType.Float) property.floatValue = target;
            else property.intValue = target;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            float progress = condition.BestProgress01(_stats);
            Object.DestroyImmediate(condition);
            return progress;
        }
    }
}
