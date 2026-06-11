using System;
using UnityEngine;

// Top-level snapshot written to / read from JSON.
[Serializable]
public class PlanetSaveData
{
    public string planetName = "Unnamed Planet";
    public int    seed;
    public string savedAt;          // human-readable timestamp

    public ShapeSaveData       shape      = new ShapeSaveData();
    public ColorSaveData       colors     = new ColorSaveData();
    public AtmosphereSaveData  atmosphere = new AtmosphereSaveData();
    public CloudSaveData       clouds     = new CloudSaveData();
    public VegetationSaveData  vegetation = new VegetationSaveData();
}

// ── Shape ──────────────────────────────────────────────────────────────────

[Serializable]
public class ShapeSaveData
{
    public float planetRadius;
    public int   noiseSeed;
    public NoiseLayerSaveData[] noiseLayers;
}

[Serializable]
public class NoiseLayerSaveData
{
    public bool enabled;
    public bool useFirstLayerAsMask;
    public int  filterType;          // 0 = Simple, 1 = Rigid
    public SimpleNoiseSaveData noise = new SimpleNoiseSaveData();
    public float weightMultiplier;   // Rigid only
}

[Serializable]
public class SimpleNoiseSaveData
{
    public float strength;
    public int   numLayers;
    public float baseRoughness;
    public float roughness;
    public float persistence;
    public float centreX, centreY, centreZ;
    public float minValue;
}

// ── Colors ─────────────────────────────────────────────────────────────────

[Serializable]
public class ColorSaveData
{
    public GradientSaveData  oceanGradient = new GradientSaveData();
    public BiomeColorSaveData biomes       = new BiomeColorSaveData();
}

[Serializable]
public class BiomeColorSaveData
{
    public BiomeSaveData[]   biomes      = new BiomeSaveData[0];
    public SimpleNoiseSaveData noise     = new SimpleNoiseSaveData();
    public float noiseOffset;
    public float noiseStrength;
    public float blendAmount;
}

[Serializable]
public class BiomeSaveData
{
    public GradientSaveData gradient = new GradientSaveData();
    public float tintR, tintG, tintB, tintA;
    public float startHeight;
    public float tintPercent;
}

// ── Gradient helpers ────────────────────────────────────────────────────────
// Unity's JsonUtility cannot serialize Gradient, so we unpack it manually.

[Serializable]
public class GradientSaveData
{
    public GradientColorKeySaveData[] colorKeys = new GradientColorKeySaveData[0];
    public GradientAlphaKeySaveData[] alphaKeys = new GradientAlphaKeySaveData[0];

    public static GradientSaveData From(Gradient g)
    {
        var data = new GradientSaveData();

        data.colorKeys = new GradientColorKeySaveData[g.colorKeys.Length];
        for (int i = 0; i < g.colorKeys.Length; i++)
            data.colorKeys[i] = new GradientColorKeySaveData(g.colorKeys[i]);

        data.alphaKeys = new GradientAlphaKeySaveData[g.alphaKeys.Length];
        for (int i = 0; i < g.alphaKeys.Length; i++)
            data.alphaKeys[i] = new GradientAlphaKeySaveData(g.alphaKeys[i]);

        return data;
    }

    public void ApplyTo(Gradient g)
    {
        var ck = new GradientColorKey[colorKeys.Length];
        for (int i = 0; i < colorKeys.Length; i++)
            ck[i] = colorKeys[i].ToUnity();

        var ak = new GradientAlphaKey[alphaKeys.Length];
        for (int i = 0; i < alphaKeys.Length; i++)
            ak[i] = alphaKeys[i].ToUnity();

        g.SetKeys(ck, ak);
    }
}

[Serializable]
public class GradientColorKeySaveData
{
    public float r, g, b, a, time;

    public GradientColorKeySaveData() { }
    public GradientColorKeySaveData(GradientColorKey k)
    {
        r = k.color.r; g = k.color.g; b = k.color.b; a = k.color.a;
        time = k.time;
    }

    public GradientColorKey ToUnity() =>
        new GradientColorKey(new Color(r, g, b, a), time);
}

[Serializable]
public class GradientAlphaKeySaveData
{
    public float alpha, time;

    public GradientAlphaKeySaveData() { }
    public GradientAlphaKeySaveData(GradientAlphaKey k) { alpha = k.alpha; time = k.time; }

    public GradientAlphaKey ToUnity() => new GradientAlphaKey(alpha, time);
}

// ── Clouds ─────────────────────────────────────────────────────────────────

[Serializable]
public class CloudSaveData
{
    public bool  active               = true;
    public float cloudLayerScale      = 1.02f;
    public float cloudLayerDepth      = 0.04f;
    public float densityThreshold     = 0.40f;
    public float densityMultiplier    = 4f;
    public float lightAbsorption      = 0.75f;
    public float lightAbsorptionSun   = 2f;
    public float darknessThreshold    = 0.15f;
    public float tintR = 1, tintG = 1, tintB = 1, tintA = 1;
    public float noiseScale           = 5f;
    public float noiseOffsetX, noiseOffsetY, noiseOffsetZ;
    public float animationSpeed       = 0.03f;
    public int   marchPoints          = 16;
    public int   lightMarchPoints     = 6;
    public int   textureResolution    = 64;
    public int   numWorleyCells       = 8;
    public int   noiseSeed            = 42;
}

// ── Atmosphere ─────────────────────────────────────────────────────────────

[Serializable]
public class AtmosphereSaveData
{
    public float atmosphereScale        = 1.15f;
    public float sunIntensity           = 20f;
    public float densityFalloff         = 7f;
    public float scatteringStrength     = 20f;
    public float wavelengthR            = 700f;
    public float wavelengthG            = 530f;
    public float wavelengthB            = 440f;
    public float mieScatteringStrength  = 1f;
    public float mieG                   = 0.85f;
    public int   inScatterPoints        = 10;
    public int   opticalDepthPoints     = 10;
}

// ── Vegetation ─────────────────────────────────────────────────────────────

[Serializable]
public class VegetationSaveData
{
    public bool  active        = true;
    public int   sampleCount   = 3000;
    public float minElevation  = 0.05f;
    public float maxElevation  = 0.75f;
    public float nearDistance  = 60f;
    public float farDistance   = 250f;
    public BiomeRuleSaveData[] biomeRules = new BiomeRuleSaveData[0];
}

[Serializable]
public class BiomeRuleSaveData
{
    public float biomeIndexMin = 0.2f;
    public float biomeIndexMax = 0.6f;
    public float density       = 0.8f;
    public float scaleMin      = 0.8f;
    public float scaleMax      = 1.2f;
    public float surfaceOffset = 0f;
    public int   clusterCount  = 20;
    public float clusterRadius = 8f;
}
