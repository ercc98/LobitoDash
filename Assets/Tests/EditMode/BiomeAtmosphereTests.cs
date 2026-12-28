using MagicVillageDash.World.Biomes;
using NUnit.Framework;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    /// <summary>The atmosphere of a biome and the blend between two of them.</summary>
    public sealed class BiomeAtmosphereTests
    {
        [Test]
        public void NewBiome_HasTheForestAtmosphere()
        {
            var biome = ScriptableObject.CreateInstance<BiomeDefinition>();
            Assert.AreEqual(BiomeAtmosphere.Default, biome.atmosphere);
            Object.DestroyImmediate(biome);
        }

        [Test]
        public void Blend_LandsExactlyOnTheTarget()
        {
            var target = BiomeAtmosphere.Default;
            target.fogDensity = .01f;
            target.fogColor = Color.red;
            target.mountainColor = Color.black;
            var blend = new AtmosphereBlend(BiomeAtmosphere.Default);

            blend.Begin(target, 3f);
            blend.Step(1.5f);
            Assert.IsTrue(blend.IsBlending);
            Assert.AreEqual(.0065f, blend.Current.fogDensity, 1e-5f);
            Assert.AreEqual(.5f, blend.Current.mountainColor.g, 1e-5f);

            blend.Step(5f);
            Assert.IsFalse(blend.IsBlending);
            Assert.AreEqual(target, blend.Current);
        }

        [Test]
        public void ChangingTargetMidway_DoesNotJump()
        {
            var foggy = BiomeAtmosphere.Default;
            foggy.fogDensity = .01f;
            var blend = new AtmosphereBlend(BiomeAtmosphere.Default);
            blend.Begin(foggy, 3f);
            blend.Step(1.5f);

            var before = blend.Current;
            blend.Begin(BiomeAtmosphere.Default, 3f);

            Assert.AreEqual(before, blend.Current);
        }

        [Test]
        public void ZeroSeconds_AppliesAtOnce()
        {
            var bright = BiomeAtmosphere.Default;
            bright.sunIntensity = 2f;
            var blend = new AtmosphereBlend(BiomeAtmosphere.Default);

            blend.Begin(bright, 0f);

            Assert.AreEqual(bright, blend.Current);
            Assert.IsFalse(blend.IsBlending);
        }
    }
}
