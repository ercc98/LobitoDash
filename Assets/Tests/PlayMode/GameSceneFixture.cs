#if UNITY_EDITOR   // reads the data assets through AssetDatabase
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.AdMobScripts;
using MagicVillageDash.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MagicVillageDash.Tests
{
    /// <summary>Plays a real scene. Saves go to a temp folder, the data assets are restored and ads stay off.</summary>
    public abstract class GameSceneFixture
    {
        private sealed class NoConsent : IAdConsent
        {
            public bool CanRequestAds => false;
            public bool PrivacyOptionsRequired => false;
            public void Gather(Action onDone) => onDone?.Invoke();
            public void ShowPrivacyOptions() { }
        }

        private readonly Dictionary<ScriptableObject, string> _snapshots = new();
        private ISaveService _previousSave;
        private string _tempDir;

        protected abstract string FirstScene { get; }

        protected RunStatsData Stats => Asset<RunStatsData>();

        protected T Asset<T>() where T : ScriptableObject => _snapshots.Keys.OfType<T>().Single();

        [UnitySetUp]
        public IEnumerator OpenFirstScene()
        {
            _previousSave = SaveService.Default;
            _tempDir = Path.Combine(Path.GetTempPath(), "mvd_play_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            SaveService.SetDefault(new JsonFileSaveService(_tempDir));

            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Data" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                _snapshots[data] = JsonUtility.ToJson(data);
            }

            Asset<PlayerProfileData>().TutorialCompleted = true;
            Asset<CollectionProgressData>().Clear();
            Asset<MissionProgressData>().ResetAll();
            Asset<DenPlacementData>().ResetAll();
            Stats.ResetAll();

            SceneManager.sceneLoaded += DenyAds;
            yield return Load(FirstScene);
        }

        [UnityTearDown]
        public IEnumerator CloseAndRestore()
        {
            SceneManager.sceneLoaded -= DenyAds;

            // The scene and the data service save when they close: let them do it before the real save is back.
            var empty = SceneManager.CreateScene("Empty" + Guid.NewGuid().ToString("N"));
            var played = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(played);
            if (GameDataService._instance) Object.DestroyImmediate(GameDataService._instance.gameObject);
            if (Interstitial.Instance) Object.DestroyImmediate(Interstitial.Instance.gameObject);
            if (SceneLoader.Instance) Object.DestroyImmediate(SceneLoader.Instance.gameObject);   // its curtain may still be opening

            foreach (var (data, json) in _snapshots) JsonUtility.FromJsonOverwrite(json, data);
            Asset<CollectionProgressData>().Invalidate();
            Asset<DenPlacementData>().Invalidate();
            _snapshots.Clear();
            Time.timeScale = 1f;

            SaveService.SetDefault(_previousSave);
            Directory.Delete(_tempDir, true);
        }

        protected static IEnumerator Load(string scene)
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
        }

        protected static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; !condition() && Time.realtimeSinceStartup < end;) yield return null;
        }

        /// <summary>Lays the kit's canvases out as on the narrowest phone, 360 units wide, whatever the size of the Game view.</summary>
        protected static IEnumerator AtPhoneScale()
        {
            foreach (var scaler in Object.FindObjectsByType<UiCanvasScaler>(FindObjectsSortMode.None))
            {
                var canvas = scaler.GetComponent<Canvas>();
                scaler.enabled = false;   // it would set the scale of the desktop again
                canvas.scaleFactor = canvas.renderingDisplaySize.x / 360f;
            }
            yield return null;
            yield return null;   // the layout follows the new width
        }

        // sceneLoaded runs after Awake and before Start, where the ad asks for consent.
        private static void DenyAds(Scene scene, LoadSceneMode mode)
        {
            if (Interstitial.Instance) Interstitial.Instance.SetConsent(new NoConsent());
        }
    }
}
#endif
