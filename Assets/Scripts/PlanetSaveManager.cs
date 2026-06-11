using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PlanetSaveManager
{
    // Saved next to the Assets folder so it survives reimports and can be
    // committed to version control if desired.
    public static string SaveDirectory =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "../SavedPlanets"));

    // ── File I/O ────────────────────────────────────────────────────────────

    public static void Save(PlanetSaveData data)
    {
        data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        Directory.CreateDirectory(SaveDirectory);
        string path = PathFor(data.planetName);
        File.WriteAllText(path, JsonUtility.ToJson(data, prettyPrint: true));
    }

    public static List<PlanetSaveData> LoadAll()
    {
        var list = new List<PlanetSaveData>();
        if (!Directory.Exists(SaveDirectory)) return list;

        foreach (string file in Directory.GetFiles(SaveDirectory, "*.json"))
        {
            try
            {
                var data = JsonUtility.FromJson<PlanetSaveData>(File.ReadAllText(file));
                if (data != null) list.Add(data);
            }
            catch { /* skip corrupt files */ }
        }

        list.Sort((a, b) => string.Compare(a.planetName, b.planetName,
                                           StringComparison.OrdinalIgnoreCase));
        return list;
    }

    public static void Delete(string planetName)
    {
        string path = PathFor(planetName);
        if (File.Exists(path)) File.Delete(path);
    }

    public static bool Exists(string planetName) => File.Exists(PathFor(planetName));

    static string PathFor(string name) =>
        Path.Combine(SaveDirectory, Sanitize(name) + ".json");

    static string Sanitize(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return string.IsNullOrWhiteSpace(name) ? "Unnamed_Planet" : name.Trim();
    }

    // ── Snapshot capture (settings → data) ─────────────────────────────────

    public static PlanetSaveData Capture(string planetName, int seed,
                                         ShapeSettings shape, ColorSettings colors,
                                         AtmosphereSettings atmosphere = null,
                                         CloudSettings clouds = null,
                                         VegetationSettings vegetation = null)
    {
        var data = new PlanetSaveData
        {
            planetName = planetName,
            seed       = seed,
            shape      = CaptureShape(shape),
            colors     = CaptureColors(colors),
            atmosphere = CaptureAtmosphere(atmosphere),
            clouds     = CaptureClouds(clouds),
            vegetation = CaptureVegetation(vegetation),
        };
        return data;
    }

    static CloudSaveData CaptureClouds(CloudSettings c)
    {
        if (c == null) return new CloudSaveData();
        return new CloudSaveData
        {
            active             = c.active,
            cloudLayerScale    = c.cloudLayerScale,
            cloudLayerDepth    = c.cloudLayerDepth,
            densityThreshold   = c.densityThreshold,
            densityMultiplier  = c.densityMultiplier,
            lightAbsorption    = c.lightAbsorption,
            lightAbsorptionSun = c.lightAbsorptionSun,
            darknessThreshold  = c.darknessThreshold,
            tintR              = c.tint.r,
            tintG              = c.tint.g,
            tintB              = c.tint.b,
            tintA              = c.tint.a,
            noiseScale         = c.noiseScale,
            noiseOffsetX       = c.noiseOffset.x,
            noiseOffsetY       = c.noiseOffset.y,
            noiseOffsetZ       = c.noiseOffset.z,
            animationSpeed     = c.animationSpeed,
            marchPoints        = c.marchPoints,
            lightMarchPoints   = c.lightMarchPoints,
            textureResolution  = c.textureResolution,
            numWorleyCells     = c.numWorleyCells,
            noiseSeed          = c.noiseSeed,
        };
    }

    static AtmosphereSaveData CaptureAtmosphere(AtmosphereSettings a)
    {
        if (a == null) return new AtmosphereSaveData();
        return new AtmosphereSaveData
        {
            atmosphereScale       = a.atmosphereScale,
            sunIntensity          = a.sunIntensity,
            densityFalloff        = a.densityFalloff,
            scatteringStrength    = a.scatteringStrength,
            wavelengthR           = a.wavelengths.x,
            wavelengthG           = a.wavelengths.y,
            wavelengthB           = a.wavelengths.z,
            mieScatteringStrength = a.mieScatteringStrength,
            mieG                  = a.mieG,
            inScatterPoints       = a.inScatterPoints,
            opticalDepthPoints    = a.opticalDepthPoints,
        };
    }

    static VegetationSaveData CaptureVegetation(VegetationSettings v)
    {
        if (v == null) return new VegetationSaveData();
        var d = new VegetationSaveData
        {
            active       = v.active,
            sampleCount  = v.sampleCount,
            minElevation = v.minElevation,
            maxElevation = v.maxElevation,
            nearDistance = v.nearDistance,
            farDistance  = v.farDistance,
        };
        if (v.biomeRules != null)
        {
            d.biomeRules = new BiomeRuleSaveData[v.biomeRules.Length];
            for (int i = 0; i < v.biomeRules.Length; i++)
            {
                var r = v.biomeRules[i];
                d.biomeRules[i] = new BiomeRuleSaveData
                {
                    biomeIndexMin = r.biomeIndexMin,
                    biomeIndexMax = r.biomeIndexMax,
                    density       = r.density,
                    scaleMin      = r.scaleRange.x,
                    scaleMax      = r.scaleRange.y,
                    surfaceOffset = r.surfaceOffset,
                    clusterCount  = r.clusterCount,
                    clusterRadius = r.clusterRadius,
                };
            }
        }
        return d;
    }

    static ShapeSaveData CaptureShape(ShapeSettings s)
    {
        var d = new ShapeSaveData
        {
            planetRadius = s.planetRadius,
            noiseSeed    = s.seed,
            noiseLayers  = new NoiseLayerSaveData[s.noiseLayers.Length],
        };
        for (int i = 0; i < s.noiseLayers.Length; i++)
            d.noiseLayers[i] = CaptureLayer(s.noiseLayers[i]);
        return d;
    }

    static NoiseLayerSaveData CaptureLayer(ShapeSettings.NoiseLayer layer)
    {
        var ns = layer.noiseSettings;
        bool isRigid = ns.filterType == NoiseSettings.FilterType.Rigid;
        NoiseSettings.SimpleNoiseSettings src = isRigid
            ? ns.rigidNoiseSettings
            : ns.simpleNoiseSettings;

        var d = new NoiseLayerSaveData
        {
            enabled            = layer.enabled,
            useFirstLayerAsMask = layer.useFirstLayerAsMask,
            filterType         = (int)ns.filterType,
            noise              = CaptureSimpleNoise(src),
            weightMultiplier   = isRigid ? ns.rigidNoiseSettings.weightMultiplier : 0f,
        };
        return d;
    }

    static SimpleNoiseSaveData CaptureSimpleNoise(NoiseSettings.SimpleNoiseSettings s) =>
        new SimpleNoiseSaveData
        {
            strength      = s.strength,
            numLayers     = s.numLayers,
            baseRoughness = s.baseRoughness,
            roughness     = s.roughness,
            persistence   = s.persistence,
            centreX       = s.centre.x,
            centreY       = s.centre.y,
            centreZ       = s.centre.z,
            minValue      = s.minValue,
        };

    static ColorSaveData CaptureColors(ColorSettings c) =>
        new ColorSaveData
        {
            oceanGradient = GradientSaveData.From(c.oceanColor),
            biomes        = CaptureBiomeSettings(c.biomeColorSettings),
        };

    static BiomeColorSaveData CaptureBiomeSettings(ColorSettings.BiomeColorSettings b)
    {
        var d = new BiomeColorSaveData
        {
            noise         = CaptureSimpleNoise(b.noise.simpleNoiseSettings),
            noiseOffset   = b.noiseOffset,
            noiseStrength = b.noiseStrength,
            blendAmount   = b.blendAmount,
            biomes        = new BiomeSaveData[b.biomes.Length],
        };
        for (int i = 0; i < b.biomes.Length; i++)
            d.biomes[i] = CaptureBiome(b.biomes[i]);
        return d;
    }

    static BiomeSaveData CaptureBiome(ColorSettings.BiomeColorSettings.Biome b) =>
        new BiomeSaveData
        {
            gradient    = GradientSaveData.From(b.gradient ?? new Gradient()),
            tintR       = b.tint.r,
            tintG       = b.tint.g,
            tintB       = b.tint.b,
            tintA       = b.tint.a,
            startHeight = b.startHeight,
            tintPercent = b.tintPercent,
        };

    // ── Snapshot apply (data → settings) ────────────────────────────────────

    public static void Apply(PlanetSaveData data, ShapeSettings shape, ColorSettings colors,
                             AtmosphereSettings atmosphere = null, CloudSettings clouds = null,
                             VegetationSettings vegetation = null)
    {
        ApplyShape(data.shape, shape);
        ApplyColors(data.colors, colors);
        if (atmosphere != null && data.atmosphere != null)
            ApplyAtmosphere(data.atmosphere, atmosphere);
        if (clouds != null && data.clouds != null)
            ApplyClouds(data.clouds, clouds);
        if (vegetation != null && data.vegetation != null)
            ApplyVegetation(data.vegetation, vegetation);
    }

    static void ApplyVegetation(VegetationSaveData d, VegetationSettings v)
    {
        v.active       = d.active;
        v.sampleCount  = d.sampleCount;
        v.minElevation = d.minElevation;
        v.maxElevation = d.maxElevation;
        v.nearDistance = d.nearDistance;
        v.farDistance  = d.farDistance;

        if (d.biomeRules == null) return;
        int count = Mathf.Min(d.biomeRules.Length, v.biomeRules?.Length ?? 0);
        for (int i = 0; i < count; i++)
        {
            var src = d.biomeRules[i];
            var dst = v.biomeRules[i];
            dst.biomeIndexMin = src.biomeIndexMin;
            dst.biomeIndexMax = src.biomeIndexMax;
            dst.density       = src.density;
            dst.scaleRange    = new UnityEngine.Vector2(src.scaleMin, src.scaleMax);
            dst.surfaceOffset = src.surfaceOffset;
            dst.clusterCount  = src.clusterCount;
            dst.clusterRadius = src.clusterRadius;
        }
    }

    static void ApplyClouds(CloudSaveData d, CloudSettings c)
    {
        c.active             = d.active;
        c.cloudLayerScale    = d.cloudLayerScale;
        c.cloudLayerDepth    = d.cloudLayerDepth;
        c.densityThreshold   = d.densityThreshold;
        c.densityMultiplier  = d.densityMultiplier;
        c.lightAbsorption    = d.lightAbsorption;
        c.lightAbsorptionSun = d.lightAbsorptionSun;
        c.darknessThreshold  = d.darknessThreshold;
        c.tint               = new Color(d.tintR, d.tintG, d.tintB, d.tintA);
        c.noiseScale         = d.noiseScale;
        c.noiseOffset        = new Vector3(d.noiseOffsetX, d.noiseOffsetY, d.noiseOffsetZ);
        c.animationSpeed     = d.animationSpeed;
        c.marchPoints        = d.marchPoints;
        c.lightMarchPoints   = d.lightMarchPoints;
        c.textureResolution  = d.textureResolution;
        c.numWorleyCells     = d.numWorleyCells;
        c.noiseSeed          = d.noiseSeed;
    }

    static void ApplyAtmosphere(AtmosphereSaveData d, AtmosphereSettings a)
    {
        a.atmosphereScale       = d.atmosphereScale;
        a.sunIntensity          = d.sunIntensity;
        a.densityFalloff        = d.densityFalloff;
        a.scatteringStrength    = d.scatteringStrength;
        a.wavelengths           = new Vector3(d.wavelengthR, d.wavelengthG, d.wavelengthB);
        a.mieScatteringStrength = d.mieScatteringStrength;
        a.mieG                  = d.mieG;
        a.inScatterPoints       = d.inScatterPoints;
        a.opticalDepthPoints    = d.opticalDepthPoints;
    }

    static void ApplyShape(ShapeSaveData d, ShapeSettings s)
    {
        s.planetRadius = d.planetRadius;
        s.seed         = d.noiseSeed;

        int count = Mathf.Min(d.noiseLayers.Length, s.noiseLayers.Length);
        for (int i = 0; i < count; i++)
            ApplyLayer(d.noiseLayers[i], s.noiseLayers[i]);
    }

    static void ApplyLayer(NoiseLayerSaveData d, ShapeSettings.NoiseLayer layer)
    {
        layer.enabled             = d.enabled;
        layer.useFirstLayerAsMask = d.useFirstLayerAsMask;

        var ns = layer.noiseSettings;
        ns.filterType = (NoiseSettings.FilterType)d.filterType;

        ApplySimpleNoise(d.noise, ns.simpleNoiseSettings);
        if (ns.filterType == NoiseSettings.FilterType.Rigid)
        {
            ApplySimpleNoise(d.noise, ns.rigidNoiseSettings);
            ns.rigidNoiseSettings.weightMultiplier = d.weightMultiplier;
        }
    }

    static void ApplySimpleNoise(SimpleNoiseSaveData d, NoiseSettings.SimpleNoiseSettings s)
    {
        s.strength      = d.strength;
        s.numLayers     = d.numLayers;
        s.baseRoughness = d.baseRoughness;
        s.roughness     = d.roughness;
        s.persistence   = d.persistence;
        s.centre        = new Vector3(d.centreX, d.centreY, d.centreZ);
        s.minValue      = d.minValue;
    }

    static void ApplyColors(ColorSaveData d, ColorSettings c)
    {
        d.oceanGradient.ApplyTo(c.oceanColor);
        ApplyBiomeSettings(d.biomes, c.biomeColorSettings);
    }

    static void ApplyBiomeSettings(BiomeColorSaveData d, ColorSettings.BiomeColorSettings b)
    {
        ApplySimpleNoise(d.noise, b.noise.simpleNoiseSettings);
        b.noiseOffset   = d.noiseOffset;
        b.noiseStrength = d.noiseStrength;
        b.blendAmount   = d.blendAmount;

        var biomes = new ColorSettings.BiomeColorSettings.Biome[d.biomes.Length];
        for (int i = 0; i < d.biomes.Length; i++)
            biomes[i] = ApplyBiome(d.biomes[i]);
        b.biomes = biomes;
    }

    static ColorSettings.BiomeColorSettings.Biome ApplyBiome(BiomeSaveData d)
    {
        var biome = new ColorSettings.BiomeColorSettings.Biome
        {
            gradient    = new Gradient(),
            tint        = new Color(d.tintR, d.tintG, d.tintB, d.tintA),
            startHeight = d.startHeight,
            tintPercent = d.tintPercent,
        };
        d.gradient.ApplyTo(biome.gradient);
        return biome;
    }
}
