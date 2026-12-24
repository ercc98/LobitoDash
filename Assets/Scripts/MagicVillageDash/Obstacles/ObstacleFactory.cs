using UnityEngine;
using ErccDev.Foundation.Core.Factories;
using MagicVillageDash.World;

namespace MagicVillageDash.Obstacles
{
    /// <summary>Pooled obstacle spawner. Recycles when obstacle signals Hit.</summary>
    public sealed class ObstacleFactory : Factory<ObstacleHazard>
    {

        protected override void Awake()
        {
            base.Awake();          // ensures WarmPool()
        }

        public ObstacleHazard Spawn(Transform parent, Vector3 position, Quaternion rotation, bool worldSpace = true)
        {
            var obs = base.Spawn(position, rotation);
            obs.transform.SetParent(parent, worldSpace);
            
            var chunk = parent.GetComponentInParent<ChunkRoot>();
            obs.Owner = chunk;
            obs.Source = this;
            if (chunk) chunk.Register(obs);

            obs.Hit += OnHandleHit;
            return obs;
        }

        public ObstacleHazard Spawn(Transform parent)
            => Spawn(parent, parent.position, parent.rotation, true);

        public override void Recycle(ObstacleHazard instance)
        {
            if (!instance) return;

            // Chunks hold hazards from several factories but know only one: send each back to its own pool.
            if (instance.Source && instance.Source != this)
            {
                instance.Source.Recycle(instance);
                return;
            }

            instance.Hit -= OnHandleHit;

            var chunk = instance.Owner;
            if (chunk) chunk.Unregister(instance);
            instance.Owner = null;

            instance.transform.SetParent(transform, false);
            base.Recycle(instance);
        }

        void OnHandleHit(ObstacleHazard obs)
        {
            Recycle(obs);            
        }
    }
}