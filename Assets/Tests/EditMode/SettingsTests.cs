using System;
using System.Linq;
using System.Reflection;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Data;
using MagicVillageDash.Settings;
using MagicVillageDash.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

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

        [TestCase("MainMenuScene")]
        [TestCase("RunnerScene")]
        public void BothScenes_UseTheSharedSettings(string scene) => InScene(scene, roots =>
        {
            var screen = OpenedBySettings(roots);
            Assert.AreEqual("Assets/UI/Prefabs/SettingsScreen.prefab", PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(screen.gameObject));

            var menu = new SerializedObject(screen.GetComponent<SettingsMenuUI>());
            Assert.IsNotNull(Value(menu, "settings"));
            Assert.IsInstanceOf<ISettingsApplier>(Value(menu, "settingsApplierProvider"));
            foreach (var slider in new[] { "musicSlider", "ambientSlider", "voiceSlider", "sfxSlider", "uiSlider" })
                Assert.IsNotNull(Value(menu, slider), slider);
            Assert.IsInstanceOf<UiSwitch>(Value(menu, "vibrationToggle"));
            Assert.AreEqual(3, ((TMP_Dropdown)Value(menu, "qualityDropdown")).options.Count, "The saved value is the index.");

            // The ads consent can only be changed from the menu.
            Assert.AreEqual(scene == "MainMenuScene", screen.GetComponent<PrivacyOptionsButton>().enabled);
        });

        // They save to PlayerPrefs, a second place that would disagree with SettingsData.
        [TestCase("MainMenuScene")]
        [TestCase("RunnerScene")]
        public void Settings_NeverUseThePlayerPrefsRows(string scene) => InScene(scene, roots =>
        {
            CollectionAssert.IsEmpty(roots.SelectMany(r => r.GetComponentsInChildren<AudioSettingRow>(true)));
            CollectionAssert.IsEmpty(roots.SelectMany(r => r.GetComponentsInChildren<DeviceSettingRow>(true)));
        });

        // The one that survives the scene changes applies the saved settings at boot.
        [TestCase("MainMenuScene")]
        [TestCase("RunnerScene")]
        public void TheScenes_ApplyTheSavedSettingsAtBoot(string scene) => InScene(scene, roots =>
        {
            var applier = roots.SelectMany(r => r.GetComponentsInChildren<SettingsApplier>(true)).Single();
            Assert.IsNotNull(Value(new SerializedObject(applier), "settings"));
        });

        // ---------- Helpers ----------

        private static void InScene(string scene, Action<GameObject[]> check)
        {
            var preview = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{scene}.unity");
            try { check(preview.GetRootGameObjects()); }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        // The menu pushes it with its Settings button, the run from the pause.
        private static UiScreen OpenedBySettings(GameObject[] roots)
        {
            var pause = roots.SelectMany(r => r.GetComponentsInChildren<PauseMenuUI>(true)).SingleOrDefault();
            if (pause) return (UiScreen)Value(new SerializedObject(pause), "settings");

            var button = roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)).Single(b => b.name == "Settings");
            return (UiScreen)new SerializedObject(button).FindProperty("m_OnClick.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_ObjectArgument").objectReferenceValue;
        }

        private static Object Value(SerializedObject target, string field) => target.FindProperty(field).objectReferenceValue;

        // Awake and OnEnable do not run in EditMode.
        private static void Send(MonoBehaviour target, string message)
            => target.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }
}
