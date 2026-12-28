using System.Collections.Generic;
using System.Linq;
using MagicVillageDash.Data;
using MagicVillageDash.Missions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class MissionBoardTests
    {
        private MissionCatalog _catalog;
        private MissionProgressData _data;
        private MissionBoard _board;
        private readonly List<string> _completed = new();

        [SetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<MissionCatalog>("Assets/Settings/Missions/MissionCatalog.asset");
            _data = ScriptableObject.CreateInstance<MissionProgressData>();
            _completed.Clear();
            Open();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_data);

        [Test]
        public void FirstRun_GivesTheFirstThree()
        {
            CollectionAssert.AreEqual(new[] { "close_5", "coins_100", "crash_3" }, Ids);   // the start screen shows them before any run

            _board.StartRun();
            CollectionAssert.AreEqual(new[] { "close_5", "coins_100", "crash_3" }, Ids);
        }

        [Test]
        public void TotalsStayBetweenRuns_AndRunCountsDoNot()
        {
            _board.StartRun();
            _board.Add(MissionKind.CloseCalls, 2);
            _board.Report(MissionKind.Coins, 40);
            CollectionAssert.AreEqual(new[] { 2, 40, 0 }, Counts);

            _board.StartRun();
            CollectionAssert.AreEqual(new[] { 2, 0, 0 }, Counts);
        }

        // The game saves when it closes, in the middle of a run too.
        [Test]
        public void ReopeningTheGame_KeepsTotalsAndTicksButNotRunCounts()
        {
            Give("close_5", "coins_100", "distance_200");
            _board.Add(MissionKind.CloseCalls, 5);
            _board.Report(MissionKind.Coins, 40);
            _board.Report(MissionKind.Distance, 200);

            Open();

            CollectionAssert.AreEqual(new[] { 5, 0, 200 }, Counts);
            CollectionAssert.AreEqual(new[] { true, false, true }, _board.Current.Select(m => m.done));
        }

        [Test]
        public void Completing_StaysTickedUntilTheNextRun()
        {
            _board.StartRun();
            _board.Report(MissionKind.Coins, 100);
            _board.Report(MissionKind.Coins, 250);

            Assert.AreEqual(1, _data.completed);
            CollectionAssert.AreEqual(new[] { "coins_100" }, _completed);
            Assert.AreEqual(100, Counts[1]);
            Assert.IsTrue(_board.Current.ElementAt(1).done);

            _board.StartRun();
            CollectionAssert.AreEqual(new[] { "close_5", "howl_1", "crash_3" }, Ids);
            Assert.IsFalse(_board.Current.ElementAt(1).done);
            Assert.AreEqual(0, Counts[1]);
        }

        [Test]
        public void AMeasure_KeepsItsHighestValue()
        {
            _board.Report(MissionKind.Coins, 40);
            _board.Report(MissionKind.Coins, 10);

            Assert.AreEqual(40, Counts[1]);
        }

        [Test]
        public void Catalog_StartsOverWithoutRepeatingAnActiveOne()
        {
            var given = new HashSet<string>(Ids);
            for (int i = 0; i < 30; i++)
            {
                _board.Report(MissionKind.Coins, 1000);
                _board.Report(MissionKind.Distance, 1000);
                _board.Report(MissionKind.DistanceWithoutCoins, 1000);
                foreach (var kind in new[] { MissionKind.CloseCalls, MissionKind.Jukes, MissionKind.Howls, MissionKind.Smashes })
                    _board.Add(kind, 100);   // crash_3 never ends
                _board.StartRun();

                CollectionAssert.AllItemsAreUnique(Ids);
                Assert.AreEqual(MissionBoard.Slots, Ids.Length);
                given.UnionWith(Ids);
            }

            Assert.AreEqual("crash_3", Ids[2]);
            Assert.AreEqual(_catalog.Missions.Count, given.Count);
            Assert.Greater(_data.completed, _catalog.Missions.Count);
        }

        [Test]
        public void UnknownSavedId_IsReplaced()
        {
            _data.active = new List<MissionProgressData.Active>
            {
                new() { id = "close_5", count = 3 }, new() { id = "gone", count = 9 }, new() { id = null }
            };
            _data.nextIndex = -7;

            Open();

            Assert.AreEqual(3, Ids.Length);
            CollectionAssert.IsSubsetOf(Ids, _catalog.Missions.Select(m => m.id));
            CollectionAssert.AllItemsAreUnique(Ids);
            Assert.AreEqual("close_5", Ids[0]);
            CollectionAssert.AreEqual(new[] { 3, 0, 0 }, Counts);
        }

        [Test]
        public void TwoMissionsOfOneKind_BothComplete()
        {
            Give("close_5", "close_run_5", "crash_3");
            int whenFirstAnnounced = 0;
            _board.Completed += _ => { if (whenFirstAnnounced == 0) whenFirstAnnounced = _data.completed; };

            _board.Add(MissionKind.CloseCalls, 5);

            CollectionAssert.AreEqual(new[] { "close_5", "close_run_5" }, _completed);
            Assert.AreEqual(2, _data.completed);
            Assert.AreEqual(2, whenFirstAnnounced, "A save made on the first one would lose the second.");
        }

        // Saves are loaded over the data after the board is built.
        [Test]
        public void ReloadedData_IsReadAgain()
        {
            var saved = JsonUtility.ToJson(_data);
            _board.Add(MissionKind.CloseCalls, 2);

            JsonUtility.FromJsonOverwrite(saved, _data);

            Assert.AreEqual(0, Counts[0]);
        }

        [Test]
        public void Catalog_MatchesTheDesign()
        {
            CollectionAssert.AreEqual(new[]
            {
                "close_5 CloseCalls True 5", "coins_100 Coins False 100", "crash_3 HunterCrashes True 3", "howl_1 Howls False 1",
                "distance_200 Distance False 200", "juke_3 Jukes False 3", "smash_10 Smashes True 10", "nocoins_50 DistanceWithoutCoins False 50",
                "close_run_5 CloseCalls False 5", "howl_run_3 Howls False 3", "crash_run_3 HunterCrashes False 3", "distance_500 Distance False 500"
            }, _catalog.Missions.Select(m => $"{m.id} {m.kind} {m.total} {m.target}"));
            CollectionAssert.AllItemsAreUnique(_catalog.Missions.Select(m => m.text));
            Assert.IsTrue(_catalog.Missions.All(m => !string.IsNullOrWhiteSpace(m.text)));
        }

        // ---------- Helpers ----------

        private string[] Ids => _board.Current.Select(m => m.mission.id).ToArray();

        private int[] Counts => _board.Current.Select(m => m.count).ToArray();

        private void Open()
        {
            _board = new MissionBoard(_catalog, _data);
            _board.Completed += mission => _completed.Add(mission.id);
        }

        private void Give(params string[] ids)
        {
            _data.active = ids.Select(id => new MissionProgressData.Active { id = id }).ToList();
            Open();
        }
    }
}
