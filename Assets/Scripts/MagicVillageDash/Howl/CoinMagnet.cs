using MagicVillageDash.Collectibles;
using MagicVillageDash.World;
using UnityEngine;

namespace MagicVillageDash.Howl
{
    /// <summary>
    /// Pulls the coins near the player while howling. It only moves them: each one keeps its chunk and is collected by its own trigger.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class CoinMagnet : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour howlStateProvider;
        [SerializeField] private MonoBehaviour gameSpeedProvider;
        [SerializeField] private LayerMask coinMask = 1 << 7;
        [Tooltip("Speed of the coins, in world speeds. Above 1, so the ones already behind come back.")]
        [SerializeField, Min(1f)] private float pullSpeed = 2f;

        private const int MaxCoins = 64;   // in reach at once; the rest wait for the next step
        private readonly Collider[] near = new Collider[MaxCoins];

        private IHowlState howl;
        private IGameSpeedController gameSpeed;
        private CharacterController body;

        void Awake()
        {
            howl = howlStateProvider as IHowlState ?? FindAnyObjectByType<HowlController>(FindObjectsInactive.Exclude);
            gameSpeed = gameSpeedProvider as IGameSpeedController ?? FindAnyObjectByType<GameSpeedController>(FindObjectsInactive.Exclude);
            body = GetComponent<CharacterController>();
        }

        // In step with WorldMover, which moves the coins too.
        void FixedUpdate()
        {
            if (howl is not { IsHowling: true } || gameSpeed == null) return;

            Vector3 center = body.bounds.center;
            float step = gameSpeed.CurrentSpeed * pullSpeed * Time.deltaTime;
            int count = Physics.OverlapSphereNonAlloc(center, howl.Settings.magnetRadius, near, coinMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (near[i].TryGetComponent<CoinCollectible>(out var coin))
                    coin.transform.position = Vector3.MoveTowards(coin.transform.position, center, step);
        }
    }
}
