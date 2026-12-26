#if UNITY_EDITOR   // reads the data assets through AssetDatabase
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
using UnityEngine.TestTools;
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

            var panel = (GameObject)new SerializedObject(One<SimpleGameMenus>()).FindProperty("gameOverPanel").objectReferenceValue;
            yield return WaitFor(() => panel.activeInHierarchy, 5f);

            Assert.IsTrue(panel.activeInHierarchy);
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

        // ---------- Helpers ----------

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
