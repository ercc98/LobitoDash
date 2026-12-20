using System.Collections.Generic;
using System.Reflection;
using MagicVillageDash.World;
using MagicVillageDash.World.Biomes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class BiomeDirectorTests
    {
        private readonly List<Object> _created = new();
        private ChunkFactoryInstaller _installer;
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
        public void Biomes_PlayStartLoopsAndAConnectorWithoutObstacles()
        {
            var forest = Biome("forest", 2);
            var town = Biome("town", 2);
            var toTown = Link(forest, town, 1f, "forestToTown");
            var toForest = Link(town, forest, 1f, "townToForest");
            var director = NewDirector(forest, avoidSame: true, forest, town);

            var expected = new (ChunkFactory, bool)[]
            {
                (forest.startFactories[0], true), (forest.loopFactories[0], true), (forest.loopFactories[0], true),
                (toTown.connectorFactories[0], false),
                (town.startFactories[0], true), (town.loopFactories[0], true), (town.loopFactories[0], true),
                (toForest.connectorFactories[0], false),
                (forest.startFactories[0], true),
            };

            for (int i = 0; i < expected.Length; i++)
            {
                var chunk = director.GetNextFactory(out bool obstacles);
                Assert.AreSame(_installer.Resolve(expected[i].Item1), chunk, $"chunk {i}");
                Assert.AreEqual(expected[i].Item2, obstacles, $"obstacles on chunk {i}");
            }
        }

        [Test]
        public void AvoidSameBiome_AlwaysMovesOn()
        {
            var forest = Biome("forest", 1);
            var town = Biome("town", 1);
            Link(forest, forest, 100f, null);
            Link(forest, town, 1f, null);
            Link(town, forest, 1f, null);
            var director = NewDirector(forest, avoidSame: true, forest, town);

            ChunkFactory forestStart = _installer.Resolve(forest.startFactories[0]), forestLoop = _installer.Resolve(forest.loopFactories[0]);
            ChunkFactory previous = null;
            int towns = 0;
            Random.InitState(1);

            for (int i = 0; i < 200; i++)
            {
                var chunk = director.GetNextFactory(out _);
                Assert.IsFalse(chunk == forestStart && previous == forestLoop, $"The forest followed itself at chunk {i}.");
                if (chunk == _installer.Resolve(town.startFactories[0])) towns++;
                previous = chunk;
            }

            Assert.AreEqual(50, towns, "Every forest block should hand over to the town.");
        }

        // ---------- Helpers ----------

        private BiomeDefinition Biome(string id, int blockChunks)
        {
            var biome = Track(ScriptableObject.CreateInstance<BiomeDefinition>());
            biome.name = biome.biomeId = id;
            biome.startFactories = new[] { Factory(id + "Start") };
            biome.loopFactories = new[] { Factory(id + "Loop") };
            biome.minBlockChunks = biome.maxBlockChunks = blockChunks;
            biome.transitions = new BiomeTransitionOption[0];
            return biome;
        }

        private BiomeTransitionOption Link(BiomeDefinition from, BiomeDefinition to, float weight, string connector)
        {
            var link = new BiomeTransitionOption { toBiome = to, weight = weight };
            if (connector != null) link.connectorFactories = new[] { Factory(connector) };
            var list = new List<BiomeTransitionOption>(from.transitions) { link };
            from.transitions = list.ToArray();
            return link;
        }

        private BiomeDirector NewDirector(BiomeDefinition start, bool avoidSame, params BiomeDefinition[] biomes)
        {
            _installer = Track(new GameObject("installer")).AddComponent<ChunkFactoryInstaller>();
            var so = new SerializedObject(_installer);
            var list = so.FindProperty("biomes");
            list.arraySize = biomes.Length;
            for (int i = 0; i < biomes.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = biomes[i];
            so.FindProperty("factoriesRoot").objectReferenceValue = _installer.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            typeof(ChunkFactoryInstaller).GetMethod("Install", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_installer, null);

            var director = Track(new GameObject("director")).AddComponent<BiomeDirector>();
            so = new SerializedObject(director);
            so.FindProperty("startingBiome").objectReferenceValue = start;
            so.FindProperty("installer").objectReferenceValue = _installer;
            so.FindProperty("avoidSameBiome").boolValue = avoidSame;
            so.ApplyModifiedPropertiesWithoutUndo();
            director.ResetRun();
            return director;
        }

        private ChunkFactory Factory(string name) => Track(new GameObject(name)).AddComponent<ChunkFactory>();

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o is Component c ? c.gameObject : o);
            return o;
        }
    }
}
