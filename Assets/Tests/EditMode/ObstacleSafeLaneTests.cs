using System.Collections.Generic;
using System.Linq;
using MagicVillageDash.Obstacles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class ObstacleSafeLaneTests
    {
        private const int Lanes = 3;
        private readonly List<GameObject> _created = new();
        private Random.State _random;

        [SetUp]
        public void SetUp() => _random = Random.state;

        [TearDown]
        public void TearDown()
        {
            Random.state = _random;
            foreach (var o in _created) if (o) Object.DestroyImmediate(o);
            _created.Clear();
        }

        [Test]
        public void EveryChunk_KeepsALaneWithoutObstacles([Values(1, 2, 5)] int lines, [Values(0.455f, 1f)] float chance)
        {
            var generator = NewGenerator(lines, chance);

            for (int seed = 0; seed < 200; seed++)
            {
                Random.InitState(seed);
                var chunk = Track(new GameObject("chunk"));
                var blocked = generator.FillRange(chunk.transform, 40f, 0f, 40f);

                var occupied = chunk.GetComponentsInChildren<ObstacleHazard>()
                    .Select(h => Mathf.RoundToInt(h.transform.position.x / 2.2f) + 1).Distinct().ToList();

                Assert.Less(occupied.Count, Lanes, $"No free lane with seed {seed}.");
                CollectionAssert.AreEquivalent(occupied, blocked.Keys, $"Coins would use a blocked lane with seed {seed}.");

                foreach (var h in chunk.GetComponentsInChildren<ObstacleHazard>()) h.Source.Recycle(h);
            }
        }

        private ObstacleRailGenerator NewGenerator(int lines, float chance)
        {
            var generator = Track(new GameObject("generator")).AddComponent<ObstacleRailGenerator>();
            var so = new SerializedObject(generator);
            so.FindProperty("laneCount").intValue = Lanes;
            so.FindProperty("laneWidth").floatValue = 2.2f;
            so.FindProperty("obstacleChancePerLane").floatValue = chance;
            so.FindProperty("obstacleLinePerChunk").intValue = lines;
            var factories = so.FindProperty("obstacleFactories");
            factories.arraySize = 2;
            for (int i = 0; i < 2; i++) factories.GetArrayElementAtIndex(i).objectReferenceValue = NewFactory("factory" + i);
            so.ApplyModifiedPropertiesWithoutUndo();
            return generator;
        }

        private ObstacleFactory NewFactory(string name)
        {
            var prefab = Track(new GameObject(name + "Prefab", typeof(BoxCollider), typeof(ObstacleHazard)));
            var factory = Track(new GameObject(name)).AddComponent<ObstacleFactory>();
            factory.prefab = prefab.GetComponent<ObstacleHazard>();
            return factory;
        }

        private GameObject Track(GameObject go) { _created.Add(go); return go; }
    }
}
