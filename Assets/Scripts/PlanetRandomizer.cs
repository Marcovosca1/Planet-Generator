using UnityEngine;

public class PlanetRandomizer : MonoBehaviour
{
    [Header("Planet Reference")]
    public Planet planet;

    [Header("Current Seed")]
    public int currentSeed;

    // How many PlayerPrefs save slots are available (shown in the editor)
    public const int SaveSlotCount = 5;

    public event System.Action<int> OnPlanetRandomized;

    void Awake()
    {
        if (planet == null)
            planet = GetComponent<Planet>();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void RandomizePlanet()
    {
        ApplySeedAndGenerate(Random.Range(1, int.MaxValue));
    }

    public void ApplyCurrentSeed()
    {
        ApplySeedAndGenerate(currentSeed);
    }

    public void SaveToSlot(int slot)
    {
        PlayerPrefs.SetInt(SlotKey(slot), currentSeed);
        PlayerPrefs.Save();
    }

    public void LoadFromSlot(int slot)
    {
        if (PlayerPrefs.HasKey(SlotKey(slot)))
            ApplySeedAndGenerate(PlayerPrefs.GetInt(SlotKey(slot)));
    }

    public bool SlotIsOccupied(int slot) => PlayerPrefs.HasKey(SlotKey(slot));
    public int GetSlotSeed(int slot)     => PlayerPrefs.GetInt(SlotKey(slot), 0);

    public void ClearSlot(int slot)
    {
        PlayerPrefs.DeleteKey(SlotKey(slot));
        PlayerPrefs.Save();
    }

    // ── Core ──────────────────────────────────────────────────────────────────

    void ApplySeedAndGenerate(int seed)
    {
        currentSeed = seed;

        // Seed Unity's PRNG so every Random call below is deterministic
        Random.InitState(seed);

        planet.shapeSettings.seed = seed;
        RandomizeShape(planet.shapeSettings);
        RandomizeColors(planet.colorSettings);

        planet.GeneratePlanet();
        OnPlanetRandomized?.Invoke(seed);

        Debug.Log($"[PlanetRandomizer] Seed {seed} applied.");
    }

    // ── Shape ─────────────────────────────────────────────────────────────────

    void RandomizeShape(ShapeSettings shape)
    {
        // Iterate layers in a fixed order so the same seed always produces the
        // same parameter sequence regardless of which layer is active.
        foreach (var layer in shape.noiseLayers)
        {
            NoiseSettings ns = layer.noiseSettings;

            if (ns.filterType == NoiseSettings.FilterType.Simple)
                RandomizeSimpleNoise(ns.simpleNoiseSettings);
            else
                RandomizeRigidNoise(ns.rigidNoiseSettings);
        }
    }

    void RandomizeSimpleNoise(NoiseSettings.SimpleNoiseSettings s)
    {
        s.strength      = Random.Range(0.05f, 0.45f);
        s.numLayers     = Random.Range(1, 7);
        s.baseRoughness = Random.Range(0.5f,  2.5f);
        s.roughness     = Random.Range(1.5f,  4.0f);
        s.persistence   = Random.Range(0.3f,  0.65f);
        s.minValue      = Random.Range(0.8f,  1.5f);
        s.centre        = new Vector3(Random.Range(-10f, 10f),
                                      Random.Range(-10f, 10f),
                                      Random.Range(-10f, 10f));
    }

    void RandomizeRigidNoise(NoiseSettings.RigidNoiseSettings s)
    {
        RandomizeSimpleNoise(s); // inherits all base fields
        s.weightMultiplier = Random.Range(0.3f, 1.0f);
    }

    // ── Colors ────────────────────────────────────────────────────────────────

    void RandomizeColors(ColorSettings colors)
    {
        RandomizeOcean(colors);

        foreach (var biome in colors.biomeColorSettings.biomes)
            RandomizeBiome(biome);
    }

    void RandomizeOcean(ColorSettings colors)
    {
        // Ocean: pick a base hue in the blue/teal/purple range and make two tones
        float hue   = Random.Range(0.50f, 0.75f);
        float sat   = Random.Range(0.60f, 0.90f);
        Color deep  = Color.HSVToRGB(hue, sat, Random.Range(0.15f, 0.40f));
        Color shallow = Color.HSVToRGB(hue, sat * 0.7f, Random.Range(0.45f, 0.70f));
        SetTwoKeyGradient(colors.oceanColor, deep, shallow);
    }

    void RandomizeBiome(ColorSettings.BiomeColorSettings.Biome biome)
    {
        biome.tint        = Random.ColorHSV(0f, 1f, 0.25f, 0.65f, 0.25f, 0.75f);
        biome.tintPercent = Random.Range(0.10f, 0.45f);
    }

    static void SetTwoKeyGradient(Gradient g, Color start, Color end)
    {
        g.SetKeys(
            new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
            new[] { new GradientAlphaKey(1f, 0f),    new GradientAlphaKey(1f, 1f) }
        );
    }

    static string SlotKey(int slot) => $"PlanetSeed_Slot{slot}";
}
