using UnityEngine;

namespace MagicVillageDash.World.Biomes
{
    /// <summary>Blends sky, fog, light and mountains to those of the biome the player enters.</summary>
    public sealed class BiomeAtmosphereController : MonoBehaviour
    {
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Exposure = Shader.PropertyToID("_Exposure");
        private static readonly int MountainTint = Shader.PropertyToID("_Color");

        [SerializeField] private MonoBehaviour currentBiomeProvider; // ICurrentBiome
        [SerializeField] private Light sun;
        [Tooltip("The backdrop. It takes no fog, so its color has to follow the biome.")]
        [SerializeField] private SpriteRenderer mountains;
        [Tooltip("Game time, so a blend stops with the pause.")]
        [SerializeField, Min(0f)] private float blendSeconds = 3f;

        private ICurrentBiome currentBiome;
        private AtmosphereBlend blend;   // null until the first biome is known
        private Material sky;
        private Material backdrop;

        private void Awake()
        {
            currentBiome = currentBiomeProvider as ICurrentBiome;
            if (currentBiome == null)
                Debug.LogError($"{nameof(BiomeAtmosphereController)}: currentBiomeProvider must implement ICurrentBiome.");

            // Copies: the assets must not change.
            if (RenderSettings.skybox != null) RenderSettings.skybox = sky = new Material(RenderSettings.skybox);
            if (mountains != null) mountains.sharedMaterial = backdrop = new Material(mountains.sharedMaterial);
        }

        private void OnEnable()
        {
            if (currentBiome == null) return;
            currentBiome.Changed += Enter;
            if (currentBiome.Current != null) Enter(currentBiome.Current);
        }

        private void OnDisable()
        {
            if (currentBiome != null) currentBiome.Changed -= Enter;
        }

        private void OnDestroy()
        {
            if (sky != null) Destroy(sky);
            if (backdrop != null) Destroy(backdrop);
        }

        private void Update()
        {
            if (blend == null || !blend.IsBlending) return;
            blend.Step(Time.deltaTime);
            Apply(blend.Current);
        }

        private void Enter(BiomeDefinition biome)
        {
            if (blend != null)
            {
                blend.Begin(biome.atmosphere, blendSeconds);
                if (blend.IsBlending) return;   // Update applies it
            }
            else blend = new AtmosphereBlend(biome.atmosphere);   // the run starts in it, nothing to blend from

            Apply(blend.Current);
        }

        private void Apply(BiomeAtmosphere atmosphere)
        {
            RenderSettings.fogColor = atmosphere.fogColor;
            RenderSettings.fogDensity = atmosphere.fogDensity;
            RenderSettings.ambientLight = atmosphere.ambientColor;

            if (sun != null)
            {
                sun.color = atmosphere.sunColor;
                sun.intensity = atmosphere.sunIntensity;
            }

            // Not the color of the sprite, which some renderers cut at 1.
            if (backdrop != null) backdrop.SetColor(MountainTint, atmosphere.mountainColor);

            if (sky == null) return;
            sky.SetColor(Tint, atmosphere.skyTint);
            sky.SetFloat(Exposure, atmosphere.skyExposure);
        }
    }
}
