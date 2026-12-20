#if UNITY_EDITOR   // reads the data assets through AssetDatabase
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Save;
using MagicVillageDash.AdMobScripts;
using MagicVillageDash.Collectibles;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Obstacles;
using MagicVillageDash.Player;
using MagicVillageDash.Score;
using MagicVillageDash.UI;
using MagicVillageDash.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MagicVillageDash.Tests
{
    /// <summary>Plays the real RunnerScene. Saves go to a temp folder, the data assets are restored and ads stay off.</summary>
    public sealed class RunnerSceneTests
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
        private bool _gameOver;

        [UnitySetUp]
        public IEnumerator SetUp()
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

            _snapshots.Keys.OfType<PlayerProfileData>().Single().TutorialCompleted = true;
            _snapshots.Keys.OfType<CollectionProgressData>().Single().Clear();
            Stats.ResetAll();

            _gameOver = false;
            GameEvents.GameOver += OnGameOver;
            SceneManager.sceneLoaded += DenyAds;
            yield return LoadRunner();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameEvents.GameOver -= OnGameOver;
            SceneManager.sceneLoaded -= DenyAds;

            // The scene and the data service save when they close: let them do it before the real save is back.
            var empty = SceneManager.CreateScene("Empty" + Guid.NewGuid().ToString("N"));
            var runner = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(runner);
            if (GameDataService._instance) Object.DestroyImmediate(GameDataService._instance.gameObject);
            if (Interstitial.Instance) Object.DestroyImmediate(Interstitial.Instance.gameObject);

            foreach (var (data, json) in _snapshots) JsonUtility.FromJsonOverwrite(json, data);
            _snapshots.Keys.OfType<CollectionProgressData>().Single().Invalidate();
            _snapshots.Clear();
            Time.timeScale = 1f;

            SaveService.SetDefault(_previousSave);
            Directory.Delete(_tempDir, true);
        }

        [UnityTest]
        public IEnumerator Run_ReturnsEveryObstacleToItsOwnPool()
        {
            StartRun();
            One<GameSpeedController>().SetSpeed(50f);

            var recycled = new HashSet<ObstacleHazard>();
            var seen = new HashSet<ObstacleHazard>();
            for (float end = Time.time + 8f; Time.time < end;)
            {
                foreach (var hazard in All<ObstacleHazard>())
                {
                    foreach (var c in hazard.GetComponentsInChildren<Collider>(true)) c.enabled = false;   // nobody crashes
                    if (hazard.Owner) { seen.Add(hazard); continue; }
                    if (!seen.Contains(hazard)) continue;

                    recycled.Add(hazard);
                    Assert.AreSame(hazard.Source.transform, hazard.transform.parent, hazard.name);
                }
                yield return null;
            }

            Assert.IsFalse(_gameOver);
            Assert.IsNotEmpty(recycled, "The run was too short to recycle anything.");
        }

        [UnityTest]
        public IEnumerator HittingAnObstacle_StopsTheWorldAndOpensGameOver()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);

            yield return Crash();

            Assert.AreEqual(0f, One<GameSpeedController>().CurrentSpeed);
            float distance = One<DistanceTracker>().CurrentDistance;

            var panel = (GameObject)new SerializedObject(One<SimpleGameMenus>()).FindProperty("gameOverPanel").objectReferenceValue;
            yield return WaitFor(() => panel.activeInHierarchy, 5f);

            Assert.IsTrue(panel.activeInHierarchy);
            Assert.AreEqual(distance, One<DistanceTracker>().CurrentDistance);
        }

        [UnityTest]
        public IEnumerator AfterARestart_RelicsReachTheNewCollection()
        {
            SpawnRelic();   // caches the first scene's manager
            yield return LoadRunner();

            string discovered = null;
            One<CollectionManager>().OnDiscovered += entry => discovered = entry.entryId;

            SpawnRelic().TryCollect(One<RelicFactory>().gameObject);   // any collector works

            Assert.AreEqual("swing", discovered);
        }

        [UnityTest]
        public IEnumerator ARecordRun_IsScoredAndSaved()
        {
            StartRun();
            One<CoinCounter>().Add(3);
            yield return new WaitForSeconds(0.5f);
            yield return Crash();

            var points = new SerializedObject(One<RunScoreSystem>());
            float distance = One<DistanceTracker>().CurrentDistance;
            int coins = One<CoinCounter>().Coins;   // 3, plus any the wolf picked up on the way
            Assert.GreaterOrEqual(coins, 3);
            int score = (int)distance * points.FindProperty("pointsPerMeter").intValue + coins * points.FindProperty("pointsPerCoin").intValue;
            Assert.AreEqual(score, One<RunScoreSystem>().CurrentScore);

            Stats.ResetAll();
            GameDataService._instance.LoadAll();   // back from the temp file

            Assert.AreEqual(coins, Stats.bestCoins);
            Assert.AreEqual(score, Stats.bestScore);
            Assert.AreEqual(distance, Stats.bestDistance, 0.01f);
        }

        [UnityTest]
        public IEnumerator AWorseRun_KeepsTheRecords()
        {
            Stats.bestScore = 99999; Stats.bestDistance = 9999f; Stats.bestCoins = 999;
            GameDataService._instance.SaveAll();   // the score system loads the file when it wakes
            yield return LoadRunner();

            StartRun();
            One<CoinCounter>().Add(1);
            yield return Crash();

            Assert.AreEqual(99999, Stats.bestScore);
            Assert.AreEqual(9999f, Stats.bestDistance);
            Assert.AreEqual(999, Stats.bestCoins);
        }

        // ---------- Helpers ----------

        private RunStatsData Stats => _snapshots.Keys.OfType<RunStatsData>().Single();

        private IEnumerator Crash()
        {
            var player = One<PlayerController>().transform;
            All<ObstacleFactory>().First().Spawn(One<ChunkRoot>().transform, player.position, Quaternion.identity);
            yield return WaitFor(() => _gameOver, 2f);
            Assert.IsTrue(_gameOver, "The player did not crash.");
        }

        private void OnGameOver() => _gameOver = true;

        // sceneLoaded runs after Awake and before Start, where the ad asks for consent.
        private static void DenyAds(Scene scene, LoadSceneMode mode)
        {
            if (Interstitial.Instance) Interstitial.Instance.SetConsent(new NoConsent());
        }

        private static void StartRun() => One<SimpleGameMenus>().OnPressStart();

        private static RelicCollectible SpawnRelic()
        {
            var factory = One<RelicFactory>();
            var relic = factory.Spawn(Vector3.up * 100f, Quaternion.identity, factory.transform);
            relic.Configure("swing");
            return relic;
        }

        private static IEnumerator LoadRunner()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("RunnerScene");
            yield return null;
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; !condition() && Time.realtimeSinceStartup < end;) yield return null;
        }

        private static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static T One<T>() where T : Object => Object.FindAnyObjectByType<T>();   // active only: pools keep inactive copies
    }
}
#endif
