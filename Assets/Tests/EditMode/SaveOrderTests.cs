using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MagicVillageDash.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MagicVillageDash.Tests
{
    public sealed class SaveOrderTests
    {
        // Saves match by name + type, and older ones by position. Append new entries; never rename or reorder these.
        private static readonly string[] Shipped =
        {
            "PlayerProfileData:MagicVillageDash.Data.PlayerProfileData",
            "RunStatsData:MagicVillageDash.Data.RunStatsData",
            "SettingsData:MagicVillageDash.Data.SettingsData",
            "AchievementData:MagicVillageDash.Data.AchievementData",
            "CollectionProgressData:ErccDev.Foundation.Core.Collection.CollectionProgressData",
            "DenPlacementData:MagicVillageDash.Data.DenPlacementData",
            "MissionProgressData:MagicVillageDash.Data.MissionProgressData",
        };

        [Test]
        public void SavedObjects_KeepTheirNameTypeAndPosition()
        {
            var service = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GameDataService.prefab").GetComponent<GameDataService>();
            var build = typeof(GameDataService).GetMethod("BuildObjects", BindingFlags.Instance | BindingFlags.NonPublic);
            var objects = (List<ScriptableObject>)build.Invoke(service, null);

            CollectionAssert.AreEqual(Shipped, objects.Take(Shipped.Length).Select(o => $"{o.name}:{o.GetType().FullName}"));
        }
    }
}
