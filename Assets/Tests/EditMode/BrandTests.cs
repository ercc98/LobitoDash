using System.Linq;
using ErccDev.Foundation.UI.UGUI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class BrandTests
    {
        // The menu and the start screen show it through ThemedArt.
        [Test]
        public void TheTheme_HasTheGameTitle()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/UI/Resources/UiTheme.asset");

            Assert.IsTrue(theme.art.TryGet(UiArtKeys.Logo, out var logo));
            Assert.AreEqual("lobito_title", logo.sprite.name);
            Assert.IsFalse(logo.tint, "The title has colours of its own.");
        }

        // Without its two layers, Android shrinks the default icon inside a white circle.
        [Test]
        public void TheAppIcon_CoversAndroidAndTheRest()
        {
            var icon = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).Single();
            Assert.AreEqual("lobito_icon_1024", icon.name);

            var adaptive = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android)
                .SelectMany(kind => PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind))
                .Where(i => i.minLayerCount == 2).ToArray();

            Assert.IsNotEmpty(adaptive);
            foreach (var size in adaptive)
                CollectionAssert.AreEqual(new[] { "lobito_adaptive_background_432", "lobito_adaptive_foreground_432" },
                    size.GetTextures().Select(t => t ? t.name : null), $"{size.width}");
        }
    }
}
