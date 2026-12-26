using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.UGUI;
using NUnit.Framework;
using TMPro;
using UnityEditor.Localization;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class UiThemeTests
    {
        private UiTheme _theme;

        [SetUp]
        public void SetUp()
        {
            _theme = Resources.Load<UiTheme>("UiTheme");
            Assert.IsTrue(_theme, "No Resources/UiTheme.");
        }

        [Test]
        public void ProjectTheme_IsToyWithTheGameFonts()
        {
            Assert.AreEqual("UiStyle", _theme.style.name);
            Assert.AreEqual("LilitaOne-Regular SDF", _theme.displayFont.name);
            Assert.AreEqual("Nunito-Bold SDF", _theme.bodyFont.name);
            Assert.IsTrue(_theme.curtain);
        }

        // The faces are bold and the kit asks for bold: faked on top, the letters touch.
        [Test]
        public void Fonts_HaveNoFakeBold()
        {
            foreach (var font in Fonts)
            {
                Assert.AreEqual(0f, font.boldStyle, font.name);
                Assert.AreEqual(0f, font.boldSpacing, font.name);
                Assert.AreEqual(0f, font.material.GetFloat("_WeightBold"), font.name);
            }
        }

        [Test]
        public void ProjectTheme_VibratesOnTap()
        {
            var expected = new Dictionary<UiCue, HapticPreset>
            {
                { UiCue.Tap, HapticPreset.Light }, { UiCue.Back, HapticPreset.Light }, { UiCue.Locked, HapticPreset.Error },
                { UiCue.Place, HapticPreset.Medium }, { UiCue.Win, HapticPreset.Success },
            };

            CollectionAssert.AreEquivalent(expected, _theme.cues.Where(c => c.vibrate).ToDictionary(c => c.cue, c => c.haptic));
        }

        // The switch of the settings silences the buttons of the kit too.
        [Test]
        public void VibrationOff_SilencesTheCues()
        {
            var previous = HapticsService.Default;
            bool enabled = HapticsService.Enabled;
            var fake = new CountingHaptics();
            HapticsService.SetDefault(fake);
            try
            {
                HapticsService.Enabled = false;
                UiFeedback.Play(_theme, UiCue.Tap);
                Assert.AreEqual(0, fake.Count);

                HapticsService.Enabled = true;
                UiFeedback.Play(_theme, UiCue.Tap);
                Assert.AreEqual(1, fake.Count);
            }
            finally
            {
                HapticsService.Enabled = enabled;
                HapticsService.SetDefault(previous);
            }
        }

        private sealed class CountingHaptics : IHapticsService
        {
            public int Count;
            public void Vibrate() => Count++;
        }

        [Test]
        public void Fonts_HaveEveryLetterOfEveryLanguage()
        {
            var missing = new List<string>();
            foreach (var table in LocalizationEditorSettings.GetStringTableCollections().SelectMany(c => c.StringTables))
            {
                var letters = table.Values.Where(e => e?.LocalizedValue != null).SelectMany(e => e.LocalizedValue)
                    .Where(c => !char.IsWhiteSpace(c) && !char.IsControl(c)).Distinct().ToList();

                foreach (var font in Fonts)
                {
                    var absent = letters.Where(c => !font.characterLookupTable.ContainsKey(c)).ToArray();
                    if (absent.Length > 0) missing.Add($"{font.name} [{table.LocaleIdentifier.Code}]: {new string(absent)}");
                }
            }

            CollectionAssert.IsEmpty(missing);
        }

        private TMP_FontAsset[] Fonts => new[] { _theme.displayFont, _theme.bodyFont };
    }
}
