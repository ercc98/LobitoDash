using System.Collections.Generic;
using MagicVillageDash.Enemy;
using MagicVillageDash.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class RunnerLogicTests
    {
        private readonly List<GameObject> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o) Object.DestroyImmediate(o);
            _created.Clear();
        }

        [TestCase(5f)]
        [TestCase(50f)]
        public void Hunter_SeesHazardsBeforeItMustReact(float speed)
        {
            const float lead = 0.6f;
            float distance = EnemyAI.ScanDistance(14f, speed, lead);

            Assert.GreaterOrEqual(distance, 14f);
            Assert.Greater(distance / speed, lead);
        }

        [Test]
        public void RecyclingThroughAnotherFactory_ReturnsTheHazardToItsOwnPool()
        {
            var spawner = NewFactory("spawner");
            var other = NewFactory("other");
            var chunk = Track(new GameObject("chunk"));

            var hazard = spawner.Spawn(chunk.transform, Vector3.zero, Quaternion.identity);
            other.Recycle(hazard);

            Assert.AreSame(spawner.transform, hazard.transform.parent);
            Assert.AreNotSame(hazard, other.Spawn(chunk.transform, Vector3.zero, Quaternion.identity));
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
