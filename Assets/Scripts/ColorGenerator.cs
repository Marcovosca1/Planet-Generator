using UnityEngine;

public class ColorGenerator
{
    public ColorSettings settings;
    Texture2D texture;
    const int textureResolution = 50;
    INoiseFilter biomeNoiseFilter;

    public void UpdateSettings(ColorSettings settings)
    {
        this.settings = settings;
        int numBiomes = settings.biomeColorSettings.biomes.Length;

        // Guard: don't create a texture until at least one biome exists
        if (numBiomes > 0 && (texture == null || texture.height != numBiomes))
        {
            texture = new Texture2D(textureResolution * 2, numBiomes, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
        }

        biomeNoiseFilter = NoiseFilterFactory.CreateNoiseFilter(settings.biomeColorSettings.noise);
    }

    public void UpdateElevation(MinMax elevationMinMax)
    {
        settings.planetMaterial.SetVector("_elevationMinMax",
            new Vector4(elevationMinMax.Min, elevationMinMax.Max));
    }

    public float BiomePercentFromPoint(Vector3 pointOnUnitSphere)
    {
        float heightPercent = (pointOnUnitSphere.y + 1) / 2f;

        // Add noise-driven variation to blend biome edges
        heightPercent += (biomeNoiseFilter.Evaluate(pointOnUnitSphere)
                          - settings.biomeColorSettings.noiseOffset)
                         * settings.biomeColorSettings.noiseStrength;

        float biomeIndex = 0;
        int numBiomes = settings.biomeColorSettings.biomes.Length;
        float blendRange = settings.biomeColorSettings.blendAmount / 2f + 0.001f;

        for (int i = 0; i < numBiomes; i++)
        {
            float dist = heightPercent - settings.biomeColorSettings.biomes[i].startHeight;
            float weight = Mathf.InverseLerp(-blendRange, blendRange, dist);
            biomeIndex *= (1 - weight);
            biomeIndex += i * weight;
        }

        return biomeIndex / Mathf.Max(1, numBiomes - 1);
    }

    // Bakes both ocean and biome colors into the 2D texture and pushes it to the material.
    public void UpdateColours()
    {
        int numBiomes = settings.biomeColorSettings.biomes.Length;
        if (numBiomes == 0 || texture == null) return;
        Color[] colors = new Color[texture.width * texture.height];
        int colorIndex = 0;

        //int numRows = numBiomes + 1; // row 0 = ocean, rows 1..n = biomes
        //for (int i = 0; i < textureResolution; i++)
        //{
        //    //colours[colourIndex++] = settings.oceanColour.Evaluate(i / (textureResolution - 1f));
        //}

        foreach (var biome in settings.biomeColorSettings.biomes)
        {
            for (int i = 0; i < textureResolution * 2; i++)
            {
                Color gradientCol;

                if (i < textureResolution)
                {
                    gradientCol = settings.oceanColor.Evaluate(i / (textureResolution - 1f));
                }
                else
                {
                    gradientCol = biome.gradient != null
                        ? biome.gradient.Evaluate((i - textureResolution) / (textureResolution - 1f))
                        : Color.white;
                }

                Color tintCol = biome.tint;
                colors[colorIndex] = gradientCol * (1 - biome.tintPercent) + tintCol * biome.tintPercent;
                colorIndex++;
            }
        }

        texture.SetPixels(colors);
        texture.Apply();
        settings.planetMaterial.SetTexture("_texture", texture);
    }
}
