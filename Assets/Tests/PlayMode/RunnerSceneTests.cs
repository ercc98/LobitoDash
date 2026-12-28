#if UNITY_EDITOR   // reads the data assets through AssetDatabase
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Cameras;
using MagicVillageDash.Collectibles;
using MagicVillageDash.Collections;
using MagicVillageDash.Data;
using MagicVillageDash.Enemy;
using MagicVillageDash.Feedback;
using MagicVillageDash.Gameplay;
using MagicVillageDash.Howl;
using MagicVillageDash.Missions;
using MagicVillageDash.Notifications;
using MagicVillageDash.Obstacles;
using MagicVillageDash.Pause;
using MagicVillageDash.Player;
using MagicVillageDash.Risk;
using MagicVillageDash.Runner;
using MagicVillageDash.Score;
using MagicVillageDash.Tutorial;
using MagicVillageDash.UI;
using MagicVillageDash.World;
using MagicVillageDash.World.Biomes;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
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
            _ours.Clear();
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
        public IEnumerator Atmosphere_FollowsTheBiomeOfThePlayer()
        {
            var cloudDay = AssetDatabase.LoadAssetAtPath<Material>("Assets/Images/Skybox/CloudDay.mat");
            var tint = cloudDay.GetColor("_Tint");

            float before = RenderSettings.fogDensity;
            yield return RunIntoAnotherBiome();
            float target = CurrentBiome.atmosphere.fogDensity;

            yield return WaitOnAnEmptyTrack(() => false, 1f);   // a third of the blend
            Time.timeScale = 0f;
            yield return null;
            float paused = RenderSettings.fogDensity;
            Assert.That(paused, Is.GreaterThan(Mathf.Min(before, target)).And.LessThan(Mathf.Max(before, target)));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(paused, RenderSettings.fogDensity, "The blend went on during the pause.");

            Time.timeScale = 1f;
            yield return WaitOnAnEmptyTrack(() => Shows(CurrentBiome.atmosphere), 5f);

            Assert.IsTrue(Shows(CurrentBiome.atmosphere));
            Assert.AreNotSame(cloudDay, RenderSettings.skybox);
            Assert.AreEqual(tint, cloudDay.GetColor("_Tint"));
            Assert.IsFalse(EditorUtility.IsPersistent(Mountains.sharedMaterial), "The tint changes the material of the package.");
        }

        [UnityTest]
        public IEnumerator PlayingAgain_ReturnsToTheForestAtmosphere()
        {
            yield return RunIntoAnotherBiome();
            yield return WaitOnAnEmptyTrack(() => Shows(CurrentBiome.atmosphere), 5f);
            Assert.IsFalse(Shows(BiomeAtmosphere.Default));

            var ended = One<SimpleGameMenus>();
            ended.OnPressRestart();
            yield return WaitFor(() => !ended && !SceneLoader.Instance.IsLoading, 8f);
            Assert.IsTrue(Shows(BiomeAtmosphere.Default), "The start screen keeps the last biome.");

            StartRun();
            yield return WaitOnAnEmptyTrack(() => CurrentBiome, 5f);
            Assert.IsTrue(Shows(BiomeAtmosphere.Default), "The new run does not start in the forest.");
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

        [UnityTest]
        public IEnumerator JumpingAHazardLate_IsOneCloseCall()
        {
            var acts = ListenToActs();
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);

            SpawnAhead(0.3f);
            One<PlayerController>().Jump();
            yield return WaitOnAnEmptyTrack(() => acts.Count > 0, 2f);
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);

            Assert.IsFalse(_gameOver);
            CollectionAssert.AreEqual(new[] { (RiskAct.CloseCall, 25) }, acts);
        }

        [UnityTest]
        public IEnumerator LeavingTheLaneLate_IsACloseCallOnlyInTheLastMoment([Values(0.3f, 0.6f)] float seconds)
        {
            var acts = ListenToActs();
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);

            var hazard = SpawnAhead(seconds);
            One<PlayerController>().TurnLeft();
            yield return WaitOnAnEmptyTrack(() => hazard.transform.position.z < -3f, 3f);

            Assert.IsFalse(_gameOver);
            Assert.AreEqual(seconds < 0.5f ? 1 : 0, acts.Count);
        }

        [UnityTest]
        public IEnumerator Juke_IsAnActWhenTheHunterMovesToTheWrongSide()
        {
            var acts = ListenToActs();
            StartRun();
            yield return HunterChasesToTheRight();

            Player.SnapToLane(0);
            yield return WaitOnAnEmptyTrack(() => acts.Count > 0, 1f);
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);

            CollectionAssert.AreEqual(new[] { (RiskAct.Juke, 50) }, acts);
        }

        [UnityTest]
        public IEnumerator HunterPushedToTheEdge_IsNotAJuke()
        {
            var acts = ListenToActs();
            StartRun();
            yield return HunterChasesToTheRight();

            One<EnemyController>().SelfLaneMover.SnapToLane(2);   // its locked move has no lane to go to
            Player.SnapToLane(1);
            yield return WaitOnAnEmptyTrack(() => !HunterArrows.activeInHierarchy, 5f);
            Assert.IsFalse(HunterArrows.activeInHierarchy, "The Hunter did not end its move.");

            CollectionAssert.IsEmpty(acts);
        }

        [UnityTest]
        public IEnumerator CrashedHunter_IsOneActAfterARespawn()
        {
            var acts = ListenToActs();
            StartRun();
            for (int crashes = 1; crashes <= 2; crashes++)
            {
                yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 40f);
                One<EnemyController>().OnHazardHit(Vector3.zero);
                yield return WaitOnAnEmptyTrack(() => !One<EnemyController>(), 5f);
                Assert.AreEqual(crashes, acts.Count(a => a.Item1 == RiskAct.HunterCrash));
            }
        }

        [UnityTest]
        public IEnumerator HunterCrashAfterGameOver_IsNotAnAct()
        {
            var acts = ListenToActs();
            StartRun();
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 10f);
            var hunter = One<EnemyController>();
            int score = One<RunScoreSystem>().CurrentScore;

            GameEvents.RaiseGameOver();
            LogAssert.Expect(LogType.Error, "Coroutine couldn't be started because the the game object 'Enemy(Clone)' is inactive!");   // its death sequence
            hunter.OnHazardHit(Vector3.zero);

            CollectionAssert.IsEmpty(acts);
            Assert.AreEqual(score, One<RunScoreSystem>().CurrentScore);
        }

        [UnityTest]
        public IEnumerator RiskAct_ShowsItsTextAndStreak()
        {
            var language = LocalizationSettings.SelectedLocale;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
            try
            {
                StartRun();
                yield return WaitOnAnEmptyTrack(() => false, 0.3f);
                Assert.IsFalse(RiskText.isActiveAndEnabled);

                yield return JumpAHazard();
                Assert.AreEqual("Close call!", RiskText.text);
                Assert.IsFalse(RiskText.raycastTarget);

                yield return WaitOnAnEmptyTrack(() => !RiskText.isActiveAndEnabled, 2f);
                Assert.IsFalse(RiskText.isActiveAndEnabled, "The text did not hide.");

                yield return JumpAHazard();
                StringAssert.StartsWith("Close call!", RiskText.text);
                StringAssert.EndsWith("x2", RiskText.text);

                GameEvents.RaiseGameOver();
                Assert.IsFalse(RiskText.isActiveAndEnabled, "The text stayed after the game over.");
            }
            finally { LocalizationSettings.SelectedLocale = language; }
        }

        [UnityTest]
        public IEnumerator RiskText_PunchesHarderWithTheStreakAndGivesItsScaleBack()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            float rest = RiskScale;

            yield return JumpAHazard();
            float first = 0f;
            yield return WaitOnAnEmptyTrack(() => { first = Mathf.Max(first, RiskScale); return false; }, 0.4f);
            Assert.AreEqual(rest * 1.2f, first, 0.04f);
            Assert.AreEqual(rest, RiskScale, 1e-4f);

            yield return WaitOnAnEmptyTrack(() => !RiskText.isActiveAndEnabled, 2f);
            yield return JumpAHazard();   // x2
            float second = 0f;
            yield return WaitOnAnEmptyTrack(() => { second = Mathf.Max(second, RiskScale); return false; }, 0.4f);
            Assert.Greater(second, first + 0.03f);
            Assert.AreEqual(rest, RiskScale, 1e-4f);
        }

        [UnityTest]
        public IEnumerator RiskText_RestartsThePunchWithoutAddingUp()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            float rest = RiskScale, peak = 0f;

            RaiseAct(RiskAct.CloseCall);
            yield return WaitOnAnEmptyTrack(() => RiskScale > rest * 1.1f, 0.2f);
            Assert.Greater(RiskScale, rest * 1.1f, "No punch.");

            RaiseAct(RiskAct.CloseCall);
            Assert.AreEqual(rest, RiskScale, 1e-4f, "The punch did not restart from the original scale.");
            yield return WaitOnAnEmptyTrack(() => { peak = Mathf.Max(peak, RiskScale); return false; }, 0.4f);
            Assert.Greater(peak, rest * 1.1f, "The second act did not punch.");
            Assert.LessOrEqual(peak, rest * 1.2f + 1e-4f);
            Assert.AreEqual(rest, RiskScale, 1e-4f);
        }

        [UnityTest]
        public IEnumerator RiskText_HiddenInTheMiddleOfAPunch_HasItsScale([Values] bool gameOver)
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            float rest = RiskScale;

            RaiseAct(RiskAct.CloseCall);
            yield return WaitOnAnEmptyTrack(() => RiskScale > rest * 1.1f, 0.2f);
            Assert.Greater(RiskScale, rest * 1.1f, "No punch.");
            if (gameOver) GameEvents.RaiseGameOver();
            else One<RiskPopupUI>().enabled = false;

            Assert.AreEqual(rest, RiskScale, 1e-4f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(rest, RiskScale, 1e-4f, "The punch kept writing.");
        }

        [UnityTest]
        public IEnumerator ReducedMotion_ShowsTheRiskTextWithoutPunch()
        {
            bool reduced = UiMotionSettings.Reduced;
            try
            {
                UiMotionSettings.Reduced = true;
                StartRun();
                yield return WaitOnAnEmptyTrack(() => false, 0.3f);
                float rest = RiskScale, peak = 0f;
                using var haptics = new HapticsRecorder();

                RaiseAct(RiskAct.CloseCall);
                yield return WaitOnAnEmptyTrack(() => { peak = Mathf.Max(peak, RiskScale); return false; }, 0.3f);

                Assert.IsTrue(RiskText.isActiveAndEnabled);
                Assert.AreEqual(rest, peak, 1e-4f);
                CollectionAssert.Contains(haptics.Played, HapticPreset.Light);
            }
            finally { UiMotionSettings.Reduced = reduced; }
        }

        [UnityTest]
        public IEnumerator Howl_SpeedsTheWorldUpUntilTheGrace()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            var speed = One<GameSpeedController>();
            speed.SetSpeed(speed.MaxSpeed);   // no more acceleration
            float normal = speed.CurrentSpeed;

            StartHowl();
            Assert.AreEqual(normal * Howl.Settings.speedMultiplier, speed.CurrentSpeed, 0.01f);

            yield return WaitOnAnEmptyTrack(() => !Howl.IsHowling, 7f);
            Assert.AreEqual(HowlPhase.Grace, Howl.Phase);
            Assert.IsTrue(Howl.IsShielded);
            Assert.AreEqual(normal, speed.CurrentSpeed, 0.01f);

            yield return WaitOnAnEmptyTrack(() => !Howl.IsShielded, 3f);
            Assert.AreEqual(HowlPhase.Charging, Howl.Phase);
            Assert.AreEqual(0f, Howl.Fill);
        }

        [UnityTest]
        public IEnumerator GameOverWhileHowling_StopsTheWorld()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            StartHowl();

            GameEvents.RaiseGameOver();
            RaiseAct(RiskAct.HunterCrash);
            yield return null;

            Assert.AreEqual(0f, One<GameSpeedController>().CurrentSpeed);
            Assert.AreEqual(1f, One<GameSpeedController>().Multiplier);
            Assert.IsFalse(Howl.IsShielded);
            Assert.AreEqual(0f, Howl.Fill);
        }

        [UnityTest]
        public IEnumerator Tutorial_DoesNotCharge()
        {
            StartRun();
            RaiseAct(RiskAct.CloseCall);
            Assert.AreEqual(.1f, Howl.Fill, 1e-4f);

            Asset<PlayerProfileData>().TutorialCompleted = false;
            RaiseAct(RiskAct.CloseCall);
            Assert.AreEqual(.1f, Howl.Fill, 1e-4f);
            yield break;
        }

        [UnityTest]
        public IEnumerator EscapesOfAHowlingWolf_AreNotCloseCalls([Values] bool escapedBeforeTheHowl)
        {
            var acts = ListenToActs();
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            if (!escapedBeforeTheHowl) StartHowl();

            var hazard = SpawnAhead(0.3f);
            One<PlayerController>().TurnLeft();
            if (escapedBeforeTheHowl) StartHowl();
            yield return WaitOnAnEmptyTrack(() => hazard.transform.position.z < -3f, 3f);

            Assert.IsTrue(Howl.IsHowling);
            Assert.IsFalse(acts.Any(a => a.Item1 == RiskAct.CloseCall));
        }

        [UnityTest]
        public IEnumerator ShieldedPlayer_BreaksTheObstacleAndRunsOn([Values(HowlPhase.Howling, HowlPhase.Grace)] HowlPhase phase)
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            StartHowl();
            yield return WaitOnAnEmptyTrack(() => Howl.Phase == phase, 7f);
            int smashes = 0;
            Howl.Smashed += () => smashes++;

            var hazard = SpawnAhead(0.2f);
            yield return WaitOnAnEmptyTrack(() => !hazard.isActiveAndEnabled, 2f);

            Assert.AreEqual(phase, Howl.Phase);
            Assert.IsFalse(hazard.isActiveAndEnabled, "The obstacle did not break.");
            Assert.IsFalse(_gameOver);
            Assert.Greater(One<GameSpeedController>().CurrentSpeed, 0f);
            Assert.AreEqual(1, smashes);
        }

        [UnityTest]
        public IEnumerator AfterTheGrace_AnObstacleEndsTheRun()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            StartHowl();
            yield return WaitOnAnEmptyTrack(() => !Howl.IsShielded, 8f);
            Assert.IsFalse(Howl.IsShielded);

            SpawnAhead(0.2f);
            yield return WaitOnAnEmptyTrack(() => false, 2f);
            Assert.IsTrue(_gameOver);
        }

        // The Hunter breaks them too, howling or not.
        [UnityTest]
        public IEnumerator BrokenChunkObstacle_ReturnsWithItsChunk([Values] bool brokenByTheHunter)
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => !brokenByTheHunter || One<EnemyController>(), 10f);
            Component breaker = brokenByTheHunter ? One<EnemyController>() : One<PlayerController>();
            StartHowl();

            var factory = One<ChunkFactoryInstaller>().Map.Values.First(f => f.prefab.name == "NewChunkPrefabRiver");
            var chunk = factory.Spawn(Vector3.forward * 500f, Quaternion.identity, One<WorldMover>().transform);
            var own = chunk.GetComponentsInChildren<ObstacleHazard>(true);
            var authored = own.Select(h => h.gameObject.activeSelf).ToArray();
            CollectionAssert.Contains(authored, true);
            CollectionAssert.Contains(authored, false);   // the lane of the bridge

            var broken = own.First(h => h.gameObject.activeSelf);
            broken.SendMessage("OnTriggerEnter", breaker.GetComponent<CharacterController>());
            Assert.IsFalse(broken.gameObject.activeSelf);

            factory.Recycle(chunk);
            for (int i = 0; i < 30 && !chunk.gameObject.activeSelf; i++)   // the pool may hold others
                factory.Spawn(Vector3.forward * 500f, Quaternion.identity, One<WorldMover>().transform);

            Assert.IsTrue(chunk.gameObject.activeSelf, "The chunk did not come back.");
            CollectionAssert.AreEqual(authored, own.Select(h => h.gameObject.activeSelf));
        }

        [UnityTest]
        public IEnumerator HowlingPlayer_IsNotPushedFromTheLane()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 10f);
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);   // it may be stepping aside
            var hunter = One<EnemyController>();
            hunter.SelfLaneMover.SnapToLane(1);
            Player.SnapToLane(2);
            StartHowl();

            hunter.TurnRight();
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);

            Assert.AreEqual(2, Player.CurrentLane);
            Assert.AreNotEqual(2, hunter.SelfLaneMover.CurrentLane);
        }

        [UnityTest]
        public IEnumerator HoldingSinceTheHowl_StillDefendsAfterIt()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            StartHowl();
            var wolf = One<PlayerController>();
            wolf.Defend(true);
            yield return WaitOnAnEmptyTrack(() => !Howl.IsShielded, 8f);

            Assert.IsTrue(wolf.IsDefending);
            wolf.Defend(false);
            Assert.IsFalse(wolf.IsDefending);
        }

        [UnityTest]
        public IEnumerator Magnet_CollectsCoinsOfOtherLanesOnlyWhileHowling()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            One<GameSpeedController>().SetSpeed(12f);
            Player.SnapToLane(2);

            var coin = SpawnCoin(lane: 0, ahead: 6f);
            yield return WaitOnAnEmptyTrack(() => !coin.isActiveAndEnabled || coin.transform.position.z < -6f, 3f);
            Assert.IsTrue(coin.isActiveAndEnabled, "A coin of another lane was collected with no Howl.");

            StartHowl();
            coin = SpawnCoin(lane: 0, ahead: 6f);
            GameObject collector = null;
            coin.Collected += (_, by) => collector = by;
            yield return WaitOnAnEmptyTrack(() => collector, 3f);

            Assert.AreSame(One<PlayerController>().gameObject, collector);
            Assert.IsTrue(Howl.IsHowling);
        }

        [UnityTest]
        public IEnumerator CoinPulledFromARecycledChunk_ReturnsToItsPool()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            Player.SnapToLane(2);
            StartHowl();

            var chunks = One<ChunkFactoryInstaller>().Map.Values.First(f => f.prefab.name == "NewChunkPrefabRiver");
            var chunk = chunks.Spawn(Vector3.forward * 500f, Quaternion.identity, One<WorldMover>().transform);
            var coin = SpawnCoin(lane: 0, ahead: 3f, chunk.transform);
            float x = coin.transform.position.x;
            yield return WaitOnAnEmptyTrack(() => coin.transform.position.x > x + 0.2f, 1f);
            Assert.Greater(coin.transform.position.x, x, "The magnet did not pull the coin.");
            Assert.IsTrue(coin.isActiveAndEnabled);

            chunks.Recycle(chunk);
            yield return WaitOnAnEmptyTrack(() => false, 0.2f);

            Assert.IsFalse(coin.gameObject.activeSelf);
            Assert.AreSame(One<CoinFactory>().transform, coin.transform.parent);
            Assert.IsNull(coin.Owner);
        }

        [UnityTest]
        public IEnumerator HunterSpawnedWhileHowling_DoesNotChase()
        {
            SetHowlSeconds(30f);
            var acts = ListenToActs();
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            StartHowl();
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 10f);
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);   // it may be stepping aside

            var hunter = One<EnemyController>().SelfLaneMover;
            hunter.SnapToLane(0);
            Player.SnapToLane(2);
            int moves = 0;
            hunter.OnLaneChangeAttempt += (_, _) => moves++;
            yield return WaitOnAnEmptyTrack(() => false, 4f);
            Assert.AreEqual(0, moves, "It chased.");

            Player.SnapToLane(0);
            yield return WaitOnAnEmptyTrack(() => hunter.CurrentLane != 0, 2f);
            Assert.AreEqual(1, hunter.CurrentLane, "It did not flee.");
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);

            Assert.IsTrue(Howl.IsHowling);
            Assert.IsFalse(acts.Any(a => a.Item1 == RiskAct.Juke), "Fleeing is not a juke.");
        }

        [UnityTest]
        public IEnumerator HowlInTheMiddleOfAChase_CallsItOff()
        {
            var acts = ListenToActs();
            StartRun();
            yield return HunterChasesToTheRight();
            StartHowl();
            Player.SnapToLane(0);   // it would be a juke

            yield return WaitOnAnEmptyTrack(() => false, 1f);

            Assert.IsFalse(HunterArrows.activeInHierarchy);
            Assert.AreEqual(1, One<EnemyController>().SelfLaneMover.CurrentLane);
            Assert.IsFalse(acts.Any(a => a.Item1 == RiskAct.Juke));
        }

        [UnityTest]
        public IEnumerator HowlBar_ShowsTheFillAndTheGrace()
        {
            SetHowlSeconds(0.5f);
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            var bar = One<HowlBarUI>();
            var group = bar.GetComponent<CanvasGroup>();
            var fill = bar.GetComponentInChildren<UiProgressBar>().transform.Find("Fill").GetComponent<RectTransform>();
            CollectionAssert.IsEmpty(bar.GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget).Select(g => g.name));

            RaiseAct(RiskAct.HunterCrash);
            yield return null;
            Assert.AreEqual(.25f, fill.anchorMax.x, 1e-3f);

            for (int i = 0; i < 3; i++) RaiseAct(RiskAct.HunterCrash);
            var dimmed = new HashSet<HowlPhase>();
            yield return WaitOnAnEmptyTrack(() =>
            {
                if (group.alpha < 1f) dimmed.Add(Howl.Phase);
                return Howl.Phase == HowlPhase.Charging;
            }, 5f);

            CollectionAssert.AreEqual(new[] { HowlPhase.Grace }, dimmed);
            Assert.AreEqual(1f, group.alpha);
        }

        [UnityTest]
        public IEnumerator HowlBar_ShowsOnlyDuringARun()
        {
            SetHowlSeconds(0.5f);
            var group = One<HowlBarUI>().GetComponent<CanvasGroup>();
            Assert.AreEqual(0f, group.alpha, "Before the run.");

            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            Assert.AreEqual(1f, group.alpha);

            foreach (var phase in new[] { HowlPhase.Howling, HowlPhase.Grace })
            {
                StartHowl();
                yield return WaitFor(() => Howl.Phase == phase, 3f);   // the wolf is shielded, no obstacle ends the run
                Assert.AreEqual(phase, Howl.Phase);

                GameEvents.RaiseGameOver();
                Assert.AreEqual(0f, group.alpha, $"A game over in {phase}.");
                yield return null;
                Assert.AreEqual(0f, group.alpha, $"A frame after a game over in {phase}.");

                GameEvents.RaiseGameStarted();
                Assert.AreEqual(1f, group.alpha, "The next run.");
            }
        }

        [UnityTest]
        public IEnumerator HowlingWolf_GlowsUntilTheHowlEnds()
        {
            SetHowlSeconds(0.5f);
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            var glow = One<HowlFeedback>().GetComponentsInChildren<ParticleSystem>(true).Single(p => p.name == "HowlGlow");
            Assert.IsFalse(glow.isPlaying);

            StartHowl();
            Assert.IsTrue(glow.isPlaying);

            yield return WaitOnAnEmptyTrack(() => !Howl.IsHowling, 3f);
            Assert.IsFalse(glow.isEmitting);
        }

        [UnityTest]
        public IEnumerator HunterCrash_CountsForItsMission()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 10f);

            One<EnemyController>().OnHazardHit(Vector3.zero);

            Assert.AreEqual(1, MissionCount("crash_3"));
        }

        [UnityTest]
        public IEnumerator HowlsSmashesAndJukes_CountForTheirMissions()
        {
            GiveMissions("howl_run_3", "smash_10", "juke_3");
            StartRun();

            StartHowl();
            Howl.ReportSmash();
            Howl.ReportSmash();
            RaiseAct(RiskAct.Juke);

            Assert.AreEqual(1, MissionCount("howl_run_3"));
            Assert.AreEqual(2, MissionCount("smash_10"));
            Assert.AreEqual(1, MissionCount("juke_3"));
            yield break;
        }

        [UnityTest]
        public IEnumerator CompletedMission_IsSavedAtOnce()
        {
            StartRun();
            One<CoinCounter>().Add(100);

            Asset<MissionProgressData>().ResetAll();
            GameDataService._instance.LoadAll();   // back from the temp file

            Assert.AreEqual(1, Asset<MissionProgressData>().completed);
            Assert.IsTrue(Missions.Current.Single(m => m.mission.id == "coins_100").done);
            yield break;
        }

        // The next scene loads the file over the data.
        [UnityTest]
        public IEnumerator LeavingARun_KeepsTheTotals()
        {
            StartRun();
            RaiseAct(RiskAct.CloseCall);
            One<CoinCounter>().Add(40);

            yield return Load(FirstScene);

            Assert.AreEqual(1, MissionCount("close_5"));
            Assert.AreEqual(0, MissionCount("coins_100"));
        }

        [UnityTest]
        public IEnumerator AfterTheGameOver_NothingCounts()
        {
            StartRun();
            One<CoinCounter>().Add(40);
            GameEvents.RaiseGameOver();
            One<CoinCounter>().Add(60);   // a coin combo that ends late

            Assert.AreEqual(40, MissionCount("coins_100"));
            yield break;
        }

        [UnityTest]
        public IEnumerator DistanceWithoutCoins_RestartsWithEachCoin()
        {
            GiveMissions("nocoins_50", "coins_100", "crash_3");
            StartRun();
            One<GameSpeedController>().SetSpeed(40f);
            var distance = One<DistanceTracker>();
            int Clean() => MissionCount("nocoins_50");

            yield return WaitOnATrackWithoutCoins(() => Clean() >= 4, 5f);
            One<CoinCounter>().Add(5);   // a combo payout or the coins of a Hunter: nobody touched a coin
            yield return WaitOnATrackWithoutCoins(() => Clean() >= 6, 5f);
            Assert.AreEqual((int)distance.CurrentDistance, Clean());

            SpawnCoin(Player.CurrentLane, 0f).GetComponent<Collider>().enabled = true;
            int coins = One<CoinCounter>().Coins;
            yield return WaitOnAnEmptyTrack(() => One<CoinCounter>().Coins > coins, 2f);
            Assert.Greater(One<CoinCounter>().Coins, coins, "The coin was not collected.");
            float touched = distance.CurrentDistance;
            int best = Clean();

            yield return WaitOnATrackWithoutCoins(() => distance.CurrentDistance > touched + 3f, 5f);
            Assert.AreEqual(best, Clean(), "It went on counting from before the coin.");

            yield return WaitOnATrackWithoutCoins(() => Clean() > best, 5f);
            Assert.AreEqual(best + 1, Clean());
            Assert.AreEqual(best + 1f, distance.CurrentDistance - touched, 0.5f);
        }

        [UnityTest]
        public IEnumerator StartAndResults_ShowThreeMissions()
        {
            yield return InEnglish(Steps());

            IEnumerator Steps()
            {
                GiveMissions("close_5", "coins_100", "crash_3");
                Asset<MissionProgressData>().active[0] = new MissionProgressData.Active { id = "close_5", count = 2 };
                yield return Reload();
                CollectionAssert.AreEqual(new[]
                {
                    "Escape 5 obstacles at the last moment 2/5", "Collect 100 coins in a run 0/100", "Make the Hunter crash 3 times 0/3"
                }, ShownMissions());

                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("de");   // the settings open over this screen
                StringAssert.StartsWith("Weiche 5 Hindernissen im letzten Moment aus", ShownMissions()[0]);
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");

                StartRun();
                One<CoinCounter>().Add(100);
                RaiseAct(RiskAct.CloseCall);
                GameEvents.RaiseGameOver();
                yield return WaitFor(() => Navigator.Current is ResultScreen, 5f);
                CollectionAssert.AreEqual(new[]
                {
                    "Escape 5 obstacles at the last moment 3/5", "Collect 100 coins in a run (done)", "Make the Hunter crash 3 times 0/3"
                }, ShownMissions());
            }
        }

        [UnityTest]
        public IEnumerator MissionsCompleted_UnlocksItsStructure()
        {
            GiveMissions("close_5", "coins_100", "crash_3");
            Asset<MissionProgressData>().active[0] = new MissionProgressData.Active { id = "close_5", count = 4 };
            Asset<MissionProgressData>().completed = 4;
            StartRun();
            yield return null;
            Assert.IsFalse(One<CollectionManager>().IsDiscovered("mission_5"));

            RaiseAct(RiskAct.CloseCall);
            Assert.IsTrue(One<CollectionManager>().IsDiscovered("mission_5"), "It waits for the game over.");
            Assert.IsFalse(One<CollectionManager>().IsDiscovered("mission_15"));
        }

        [UnityTest]
        public IEnumerator CompletedMission_ShowsAToast()
        {
            yield return InEnglish(Steps());

            IEnumerator Steps()
            {
                StartRun();
                One<CoinCounter>().Add(99);
                var toast = One<NotificationToastView>();
                string Shown() => string.Join("|", toast.GetComponentsInChildren<TMP_Text>().Select(t => t.text));

                RaiseAct(RiskAct.CloseCall);
                Assert.AreEqual(0f, toast.GetComponent<CanvasGroup>().alpha);

                One<CoinCounter>().Add(1);
                yield return WaitOnAnEmptyTrack(() => Shown().Contains("Mission complete!"), 10f);   // the achievement of 100 coins may go first
                StringAssert.Contains("Mission complete!", Shown());
                StringAssert.Contains("Collect 100 coins in a run", Shown());
                Assert.AreEqual(1f, toast.GetComponent<CanvasGroup>().alpha);
            }
        }

        [UnityTest]
        public IEnumerator AnEmptyDen_PlaysAsBefore()
        {
            StartRun();
            yield return null;

            var authored = typeof(HowlController).GetField("settings", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.AreEqual(authored.GetValue(One<HowlController>()), Howl.Settings);
            Assert.AreEqual(0f, Howl.Fill);
            Assert.AreEqual(.35f, One<RiskTracker>().CloseCallWindow, 1e-4f);
            Assert.AreEqual(4f, One<RiskTracker>().StreakSeconds, 1e-4f);
        }

        [UnityTest]
        public IEnumerator BuiltCampfire_StartsWithAQuarterOfTheBar()
        {
            Build("campfire");
            yield return Reload();   // as after building it in the den

            StartRun();
            yield return null;

            Assert.AreEqual(.25f, Howl.Fill, 1e-4f);
        }

        [UnityTest]
        public IEnumerator BuiltCampfire_GivesNothingInTheTutorial()
        {
            Build("campfire");
            Asset<PlayerProfileData>().TutorialCompleted = false;
            yield return Reload();

            StartRun();
            yield return null;

            Assert.AreEqual(0f, Howl.Fill);
        }

        [UnityTest]
        public IEnumerator SecondRun_HasTheSamePerks()
        {
            Build("campfire", "coin_hoarder", "pack_leader", "outlook_post", "marathon_wolf");
            StartRun();
            var first = Howl.Settings;
            Assert.AreEqual(8f, first.magnetRadius, 1e-4f);
            Assert.AreEqual(30f, first.crashCharge, 1e-4f);

            GameEvents.RaiseGameOver();
            GameEvents.RaiseGameStarted();

            Assert.AreEqual(first, Howl.Settings);
            Assert.AreEqual(.25f, Howl.Fill, 1e-4f);
            Assert.AreEqual(.4f, One<RiskTracker>().CloseCallWindow, 1e-4f);
            Assert.AreEqual(5f, One<RiskTracker>().StreakSeconds, 1e-4f);

            Asset<DenPlacementData>().ResetAll();   // everything taken down
            GameEvents.RaiseGameOver();
            GameEvents.RaiseGameStarted();

            Assert.AreEqual(0f, Howl.Fill);
            Assert.AreEqual(6f, Howl.Settings.magnetRadius, 1e-4f);
            Assert.AreEqual(.35f, One<RiskTracker>().CloseCallWindow, 1e-4f);
            yield break;
        }

        [UnityTest]
        public IEnumerator BuiltOutlookAndBench_WidenTheRisk()
        {
            Build("outlook_post", "marathon_wolf");
            StartRun();
            yield return null;

            Assert.AreEqual(.4f, One<RiskTracker>().CloseCallWindow, 1e-4f);
            Assert.AreEqual(5f, One<RiskTracker>().StreakSeconds, 1e-4f);
        }

        [UnityTest]
        public IEnumerator FovKick_IsSeenAndEndsWhereItStarted([Values(8f, -4f)] float degrees)
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            float before = Fov;

            FovKick.Kick(degrees, 0.3f);
            float peak = 0f;
            yield return WaitOnAnEmptyTrack(() => { peak = Furthest(peak, Fov - before); return false; }, 0.5f);

            Assert.That(peak / degrees, Is.InRange(0.5f, 1.001f));
            Assert.AreEqual(before, Fov, 0.001f);
        }

        [UnityTest]
        public IEnumerator TwoFovKicks_DoNotAddUp()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            float before = Fov;

            float peak = 0f;
            Func<bool> watch = () => { peak = Furthest(peak, Fov - before); return false; };
            FovKick.Kick(8f, 0.4f);
            yield return WaitOnAnEmptyTrack(watch, 0.1f);
            FovKick.Kick(8f, 0.4f);
            yield return WaitOnAnEmptyTrack(watch, 0.6f);

            Assert.That(peak, Is.InRange(4f, 8.01f));
            Assert.AreEqual(before, Fov, 0.001f);
        }

        [UnityTest]
        public IEnumerator FovKicks_LeaveTheSpeedRampAlone()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            var speed = One<GameSpeedController>();
            speed.SetSpeed(speed.MaxSpeed);

            for (int i = 0; i < 10; i++)
            {
                FovKick.Kick(-8f, 0.2f);
                yield return WaitOnAnEmptyTrack(() => false, 0.2f);
            }
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);

            float maxFov = new SerializedObject(One<SpeedCameraFov>()).FindProperty("maxFov").floatValue;
            Assert.AreEqual(maxFov, Fov, 0.1f);
        }

        [UnityTest]
        public IEnumerator ReducedMotion_HasNoFovKick()
        {
            bool reduced = UiMotionSettings.Reduced;
            try
            {
                UiMotionSettings.Reduced = true;
                StartRun();
                yield return WaitOnAnEmptyTrack(() => false, 0.3f);
                float before = Fov;

                FovKick.Kick(8f, 0.3f);
                yield return WaitOnAnEmptyTrack(() => Mathf.Abs(Fov - before) > 0.001f, 0.5f);

                Assert.AreEqual(before, Fov, 0.001f);
            }
            finally { UiMotionSettings.Reduced = reduced; }
        }

        [UnityTest]
        public IEnumerator Hunter_ShakesTheCameraWhenItArrivesAndHarderWhenItCrashes()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            float fov = Fov;
            var still = Camera.main.transform.eulerAngles;

            float kick = 0f, turn = 0f;
            Func<bool> watch = () =>
            {
                kick = Furthest(kick, Fov - fov);
                turn = Mathf.Max(turn, CameraTurn(still));
                return false;
            };
            yield return WaitOnAnEmptyTrack(() => watch() || One<EnemyController>(), 10f);
            yield return WaitOnAnEmptyTrack(watch, 0.4f);
            float arrivalKick = kick, arrivalTurn = turn;
            Assert.Less(arrivalKick, -1f);
            Assert.Greater(arrivalTurn, 0.01f);
            Assert.AreEqual(fov, Fov, 0.001f);
            Assert.AreEqual(0f, CameraTurn(still), 0.001f, "The shake did not end.");

            kick = turn = 0f;
            One<EnemyController>().OnHazardHit(Vector3.zero);
            yield return WaitOnAnEmptyTrack(watch, 0.4f);
            Assert.Less(kick, arrivalKick - 0.5f);
            Assert.Greater(turn, arrivalTurn);
            Assert.AreEqual(fov, Fov, 0.001f);
            Assert.AreEqual(0f, CameraTurn(still), 0.001f, "The shake did not end.");
        }

        [UnityTest]
        public IEnumerator Crash_SlowsTheTimeAndGivesItBackBeforeTheResults()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            yield return Crash();

            Assert.That(Time.timeScale, Is.GreaterThan(0f).And.LessThan(1f));
            yield return WaitFor(() => Time.timeScale == 1f, 1.5f);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNull(Navigator.Current, "The results opened during the slow motion.");

            yield return WaitFor(() => Navigator.Current, 5f);
            Assert.IsInstanceOf<ResultScreen>(Navigator.Current);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator PausingInTheSlowMotion_DoesNotLeaveTheGameSlow()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            yield return Crash();
            Assert.That(Time.timeScale, Is.GreaterThan(0f).And.LessThan(1f));

            Pause.Pause();
            yield return new WaitForSecondsRealtime(0.6f);   // longer than the slow motion
            Assert.AreEqual(0f, Time.timeScale);

            Navigator.Back();
            yield return WaitFor(() => Time.timeScale == 1f, 1.5f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RestartingInTheSlowMotion_LeavesTheNewRunAtFullSpeed()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            yield return Crash();
            Assert.That(Time.timeScale, Is.GreaterThan(0f).And.LessThan(1f));
            var ended = One<SimpleGameMenus>();

            Pause.Pause();
            Click("Restart");
            Click("Left");
            for (float end = Time.realtimeSinceStartup + 8f; ended && Time.realtimeSinceStartup < end;)
            {
                Assert.AreEqual(0f, Time.timeScale);
                yield return null;
            }
            Assert.IsFalse(ended, "The scene did not restart.");
            yield return WaitFor(() => !SceneLoader.Instance.IsLoading, 8f);
            Assert.AreEqual(0f, Time.timeScale);

            StartRun();
            for (float end = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < end;)
            {
                Assert.AreEqual(1f, Time.timeScale);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Crash_FlashesOnceUnderTheMenusAndCatchesNoTouch()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, Flash.alpha);
            float peak = 0f;
            Action watch = () => peak = Mathf.Max(peak, Flash.alpha);
            GameEvents.GameOver += watch;   // the last listener: the flash is already on
            try { yield return Crash(); }
            finally { GameEvents.GameOver -= watch; }

            Assert.That(peak, Is.GreaterThan(0f).And.LessThan(0.351f));
            CollectionAssert.DoesNotContain(UiUnder(0.5f, 0.5f), Flash.name);
            CollectionAssert.IsEmpty(Flash.GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget));
            Assert.Less(Flash.GetComponent<Canvas>().sortingOrder, All<PauseScreen>().Single().GetComponentInParent<Canvas>(true).sortingOrder);

            float last = peak;
            for (float end = Time.realtimeSinceStartup + 0.6f; Time.realtimeSinceStartup < end; last = Flash.alpha)
            {
                yield return null;
                Assert.LessOrEqual(Flash.alpha, last, "The flash blinks.");
            }
            Assert.AreEqual(0f, Flash.alpha);
        }

        [UnityTest]
        public IEnumerator Crash_VibratesHeavyOnlyOnce()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            using var haptics = new HapticsRecorder();
            yield return Crash();
            GameEvents.RaiseGameOver();   // a second obstacle in the same run

            CollectionAssert.AreEqual(new[] { HapticPreset.Heavy }, haptics.Played);
        }

        [UnityTest]
        public IEnumerator Crash_KeepsItsShakeWhenTheHunterShakesToo()
        {
            StartRun();
            yield return new WaitForSeconds(0.2f);
            var shaker = One<CameraShaker>();
            yield return Crash();
            float amplitude = ShakeAmplitude;
            Assert.Greater(amplitude, 1f, "The Hunter's crash is as strong.");

            float shaking = Time.time + 0.15f;
            shaker.Shake(0.01f, 1f, 0.02f);   // an arrival or a crash of the Hunter
            yield return null;
            while (Time.time < shaking)
            {
                yield return null;
                Assert.AreEqual(amplitude, ShakeAmplitude, "The Hunter cut the shake.");
            }

            yield return WaitFor(() => !shaker.IsShaking, 2f);
            yield return null;
            Assert.IsFalse(shaker.IsShaking);
            Assert.AreEqual(0f, ShakeAmplitude);
        }

        [UnityTest]
        public IEnumerator ReducedMotion_CrashesWithoutSlowMotionOrFlash()
        {
            bool reduced = UiMotionSettings.Reduced;
            try
            {
                UiMotionSettings.Reduced = true;
                StartRun();
                yield return new WaitForSeconds(0.2f);
                using var haptics = new HapticsRecorder();
                yield return Crash();

                Assert.AreEqual(1f, Time.timeScale);
                Assert.AreEqual(0f, Flash.alpha);
                Assert.IsTrue(One<CameraShaker>().IsShaking);
                CollectionAssert.AreEqual(new[] { HapticPreset.Heavy }, haptics.Played);
            }
            finally { UiMotionSettings.Reduced = reduced; }
        }

        [UnityTest]
        public IEnumerator Howl_StretchesTheWolfAndGivesItsScaleBack()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            var before = WolfScale;

            StartHowl();
            float tallest = before.y;
            yield return WaitOnAnEmptyTrack(() => { tallest = Mathf.Max(tallest, WolfScale.y); return false; }, 1f);

            Assert.Greater(tallest, before.y * 1.05f);
            Assert.AreEqual(before, WolfScale);
            Assert.AreEqual(Vector3.one, One<PlayerController>().transform.localScale, "The collider was squashed.");
        }

        [UnityTest]
        public IEnumerator SecondSquashOrDisable_KeepsTheOriginalScale()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            var before = WolfScale;
            var squash = One<PlayerController>().GetComponent<CharacterSquash>();

            squash.Play(1.5f, 0.4f);
            yield return WaitOnAnEmptyTrack(() => WolfScale.y > before.y * 1.1f, 0.4f);
            Assert.Greater(WolfScale.y, before.y * 1.1f);
            squash.Play(0.7f, 0.2f);   // in the middle of the first
            Assert.AreEqual(before, WolfScale);
            yield return WaitOnAnEmptyTrack(() => false, 0.4f);
            Assert.AreEqual(before, WolfScale);

            squash.Play(1.5f, 0.4f);
            yield return WaitOnAnEmptyTrack(() => WolfScale.y > before.y * 1.1f, 0.4f);
            squash.enabled = false;
            Assert.AreEqual(before, WolfScale);
            squash.Play(1.5f, 0.4f);
            yield return null;
            Assert.AreEqual(before, WolfScale);
        }

        [UnityTest]
        public IEnumerator RunEndingInTheHowl_LeavesTheCrashAlone()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            var before = WolfScale;
            StartHowl();
            yield return WaitOnAnEmptyTrack(() => WolfScale.y > before.y * 1.05f, 0.4f);
            Assert.Greater(WolfScale.y, before.y * 1.05f);

            using var haptics = new HapticsRecorder();
            GameEvents.RaiseGameOver();
            Howl.ReportSmash();
            Assert.AreEqual(before, WolfScale);
            yield return null;
            yield return null;

            Assert.AreEqual(before, WolfScale);
            CollectionAssert.AreEqual(new[] { HapticPreset.Heavy }, haptics.Played);
        }

        [UnityTest]
        public IEnumerator Smashes_VibrateOnceWhenTheyComeTogether()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            StartHowl();
            using var haptics = new HapticsRecorder();

            Howl.ReportSmash();
            Howl.ReportSmash();
            CollectionAssert.AreEqual(new[] { HapticPreset.Medium }, haptics.Played);

            yield return WaitOnAnEmptyTrack(() => false, 0.3f);
            haptics.Played.Clear();
            Howl.ReportSmash();
            CollectionAssert.AreEqual(new[] { HapticPreset.Medium }, haptics.Played);
        }

        // At the lowest speed the Howl does not reach the ramp of the FOV, and at the highest the ramp is already at its end.
        [UnityTest]
        public IEnumerator HowlAndSmash_KickTheFovAndGiveItBack([Values] bool atMaxSpeed)
        {
            StartRun();
            One<Enemies.EnemySpawnManager>().enabled = false;   // the Hunter kicks the FOV too
            var speed = One<GameSpeedController>();
            speed.SetSpeed(0f);   // stops the acceleration
            speed.SetSpeed(atMaxSpeed ? speed.MaxSpeed : speed.BaseSpeed);
            yield return WaitOnAnEmptyTrack(() => false, 3f);
            float before = Fov;

            StartHowl();
            yield return WaitOnAnEmptyTrack(() => false, 0.12f);
            Howl.ReportSmash();   // its small kick must not cut the big one
            float peak = 0f, late = 0f;
            float half = Time.time + 0.1f;
            yield return WaitOnAnEmptyTrack(() =>
            {
                peak = Furthest(peak, Fov - before);
                if (Time.time < half) late = Fov - before;
                return false;
            }, 0.6f);
            Assert.That(peak, Is.InRange(5f, 8.05f));
            Assert.Greater(late, 3f, "The smash cut the kick of the Howl.");
            Assert.AreEqual(before, Fov, 0.05f);

            Howl.ReportSmash();
            peak = 0f;
            yield return WaitOnAnEmptyTrack(() => { peak = Furthest(peak, Fov - before); return false; }, 0.4f);
            Assert.That(peak, Is.InRange(0.5f, 2.05f));
            Assert.AreEqual(before, Fov, 0.05f);
        }

        [UnityTest]
        public IEnumerator ReducedMotion_HowlsWithoutSquashOrKick()
        {
            bool reduced = UiMotionSettings.Reduced;
            try
            {
                UiMotionSettings.Reduced = true;
                StartRun();
                yield return WaitOnAnEmptyTrack(() => false, 0.3f);
                var scale = WolfScale;
                float fov = Fov;
                using var haptics = new HapticsRecorder();

                StartHowl();
                yield return WaitOnAnEmptyTrack(() => WolfScale != scale || Mathf.Abs(Fov - fov) > 0.5f, 0.4f);

                Assert.AreEqual(scale, WolfScale);
                Assert.AreEqual(fov, Fov, 0.5f);
                CollectionAssert.Contains(haptics.Played, HapticPreset.Medium);
            }
            finally { UiMotionSettings.Reduced = reduced; }
        }

        [UnityTest]
        public IEnumerator TakingTheLaneOfTheOther_IsOneSwapFeltByBoth([Values] bool byTheHunter)
        {
            StartRun();
            yield return HunterBesideTheWolf();
            var hunter = One<EnemyController>();
            var clashes = ListenToClashes();
            var wolf = WolfScale;
            var hunterScale = HunterScale;
            using var haptics = new HapticsRecorder();

            if (byTheHunter) hunter.TurnRight();
            else One<PlayerController>().TurnLeft();
            float wolfLowest = wolf.y, hunterLowest = hunterScale.y;
            yield return WaitOnAnEmptyTrack(() =>
            {
                wolfLowest = Mathf.Min(wolfLowest, WolfScale.y);
                hunterLowest = Mathf.Min(hunterLowest, HunterScale.y);
                return false;
            }, 0.6f);

            CollectionAssert.AreEqual(new[] { LaneClash.Swapped }, clashes);
            CollectionAssert.AreEqual(new[] { HapticPreset.Light }, haptics.Played);
            Assert.Less(wolfLowest, wolf.y * 0.95f, "The wolf did not squash.");
            Assert.Less(hunterLowest, hunterScale.y * 0.95f, "The Hunter did not squash.");
            Assert.AreEqual(wolf, WolfScale);
            Assert.AreEqual(hunterScale, HunterScale);
        }

        [UnityTest]
        public IEnumerator ShovingBackTheIntruder_IsOneStrongerClash([Values("Howl", "Brace", "Block")] string how)
        {
            StartRun();
            yield return HunterBesideTheWolf();
            var wolf = WolfScale;
            var hunterScale = HunterScale;
            if (how == "Howl") StartHowl();   // its squash is replaced by the one of the clash
            if (how == "Block")
            {
                var run = new SerializedObject(One<RunController>());
                run.FindProperty("behavior").enumValueIndex = (int)RunController.LaneBehavior.Block;
                run.ApplyModifiedPropertiesWithoutUndo();
            }
            if (how == "Brace")
            {
                One<PlayerController>().Defend(true);
                yield return WaitOnAnEmptyTrack(() => One<PlayerController>().IsDefending, 3f);
            }
            var clashes = ListenToClashes();
            using var haptics = new HapticsRecorder();

            One<EnemyController>().TurnRight();
            float wolfLowest = wolf.y, hunterLowest = hunterScale.y;
            yield return WaitOnAnEmptyTrack(() =>
            {
                if (clashes.Count > 0) wolfLowest = Mathf.Min(wolfLowest, WolfScale.y);
                if (clashes.Count > 0) hunterLowest = Mathf.Min(hunterLowest, HunterScale.y);
                return false;
            }, 0.8f);

            CollectionAssert.AreEqual(new[] { LaneClash.Repelled }, clashes);
            CollectionAssert.AreEqual(new[] { HapticPreset.Medium }, haptics.Played);
            Assert.Less(wolfLowest, wolf.y * 0.8f, "The wolf did not squash.");
            Assert.Less(hunterLowest, hunterScale.y * 0.8f, "The Hunter did not squash.");
            Assert.AreEqual(wolf, WolfScale);
            Assert.AreEqual(hunterScale, HunterScale);
        }

        [UnityTest]
        public IEnumerator LanesThatDoNotMeet_AreNoClash()
        {
            StartRun();
            yield return HunterBesideTheWolf();
            var clashes = ListenToClashes();

            One<PlayerController>().TurnRight();   // away from it
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);
            CollectionAssert.IsEmpty(clashes);
        }

        [UnityTest]
        public IEnumerator ArrivingBeforeTheReaction_StillSwaps([Values] bool byTheHunter)
        {
            StartRun();
            yield return HunterBesideTheWolf();
            var hunter = One<EnemyController>();
            var clashes = ListenToClashes();

            // As in a long frame: the one that takes the lane is there before the other reacts.
            if (byTheHunter)
            {
                hunter.TurnRight();
                hunter.SelfLaneMover.SnapToLane(1);
            }
            else
            {
                One<PlayerController>().TurnLeft();
                Player.SnapToLane(0);
            }
            yield return WaitOnAnEmptyTrack(() => false, 0.6f);

            Assert.AreEqual(0, Player.CurrentLane, "The wolf.");
            Assert.AreEqual(1, hunter.SelfLaneMover.CurrentLane, "The Hunter.");
            CollectionAssert.AreEqual(new[] { LaneClash.Swapped }, clashes);
        }

        [UnityTest]
        public IEnumerator LeavingTheLaneBeforeTheReaction_IsNotBroughtBack()
        {
            StartRun();
            yield return HunterBesideTheWolf();
            var hunter = One<EnemyController>();
            var clashes = ListenToClashes();

            One<PlayerController>().TurnRight();
            hunter.TurnRight();     // to the lane that the wolf is leaving
            Player.SnapToLane(2);   // out of it before the reaction
            yield return WaitOnAnEmptyTrack(() => false, 0.6f);

            Assert.AreEqual(2, Player.CurrentLane, "The wolf.");
            Assert.AreEqual(1, hunter.SelfLaneMover.CurrentLane, "The Hunter.");
            CollectionAssert.IsEmpty(clashes);
        }

        [UnityTest]
        public IEnumerator ClashInTheCrash_IsNotFelt()
        {
            StartRun();
            yield return HunterBesideTheWolf();
            var clashes = ListenToClashes();
            var wolf = WolfScale;
            var hunterScale = HunterScale;
            using var haptics = new HapticsRecorder();

            One<PlayerController>().TurnLeft();
            GameEvents.RaiseGameOver();   // before the reaction
            yield return WaitFor(() => clashes.Count > 0, 1f);
            yield return null;
            yield return null;

            CollectionAssert.AreEqual(new[] { LaneClash.Swapped }, clashes);
            CollectionAssert.AreEqual(new[] { HapticPreset.Heavy }, haptics.Played);
            Assert.AreEqual(wolf, WolfScale);
            Assert.AreEqual(hunterScale, HunterScale);
        }

        [UnityTest]
        public IEnumerator HunterPop_WinsOverAClashAndSurvivesItsDeath()
        {
            StartRun();
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 10f);
            var hunter = One<EnemyController>();
            var rest = Vector3.one * 2.5f;   // the scale of its wolf in the scene: it may be in its pop right now

            float tallest = 0f;
            yield return WaitOnAnEmptyTrack(() => { tallest = Mathf.Max(tallest, HunterScale.y); return false; }, 0.5f);
            Assert.Greater(tallest, rest.y * 1.8f, "No pop on arrival.");
            Assert.AreEqual(rest, HunterScale);

            hunter.SquashFromClash(0.5f, 1f);
            yield return WaitOnAnEmptyTrack(() => false, 0.2f);
            Assert.Less(HunterScale.y, rest.y * 0.9f);
            hunter.OnHazardHit(Vector3.zero);   // dies in the middle of a squash
            tallest = 0f;
            float since = Time.time;
            yield return WaitOnAnEmptyTrack(() =>
            {
                tallest = Mathf.Max(tallest, HunterScale.y);
                hunter.SquashFromClash(0.5f, 1f);
                return Time.time > since + 0.4f;
            }, 0.5f);
            Assert.Greater(tallest, rest.y * 1.8f, "The clash replaced the death.");
            Assert.AreEqual(rest, HunterScale, "A clash squashed the dead Hunter.");

            yield return WaitOnAnEmptyTrack(() => !hunter.isActiveAndEnabled, 5f);
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 40f);
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);
            Assert.AreEqual(rest, HunterScale);
        }

        [UnityTest]
        public IEnumerator HunterDisabledInASquash_GetsItsScaleBack()
        {
            StartRun();
            yield return HunterBesideTheWolf();
            var hunter = One<EnemyController>();
            var visual = hunter.GetComponentInChildren<Animator>().transform;
            var rest = visual.localScale;

            hunter.SquashFromClash(0.5f, 1f);
            yield return WaitOnAnEmptyTrack(() => false, 0.2f);
            Assert.Less(visual.localScale.y, rest.y * 0.9f);
            hunter.gameObject.SetActive(false);

            Assert.AreEqual(rest, visual.localScale);
            Assert.AreEqual(Vector3.one, hunter.transform.localScale, "The collider was squashed.");
        }

        [UnityTest]
        public IEnumerator ReducedMotion_ClashesWithoutSquash()
        {
            bool reduced = UiMotionSettings.Reduced;
            try
            {
                UiMotionSettings.Reduced = true;
                StartRun();
                yield return HunterBesideTheWolf();
                var wolf = WolfScale;
                var hunterScale = HunterScale;
                using var haptics = new HapticsRecorder();

                One<PlayerController>().TurnLeft();
                yield return WaitOnAnEmptyTrack(() => WolfScale != wolf || HunterScale != hunterScale, 0.5f);

                Assert.AreEqual(wolf, WolfScale);
                Assert.AreEqual(hunterScale, HunterScale);
                CollectionAssert.AreEqual(new[] { HapticPreset.Light }, haptics.Played);
            }
            finally { UiMotionSettings.Reduced = reduced; }
        }

        // ---------- Helpers ----------

        private static Vector3 HunterScale => One<EnemyController>().GetComponentInChildren<Animator>().transform.localScale;

        private static List<LaneClash> ListenToClashes()
        {
            var clashes = new List<LaneClash>();
            ((ILaneClashSource)One<RunController>()).LaneClashed += clashes.Add;
            return clashes;
        }

        /// <summary>The Hunter on the left of a wolf in the middle, with its brain off so only the test moves it.</summary>
        private IEnumerator HunterBesideTheWolf()
        {
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 10f);
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);   // it may be stepping aside
            One<EnemyAI>().enabled = false;
            One<EnemyController>().SelfLaneMover.SnapToLane(0);
            Player.SnapToLane(1);
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);   // the snap can be undone, and then it runs there
            Assert.AreEqual(-Player.LaneWidth, One<EnemyController>().transform.position.x, 0.05f, "The Hunter is not in its lane.");
        }

        private static Vector3 WolfScale => One<PlayerController>().GetComponentInChildren<Animator>().transform.localScale;

        private static CanvasGroup Flash => All<CanvasGroup>().Single(g => g.name == "CrashFlash");

        /// <summary>Read from the Cinemachine noise, by name so the tests need no reference to Cinemachine.</summary>
        private static float ShakeAmplitude
            => new SerializedObject(One<CameraShaker>().GetComponent("CinemachineBasicMultiChannelPerlin")).FindProperty("AmplitudeGain").floatValue;

        private static IFovKick FovKick => One<SpeedCameraFov>();

        /// <summary>What the player sees: Cinemachine has the last word on the camera.</summary>
        private static float Fov => Camera.main.fieldOfView;

        /// <summary>Degrees. A shake turns less than Quaternion.Angle can tell.</summary>
        private static float CameraTurn(Vector3 from)
        {
            var now = Camera.main.transform.eulerAngles;
            return Mathf.Abs(Mathf.DeltaAngle(from.x, now.x)) + Mathf.Abs(Mathf.DeltaAngle(from.y, now.y));
        }

        private static float Furthest(float a, float b) => Mathf.Abs(b) > Mathf.Abs(a) ? b : a;

        /// <summary>Builds these structures in the den, one in each slot.</summary>
        private void Build(params string[] entryIds)
        {
            for (int i = 0; i < entryIds.Length; i++) Asset<DenPlacementData>().PlaceAt($"Slot{i + 1}", entryIds[i]);
        }

        private IEnumerator Reload()
        {
            GameDataService._instance.SaveAll();   // the scene loads the file when it wakes
            yield return Load(FirstScene);
        }

        private static IEnumerator InEnglish(IEnumerator steps)
        {
            var language = LocalizationSettings.SelectedLocale;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
            try { while (steps.MoveNext()) yield return steps.Current; }
            finally { LocalizationSettings.SelectedLocale = language; }
        }

        private static string[] ShownMissions()
        {
            var rows = Navigator.Current.GetComponentsInChildren<MissionRowView>();
            CollectionAssert.IsEmpty(rows.SelectMany(r => r.GetComponentsInChildren<Graphic>(true)).Where(g => g.raycastTarget).Select(g => g.name));
            return rows.Select(row =>
            {
                string text = string.Join(" ", row.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
                return row.transform.Find("Tick").gameObject.activeSelf ? text + " (done)" : text;
            }).ToArray();
        }

        private static MissionBoard Missions => One<MissionTracker>().Board;

        private static int MissionCount(string id) => Missions.Current.Single(m => m.mission.id == id).count;

        private void GiveMissions(params string[] ids)
            => Asset<MissionProgressData>().active = ids.Select(id => new MissionProgressData.Active { id = id }).ToList();

        private IEnumerator WaitOnATrackWithoutCoins(Func<bool> condition, float seconds)
            => WaitOnAnEmptyTrack(() =>
            {
                foreach (var coin in All<CoinCollectible>()) coin.GetComponent<Collider>().enabled = false;
                return condition();
            }, seconds);

        private static IHowlState Howl => One<HowlController>();

        /// <summary>Announces an act as the tracker does, without waiting for the scene to give one.</summary>
        private static void RaiseAct(RiskAct act)
        {
            var acted = typeof(RiskTracker).GetField(nameof(RiskTracker.Acted), BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action<RiskAct, int>)acted.GetValue(One<RiskTracker>())).Invoke(act, 0);
        }

        private static void SetHowlSeconds(float seconds)
        {
            var howl = new SerializedObject(One<HowlController>());
            howl.FindProperty("settings.howlSeconds").floatValue = seconds;
            howl.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CoinCollectible SpawnCoin(int lane, float ahead, Transform parent = null)
        {
            var wolf = One<PlayerController>().transform.position;
            var position = new Vector3((lane - 1) * Player.LaneWidth, wolf.y, wolf.z + ahead);
            return One<CoinFactory>().Spawn(position, Quaternion.identity, parent ? parent : One<ChunkRoot>().transform);
        }

        private static void StartHowl()
        {
            for (int i = 0; i < 4; i++) RaiseAct(RiskAct.HunterCrash);
            Assert.IsTrue(Howl.IsHowling, "A full bar did not howl.");
        }

        private static TMP_Text RiskText => One<RiskPopupUI>().GetComponentInChildren<TMP_Text>(true);

        private static float RiskScale => One<RiskPopupUI>().GetComponentInChildren<TMP_Text>(true).transform.localScale.x;

        private IEnumerator JumpAHazard()
        {
            SpawnAhead(0.3f);
            One<PlayerController>().Jump();
            yield return WaitOnAnEmptyTrack(() => RiskText.isActiveAndEnabled, 2f);
            Assert.IsTrue(RiskText.isActiveAndEnabled, "The act showed no text.");
        }

        private static GameObject HunterArrows => (GameObject)new SerializedObject(One<EnemyAI>()).FindProperty("Arrows").objectReferenceValue;

        private static ILaneMover Player => One<PlayerController>().GetComponent<ILaneMover>();

        private static List<(RiskAct, int)> ListenToActs()
        {
            var acts = new List<(RiskAct, int)>();
            One<RiskTracker>().Acted += (act, points) => acts.Add((act, points));
            return acts;
        }

        private readonly HashSet<ObstacleHazard> _ours = new();

        /// <summary>A hazard in the player's lane that hits in these seconds, at a speed where a jump clears it.</summary>
        private ObstacleHazard SpawnAhead(float seconds)
        {
            const float HalfHazard = 1f, HalfPlayer = 0.5f, Speed = 12f;
            One<GameSpeedController>().SetSpeed(Speed);
            var position = One<PlayerController>().transform.position;
            position.y = 0f;
            position.z += Speed * seconds + HalfHazard + HalfPlayer;
            var hazard = All<ObstacleFactory>().First().Spawn(One<ChunkRoot>().transform, position, Quaternion.identity);
            foreach (var c in hazard.GetComponentsInChildren<Collider>(true)) c.enabled = true;   // it may come from a cleared pool
            Physics.SyncTransforms();
            _ours.Add(hazard);
            return hazard;
        }

        /// <summary>Waits with every hazard of the track off, except the ones of the test.</summary>
        private IEnumerator WaitOnAnEmptyTrack(Func<bool> condition, float seconds)
        {
            for (float end = Time.time + seconds; !condition() && !_gameOver && Time.time < end;)   // game over stops the time
            {
                foreach (var hazard in All<ObstacleHazard>())
                    if (!_ours.Contains(hazard))
                        foreach (var c in hazard.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                yield return null;
            }
        }

        private static BiomeDefinition CurrentBiome => One<BiomeTracker>().Current;

        private IEnumerator RunIntoAnotherBiome()
        {
            StartRun();
            One<GameSpeedController>().SetSpeed(50f);
            yield return WaitOnAnEmptyTrack(() => CurrentBiome, 5f);
            var first = CurrentBiome;
            Assert.IsTrue(first, "The first biome is unknown.");

            yield return WaitOnAnEmptyTrack(() => CurrentBiome != first, 20f);
            Assert.AreNotSame(first, CurrentBiome, "The run never left the first biome.");
        }

        private static bool Shows(BiomeAtmosphere expected)
        {
            var sky = RenderSettings.skybox;
            var sun = RenderSettings.sun;
            return Near(expected.fogColor, RenderSettings.fogColor) && Near(expected.fogDensity, RenderSettings.fogDensity)
                && Near(expected.ambientColor, RenderSettings.ambientLight)
                && Near(expected.sunColor, sun.color) && Near(expected.sunIntensity, sun.intensity)
                && Near(expected.skyTint, sky.GetColor("_Tint")) && Near(expected.skyExposure, sky.GetFloat("_Exposure"))
                && Near(expected.mountainColor, MountainColor) && Near(expected.mountainColor.a, MountainColor.a);
        }

        private static SpriteRenderer Mountains => All<SpriteRenderer>().Single(s => s.name == "MountainsBackground");

        private static Color MountainColor => Mountains.color * Mountains.sharedMaterial.GetColor("_Color");

        private static bool Near(Color a, Color b) => Near(a.r, b.r) && Near(a.g, b.g) && Near(a.b, b.b);

        private static bool Near(float a, float b) => Mathf.Abs(a - b) < 1e-4f;   // densities are a few thousandths

        /// <summary>Leaves the Hunter in the middle, with its arrow already locked to the right.</summary>
        private IEnumerator HunterChasesToTheRight()
        {
            yield return WaitOnAnEmptyTrack(() => One<EnemyController>(), 10f);
            yield return WaitOnAnEmptyTrack(() => false, 0.5f);   // it may be stepping aside
            One<EnemyController>().SelfLaneMover.SnapToLane(1);
            Player.SnapToLane(2);

            yield return WaitOnAnEmptyTrack(() => HunterArrows.activeInHierarchy, 5f);
            Assert.IsTrue(HunterArrows.activeInHierarchy, "The Hunter did not chase.");
        }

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
