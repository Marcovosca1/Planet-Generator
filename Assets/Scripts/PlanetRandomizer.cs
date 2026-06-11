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

    // Captures every current setting value (not just the seed) and writes it
    // to [Project]/SavedPlanets/<name>.json.
    public void SaveCurrentState(string planetName)
    {
        var data = PlanetSaveManager.Capture(
            planetName, currentSeed,
            planet.shapeSettings, planet.colorSettings,
            planet.atmosphereSettings, planet.cloudSettings,
            planet.vegetationSettings);
        PlanetSaveManager.Save(data);
        Debug.Log($"[PlanetRandomizer] Saved \"{planetName}\" to {PlanetSaveManager.SaveDirectory}");
    }

    // Restores all settings from a previously saved snapshot and regenerates.
    public void LoadFromSave(PlanetSaveData data)
    {
        currentSeed = data.seed;
        PlanetSaveManager.Apply(data, planet.shapeSettings, planet.colorSettings,
                                planet.atmosphereSettings, planet.cloudSettings,
                                planet.vegetationSettings);
        planet.GeneratePlanet();
        OnPlanetRandomized?.Invoke(currentSeed);
        Debug.Log($"[PlanetRandomizer] Loaded \"{data.planetName}\"");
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

        // Clouds — randomize values but leave active unchanged.
        if (planet.cloudSettings != null)
            ApplyRandomClouds(planet.cloudSettings);

        // Vegetation — same: randomize numerical params, leave active unchanged.
        if (planet.vegetationSettings != null)
            ApplyRandomVegetation(planet.vegetationSettings);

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
        RandomizeBiomeSettings(colors.biomeColorSettings);
    }

    void RandomizeOcean(ColorSettings colors)
    {
        float hue     = Random.Range(0.50f, 0.75f);
        float sat     = Random.Range(0.60f, 0.90f);
        Color deep    = Color.HSVToRGB(hue, sat,        Random.Range(0.15f, 0.40f));
        Color shallow = Color.HSVToRGB(hue, sat * 0.7f, Random.Range(0.45f, 0.70f));
        SetTwoKeyGradient(colors.oceanColor, deep, shallow);
    }

    void RandomizeBiomeSettings(ColorSettings.BiomeColorSettings biomeSettings)
    {
        // Randomize biome boundary noise
        RandomizeSimpleNoise(biomeSettings.noise.simpleNoiseSettings);
        biomeSettings.noiseOffset   = Random.Range(-1.0f, 1.0f);
        biomeSettings.noiseStrength = Random.Range(0.0f,  0.4f);
        biomeSettings.blendAmount   = Random.Range(0.1f,  0.5f);

        // Randomize biome count (at least 1)
        int count = Random.Range(1, 5);
        var biomes = new ColorSettings.BiomeColorSettings.Biome[count];
        for (int i = 0; i < count; i++)
        {
            biomes[i] = new ColorSettings.BiomeColorSettings.Biome();
            // Spread startHeight evenly so biomes don't stack at the same latitude
            biomes[i].startHeight = i / (float)count;
            biomes[i].tintPercent = 0f;
            biomes[i].tint        = Color.white;
            biomes[i].gradient    = new Gradient();
            RandomizeBiomeGradient(biomes[i].gradient);
        }
        biomeSettings.biomes = biomes;
    }

    // Generates a terrain-style gradient: darker/more saturated at low elevation,
    // lighter at high elevation, with 2–4 color stops around a single random hue.
    void RandomizeBiomeGradient(Gradient g)
    {
        int numStops = Random.Range(2, 5);
        float baseHue = Random.Range(0f, 1f);
        float baseSat = Random.Range(0.35f, 0.80f);

        var colorKeys = new GradientColorKey[numStops];
        for (int i = 0; i < numStops; i++)
        {
            float t   = i / (float)(numStops - 1);
            // Hue drifts slightly across elevation for visual interest
            float hue = (baseHue + i * 0.04f) % 1f;
            // Saturation drops and brightness rises toward the peak (snow-like)
            float sat = Mathf.Lerp(baseSat, baseSat * 0.25f, t);
            float val = Mathf.Lerp(0.25f,   0.95f,           t);
            colorKeys[i] = new GradientColorKey(Color.HSVToRGB(hue, sat, val), t);
        }

        g.SetKeys(
            colorKeys,
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );
    }

    // ── Clouds ────────────────────────────────────────────────────────────────

    // Called by the editor "Randomize Clouds" button — always enables clouds too.
    public void RandomizeClouds()
    {
        if (planet == null || planet.cloudSettings == null) return;
        ApplyRandomClouds(planet.cloudSettings);
        planet.cloudSettings.active = true;
        planet.OnCloudSettingsUpdated();
    }

    void ApplyRandomClouds(CloudSettings c)
    {
        // Shell geometry — keep clouds close to the surface
        c.cloudLayerScale = Random.Range(1.01f, 1.06f);
        c.cloudLayerDepth = Random.Range(0.02f, 0.08f);

        // Density — threshold and multiplier trade off coverage vs sharpness
        c.densityThreshold  = Random.Range(0.25f, 0.65f);
        c.densityMultiplier = Random.Range(2f,    10f);

        // Lighting
        c.lightAbsorption    = Random.Range(0.3f,  2.5f);
        c.lightAbsorptionSun = Random.Range(0.5f,  5.0f);
        c.darknessThreshold  = Random.Range(0.05f, 0.35f);

        // Tint: mostly white with an occasional faint atmospheric hint of colour
        float tintAmt = Random.Range(0f, 0.25f);
        c.tint = Color.Lerp(Color.white,
                            Color.HSVToRGB(Random.Range(0f, 1f), 0.5f, 1f),
                            tintAmt);

        // Noise shape
        c.noiseScale     = Random.Range(2f, 15f);
        c.noiseOffset    = new Vector3(Random.Range(-50f, 50f),
                                       Random.Range(-50f, 50f),
                                       Random.Range(-50f, 50f));
        c.animationSpeed = Random.Range(0.01f, 0.07f);
        c.numWorleyCells = Random.Range(4, 15);
        c.noiseSeed      = Random.Range(0, int.MaxValue);
    }

    // ── Vegetation ────────────────────────────────────────────────────────────

    // Called by the editor "Randomize Vegetation" button — always enables vegetation too.
    public void RandomizeVegetation()
    {
        if (planet == null || planet.vegetationSettings == null) return;
        ApplyRandomVegetation(planet.vegetationSettings);
        planet.vegetationSettings.active = true;
        planet.OnVegetationSettingsUpdated();
    }

    void ApplyRandomVegetation(VegetationSettings v)
    {
        v.minElevation = Random.Range(0.02f, 0.15f);
        v.maxElevation = Random.Range(0.50f, 0.85f);

        if (v.biomeRules == null) return;
        foreach (var rule in v.biomeRules)
        {
            rule.density       = Random.Range(0.3f,  1.0f);
            float sMin         = Random.Range(0.6f,  1.0f);
            rule.scaleRange    = new Vector2(sMin, sMin + Random.Range(0.1f, 0.6f));
            rule.surfaceOffset = Random.Range(0f,    0.3f);
            rule.clusterCount  = Random.Range(5,     40);
            rule.clusterRadius = Random.Range(4f,    20f);
        }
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
