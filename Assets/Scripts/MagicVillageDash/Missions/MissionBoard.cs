using System;
using System.Collections.Generic;
using MagicVillageDash.Data;
using UnityEngine;

namespace MagicVillageDash.Missions
{
    /// <summary>
    /// The rules of the three active missions. It keeps nothing of its own: a save can be loaded over the data at any time.
    /// </summary>
    public sealed class MissionBoard
    {
        public const int Slots = 3;

        private readonly MissionCatalog catalog;
        private readonly MissionProgressData data;

        /// <summary>Raised once the data is up to date, also when one act completes several.</summary>
        public event Action<MissionDefinition> Completed;

        /// <summary>Fills the slots that are empty or hold an unknown mission. The run counts of an interrupted run are dropped.</summary>
        public MissionBoard(MissionCatalog catalog, MissionProgressData data)
        {
            this.catalog = catalog;
            this.data = data;
            Refresh(replaceDone: false);
        }

        /// <summary>The active missions. A count never passes its target.</summary>
        public IEnumerable<(MissionDefinition mission, int count, bool done)> Current
        {
            get
            {
                foreach (var slot in data.active)
                {
                    var mission = catalog.Find(slot.id);
                    if (mission != null) yield return (mission, Mathf.Min(slot.count, mission.target), slot.done);
                }
            }
        }

        /// <summary>Replaces the completed missions and starts the run counts over.</summary>
        public void StartRun() => Refresh(replaceDone: true);

        /// <summary>Counts something that happened.</summary>
        public void Add(MissionKind kind, int amount)
        {
            if (amount > 0) Advance(kind, count => count + amount);
        }

        /// <summary>Notes a measure of this run, such as its coins. The highest one counts.</summary>
        public void Report(MissionKind kind, int value) => Advance(kind, count => Mathf.Max(count, value));

        private void Advance(MissionKind kind, Func<int, int> next)
        {
            List<MissionDefinition> finished = null;
            for (int i = 0; i < data.active.Count; i++)
            {
                var slot = data.active[i];
                var mission = catalog.Find(slot.id);
                if (mission == null || slot.done || mission.kind != kind) continue;

                slot.count = Mathf.Min(next(slot.count), mission.target);
                slot.done = slot.count >= mission.target;
                data.active[i] = slot;
                if (slot.done) (finished ??= new()).Add(mission);
            }

            if (finished == null) return;
            data.completed += finished.Count;
            foreach (var mission in finished) Completed?.Invoke(mission);
        }

        private void Refresh(bool replaceDone)
        {
            if (data.active.Count > Slots) data.active.RemoveRange(Slots, data.active.Count - Slots);
            while (data.active.Count < Slots) data.active.Add(default);

            for (int i = 0; i < Slots; i++)
            {
                var slot = data.active[i];
                var mission = catalog.Find(slot.id);
                if (mission == null || (slot.done && replaceDone)) slot = new() { id = Next() };
                else if (!mission.total && !slot.done) slot.count = 0;
                data.active[i] = slot;
            }
        }

        /// <summary>The next mission of the catalog that is not active, or null if all of them are.</summary>
        private string Next()
        {
            int total = catalog.Missions.Count;
            for (int i = 0; i < total; i++)
            {
                int index = (int)Mathf.Repeat(data.nextIndex, total);
                data.nextIndex = (index + 1) % total;
                string id = catalog.Missions[index].id;
                if (!data.active.Exists(slot => slot.id == id)) return id;
            }
            return null;
        }
    }
}
