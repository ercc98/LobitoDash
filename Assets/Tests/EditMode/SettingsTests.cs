using System.Linq;
using System.Reflection;
using ErccDev.Foundation.Core.Haptics;
using MagicVillageDash.Data;
using MagicVillageDash.Settings;
using MagicVillageDash.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MagicVillageDash.Tests
{
    public sealed class SettingsTests
    {
        private bool _haptics;
        private float _volume, _lodBias;
        private int _level, _antiAliasing, _vSync, _mipmapLimit;
        private ShadowQuality _shadows;
        private GameObject _host;
        private SettingsData _data;

        [SetUp]
        public void SetUp()
        {
            _haptics      = HapticsService.Enabled;
            _volume       = AudioListener.volume;
            _level        = QualitySettings.GetQualityLevel();
            _lodBias      = QualitySettings.lodBias;
            _shadows      = QualitySettings.shadows;
            _antiAliasing = QualitySettings.antiAliasing;
            _vSync        = QualitySettings.vSyncCount;
            _mipmapLimit  = QualitySettings.globalTextureMipmapLimit;

            _host = new GameObject("Settings");
            _data = ScriptableObject.CreateInstance<SettingsData>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_data);

            HapticsService.Enabled = _haptics;
            AudioListener.volume   = _volume;
            QualitySettings.SetQualityLevel(_level);
            QualitySettings.lodBias                  = _lodBias;
            QualitySettings.shadows                  = _shadows;
            QualitySettings.antiAliasing             = _antiAliasing;
            QualitySettings.vSyncCount               = _vSync;
            QualitySettings.globalTextureMipmapLimit = _mipmapLimit;
        }

        [Test]
        public void Vibration_FollowsTheSettings()
        {
            var applier = _host.AddComponent<SettingsApplier>();
            _data.QualityLevel = _level;

            HapticsService.Enabled = true;
            _data.Vibration = false;
            applier.Apply(_data);
            Assert.IsFalse(HapticsService.Enabled);

            _data.Vibration = true;
            applier.Apply(_data);
            Assert.IsTrue(HapticsService.Enabled);
        }

        [Test]
        public void OpeningSettings_ShowsTheSavedValuesAndChangesNothing()
        {
            _data.MusicVolume = 0.3f;
            _data.Vibration = false;
            _data.QualityLevel = _level;
            string saved = JsonUtility.ToJson(_data);
            HapticsService.Enabled = true;

            var applier = _host.AddComponent<SettingsApplier>();
            var slider = new GameObject("Slider", typeof(RectTransform)).AddComponent<Slider>();
            var toggle = new GameObject("Toggle", typeof(RectTransform)).AddComponent<Toggle>();
            slider.transform.SetParent(_host.transform);
            toggle.transform.SetParent(_host.transform);
            toggle.isOn = true;
            var menu = _host.AddComponent<SettingsMenuUI>();
            var serialized = new SerializedObject(menu);
            serialized.FindProperty("settings").objectReferenceValue = _data;
            serialized.FindProperty("settingsApplierProvider").objectReferenceValue = applier;
            serialized.FindProperty("musicSlider").objectReferenceValue = slider;
            serialized.FindProperty("vibrationToggle").objectReferenceValue = toggle;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Send(menu, "Awake");
            Send(menu, "OnEnable");

            Assert.AreEqual(0.3f, slider.value, 0.001f);
            Assert.IsFalse(toggle.isOn);
            Assert.AreEqual(saved, JsonUtility.ToJson(_data));
            Assert.IsTrue(HapticsService.Enabled, "Opening the menu applied the settings.");
        }

        // The one that survives the scene changes applies the saved settings at boot.
        [TestCase("MainMenuScene")]
        [TestCase("RunnerScene")]
        public void TheScenes_ApplyTheSavedSettingsAtBoot(string scene)
        {
            var preview = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{scene}.unity");
            try
            {
                var applier = preview.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SettingsApplier>(true)).Single();
                Assert.IsNotNull(new SerializedObject(applier).FindProperty("settings").objectReferenceValue);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        // Awake and OnEnable do not run in EditMode.
        private static void Send(MonoBehaviour target, string message)
            => target.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }
}
