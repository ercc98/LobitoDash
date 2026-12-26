#if UNITY_EDITOR   // reads the data assets through AssetDatabase
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Collectibles;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Obstacles;
using MagicVillageDash.Pause;
using MagicVillageDash.Player;
using MagicVillageDash.Score;
using MagicVillageDash.Tutorial;
using MagicVillageDash.UI;
using MagicVillageDash.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MagicVillageDash.Tests
{
    /// <summary>Plays the real RunnerScene.</summary>
    public sealed class RunnerSceneTests : GameSceneFixture
    {
        private bool _gameOver;

        protected override string FirstScene => "RunnerScene";

        [SetUp]
        public void ListenToGameOver()
        {
            _gameOver = false;
            GameEvents.GameOver += OnGameOver;
        }

        [TearDown]
        public void StopListening() => GameEvents.GameOver -= OnGameOver;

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

            var results = (ResultScreen)new SerializedObject(One<SimpleGameMenus>()).FindProperty("results").objectReferenceValue;
            yield return WaitFor(() => results.gameObject.activeInHierarchy, 5f);

            Assert.IsTrue(results.gameObject.activeInHierarchy);
            Assert.AreSame(results, One<ScreenNavigator>().Current);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(distance, One<DistanceTracker>().CurrentDistance);
        }

        [UnityTest]
        public IEnumerator AfterARestart_RelicsReachTheNewCollection()
        {
            SpawnRelic();   // caches the first scene's manager
            yield return Load(FirstScene);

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
            yield return Load(FirstScene);

            StartRun();
            One<CoinCounter>().Add(1);
            yield return Crash();

            Assert.AreEqual(99999, Stats.bestScore);
            Assert.AreEqual(9999f, Stats.bestDistance);
            Assert.AreEqual(999, Stats.bestCoins);
        }

        [UnityTest]
        public IEnumerator TheFirstRunEver_BeatsEveryRecord()
        {
            StartRun();
            One<CoinCounter>().Add(3);
            yield return new WaitForSeconds(0.5f);
            yield return Crash();

            var score = One<RunScoreSystem>();
            Assert.AreEqual(3, score.Result.Records);
            Assert.AreEqual(score.CurrentScore, score.Result.BestScore);

            score.CommitIfBest();   // the end of the session commits again
            Assert.AreEqual(3, score.Result.Records);

            score.ResetRun();
            Assert.AreEqual(0, score.Result.Records);
        }

        [UnityTest]
        public IEnumerator ARunWithNothing_BeatsNoRecord()
        {
            One<RunScoreSystem>().ResetRun();
            One<RunScoreSystem>().CommitIfBest();

            Assert.AreEqual(0, One<RunScoreSystem>().Result.Records);
            yield break;
        }

        [UnityTest]
        public IEnumerator PlayingAgain_KeepsTheWorldStillBehindTheCurtain()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            yield return Crash();
            var ended = One<SimpleGameMenus>();
            yield return WaitFor(() => Time.timeScale == 0f, 5f);

            ended.OnPressRestart();
            for (float end = Time.realtimeSinceStartup + 8f; ended && Time.realtimeSinceStartup < end;)
            {
                Assert.AreEqual(0f, Time.timeScale);
                yield return null;
            }

            Assert.IsFalse(ended, "The scene did not restart.");
            Assert.AreEqual(0f, Time.timeScale);   // the start screen waits with the time stopped
        }

        [UnityTest]
        public IEnumerator ArrivingFromAStoppedRun_TimeRuns([Values("MainMenuScene", "DenScene")] string scene)
        {
            Assert.AreEqual(0f, Time.timeScale);

            SceneLoader.Instance.LoadSceneAsync(scene);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && !SceneLoader.Instance.IsLoading, 8f);

            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator BeforeTheRun_TheStartScreenWaits()
        {
            Assert.AreEqual("StartScreen", Navigator.Current.name);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsNotEmpty(UiUnder(0.5f, 0.5f));

            Assert.IsFalse(Navigator.Back(), "Back must not close the start screen.");
            Assert.AreEqual("StartScreen", Navigator.Current.name);

            Click("Start");
            Assert.IsNull(Navigator.Current);
            Assert.AreEqual(1f, Time.timeScale);
            yield break;
        }

        // SwipeInputConfig ignores touches that start over UI.
        [UnityTest]
        public IEnumerator WhileRunning_TouchesReachTheWolf()
        {
            StartRun();
            yield return new WaitForSeconds(0.5f);

            foreach (var x in new[] { 0.1f, 0.5f, 0.9f })
            foreach (var y in new[] { 0.05f, 0.25f, 0.5f, 0.75f })
                CollectionAssert.IsEmpty(UiUnder(x, y), $"{x}, {y}");
        }

        [UnityTest]
        public IEnumerator PausingAndGoingBack_ResumesTheRun()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);

            Pause.Pause();
            Assert.IsInstanceOf<PauseScreen>(Navigator.Current);
            Assert.AreEqual(0f, Time.timeScale);

            Navigator.Back();
            Assert.IsFalse(Pause.IsPaused);
            Assert.IsNull(Navigator.Current);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Settings_OpenOverThePauseAndGoBackToIt()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            Pause.Pause();

            Click("Settings");
            Assert.AreEqual("SettingsMenu", Navigator.Current.name);
            Assert.IsFalse(All<Button>().Any(x => x.name == "PrivacyOptionsButton" && x.isActiveAndEnabled), "The ads consent can only be changed from the menu.");

            Click("AcceptButton");
            Assert.IsInstanceOf<PauseScreen>(Navigator.Current);
            Assert.IsTrue(Pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Back_ClosesTheQuestionBeforeThePause([Values("Restart", "Tutorial", "Den", "Leave")] string button)
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            Pause.Pause();

            Click(button);
            Assert.IsInstanceOf<UiPopup>(Navigator.Current);

            Navigator.Back();
            Assert.IsInstanceOf<PauseScreen>(Navigator.Current);
            Assert.IsTrue(Pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(Asset<PlayerProfileData>().TutorialCompleted);
        }

        [UnityTest]
        public IEnumerator AcceptingFromPause_KeepsTheWorldStill([Values("Restart", "Tutorial", "Den", "Leave")] string button)
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            var tracker = One<DistanceTracker>();
            Pause.Pause();
            float distance = tracker.CurrentDistance;

            Click(button);
            Click("Left");
            for (float end = Time.realtimeSinceStartup + 8f; tracker && Time.realtimeSinceStartup < end;)
            {
                Assert.AreEqual(distance, tracker.CurrentDistance);
                Assert.AreEqual(0f, Time.timeScale);
                yield return null;
            }

            Assert.IsFalse(tracker, "The scene did not change.");
            Assert.IsFalse(_gameOver);
            string expected = button switch { "Den" => "DenScene", "Leave" => "MainMenuScene", _ => "RunnerScene" };
            Assert.AreEqual(expected, SceneManager.GetActiveScene().name);
            Assert.AreEqual(button != "Tutorial", Asset<PlayerProfileData>().TutorialCompleted);
        }

        [UnityTest]
        public IEnumerator ResumingInATutorialStep_StaysFrozen()
        {
            Asset<PlayerProfileData>().TutorialCompleted = false;
            GameDataService._instance.SaveAll();
            yield return Load(FirstScene);
            StartRun();
            One<TutorialManager>().NextStep();   // what a trigger on the track does
            Assert.AreEqual(0f, Time.timeScale);

            Pause.Pause();
            yield return null;
            Navigator.Back();
            yield return null;

            Assert.IsFalse(Pause.IsPaused);
            Assert.IsNotNull(One<TutorialManager>().CurrentStep);
            Assert.AreEqual(0f, Time.timeScale);
        }

        // ---------- Helpers ----------

        private static ScreenNavigator Navigator => One<ScreenNavigator>();

        private static PauseServiceBehaviour Pause => One<PauseServiceBehaviour>();

        private static void Click(string button) => All<Button>().Single(b => b.name == button && b.isActiveAndEnabled).onClick.Invoke();

        private static List<string> UiUnder(float x, float y)
        {
            var hits = new List<RaycastResult>();
            var point = new Vector2(Screen.width * x, Screen.height * y);
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            return hits.Select(h => h.gameObject.name).ToList();
        }

        private IEnumerator Crash()
        {
            var player = One<PlayerController>().transform;
            All<ObstacleFactory>().First().Spawn(One<ChunkRoot>().transform, player.position, Quaternion.identity);
            yield return WaitFor(() => _gameOver, 2f);
            Assert.IsTrue(_gameOver, "The player did not crash.");
        }

        private void OnGameOver() => _gameOver = true;

        private static void StartRun() => One<SimpleGameMenus>().OnPressStart();

        private static RelicCollectible SpawnRelic()
        {
            var factory = One<RelicFactory>();
            var relic = factory.Spawn(Vector3.up * 100f, Quaternion.identity, factory.transform);
            relic.Configure("swing");
            return relic;
        }

        private static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static T One<T>() where T : Object => Object.FindAnyObjectByType<T>();   // active only: pools keep inactive copies
    }
}
#endif
