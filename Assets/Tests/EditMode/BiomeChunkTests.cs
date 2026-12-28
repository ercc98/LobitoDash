using System.Collections.Generic;
using System.Linq;
using MagicVillageDash.World;
using MagicVillageDash.World.Biomes;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    /// <summary>Catches chunks that do not fit the track: another length, props on the lanes and lost assets.</summary>
    public sealed class BiomeChunkTests
    {
        private const string Desert = "Assets/Settings/Biome/DesertLowPoly.asset";
        private const string Swamp = "Assets/Settings/Biome/SwampLowPoly.asset";
        private const float LanesEdge = 3.5f, OverTheHead = 3f;

        [Test]
        public void Chunks_AreFortyUnitsLong()
        {
            foreach (var chunk in ChunksOf(InstalledAnd(Desert, Swamp)))
                Assert.AreEqual(40f, chunk.ChunkLength, chunk.name);
        }

        [Test]
        public void Chunks_HaveNoMissingPieces()
        {
            CollectionAssert.IsEmpty(ChunksOf(InstalledAnd(Desert, Swamp)).SelectMany(MissingPieces).Distinct());
        }

        [TestCase(Desert)]
        [TestCase(Swamp)]
        public void SideProps_StayOutOfTheLanes(string biome)
            => EachChunkOf(biome, chunk => CollectionAssert.IsEmpty(
                SidesOf(chunk).SelectMany(side => side.GetComponentsInChildren<Renderer>())
                    .Where(r => !IsGround(r.transform) && OnTheLanes(r.bounds))
                    .Select(r => $"{chunk.name}/{r.name} {r.bounds}")));

        [TestCase(Desert)]
        [TestCase(Swamp)]
        public void Chunks_HaveNoColliderOnTheLanes(string biome)
            => EachChunkOf(biome, chunk => CollectionAssert.IsEmpty(
                chunk.GetComponentsInChildren<Collider>()
                    .Where(c => c.enabled && OnTheLanes(c.bounds))
                    .Select(c => $"{chunk.name}/{c.name} {c.bounds}")));

        // ---------- Helpers ----------

        private static bool OnTheLanes(Bounds b) => b.min.x < LanesEdge && b.max.x > -LanesEdge && b.min.y < OverTheHead;

        private static IEnumerable<Transform> SidesOf(ChunkRoot chunk)
        {
            var sides = new[] { chunk.transform.Find("LeftSide"), chunk.transform.Find("RightSide") };
            CollectionAssert.AllItemsAreNotNull(sides, chunk.name);
            return sides;
        }

        /// <summary>The ground of a chunk is part of its sides: terrain tiles, and planes in the old ones.</summary>
        private static bool IsGround(Transform t)
        {
            while (t.parent.name != "LeftSide" && t.parent.name != "RightSide") t = t.parent;
            return t.name.StartsWith("CPT_Terrain") || t.name.StartsWith("Plane") || t.name == "Left_sidewalk";
        }

        private static IEnumerable<string> MissingPieces(ChunkRoot chunk)
        {
            foreach (var t in chunk.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) yield return $"{chunk.name}/{t.name}: script";
            foreach (var mesh in chunk.GetComponentsInChildren<MeshFilter>(true))
                if (!mesh.sharedMesh) yield return $"{chunk.name}/{mesh.name}: mesh";
            foreach (var renderer in chunk.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.sharedMaterials.Length == 0 || renderer.sharedMaterials.Any(m => !m)) yield return $"{chunk.name}/{renderer.name}: material";
        }

        /// <summary>Bounds are only right on a live object, so each chunk is built in an empty preview scene.</summary>
        private static void EachChunkOf(string biome, System.Action<ChunkRoot> check)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var prefab in ChunksOf(new[] { Biome(biome) }))
                {
                    var chunk = (ChunkRoot)PrefabUtility.InstantiatePrefab(prefab, scene);
                    chunk.gameObject.SetActive(true);
                    Physics.SyncTransforms();
                    check(chunk);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static List<ChunkRoot> ChunksOf(IEnumerable<BiomeDefinition> biomes)
            => biomes.SelectMany(b => b.startFactories.Concat(b.loopFactories)
                    .Concat((b.transitions ?? new BiomeTransitionOption[0]).SelectMany(t => t.connectorFactories ?? new ChunkFactory[0])))
                .Select(f => f.prefab).Distinct().ToList();

        private static IEnumerable<BiomeDefinition> InstalledAnd(params string[] biomes)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/RunnerScene.unity");
            try
            {
                var installer = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ChunkFactoryInstaller>(true)).Single();
                var list = new SerializedObject(installer).FindProperty("biomes");
                return Enumerable.Range(0, list.arraySize)
                    .Select(i => (BiomeDefinition)list.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Concat(biomes.Select(Biome)).Distinct().ToList();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static BiomeDefinition Biome(string path)
        {
            var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(path);
            Assert.IsTrue(biome, path + " does not exist.");
            return biome;
        }
    }
}
