using UnityEngine;

namespace MagicVillageDash.World.Biomes
{
    /// <summary>Blends sky, fog and light to those of the biome the player enters.</summary>
    public sealed class BiomeAtmosphereController : MonoBehaviour
    {
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Exposure = Shader.PropertyToID("_Exposure");

        [SerializeField] private MonoBehaviour currentBiomeProvider; // ICurrentBiome
        [SerializeField] private Light sun;
        [Tooltip("Game time, so a blend stops with the pause.")]
        [SerializeField, Min(0f)] private float blendSeconds = 3f;

        private ICurrentBiome currentBiome;
        private AtmosphereBlend blend;   // null until the first biome is known
        private Material sky;

        private void Awake()
        {
            currentBiome = currentBiomeProvider as ICurrentBiome;
            if (currentBiome == null)
                Debug.LogError($"{nameof(BiomeAtmosphereController)}: currentBiomeProvider must implement ICurrentBiome.");

            if (RenderSettings.skybox == null) return;
            sky = new Material(RenderSettings.skybox);   // a copy: the asset must not change
            RenderSettings.skybox = sky;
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

            if (sky == null) return;
            sky.SetColor(Tint, atmosphere.skyTint);
            sky.SetFloat(Exposure, atmosphere.skyExposure);
        }
    }
}
