using UnityEngine;

// Attach to the same GameObject as the Planet (or any GameObject in the scene).
// Generates a 3D Worley noise texture and pushes all cloud shader globals each frame.
// Add a FullScreenPassRendererFeature pointing to the CloudsMat *before* atmosphere.
[ExecuteAlways]
public class CloudController : MonoBehaviour
{
    [Header("References")]
    public Planet planet;
    [Tooltip("Directional light acting as the sun. Null → uses Vector3.up.")]
    public Light sun;

    // ── Shader property IDs ─────────────────────────────────────────────────
    static readonly int ID_CloudNoise          = Shader.PropertyToID("_CloudNoise");
    static readonly int ID_PlanetCentre        = Shader.PropertyToID("_PlanetCentre");
    static readonly int ID_PlanetRadius        = Shader.PropertyToID("_PlanetRadius");
    static readonly int ID_DirToSun            = Shader.PropertyToID("_DirToSun");
    static readonly int ID_CloudInnerRadius    = Shader.PropertyToID("_CloudInnerRadius");
    static readonly int ID_CloudOuterRadius    = Shader.PropertyToID("_CloudOuterRadius");
    static readonly int ID_DensityThreshold    = Shader.PropertyToID("_CloudDensityThreshold");
    static readonly int ID_DensityMultiplier   = Shader.PropertyToID("_CloudDensityMultiplier");
    static readonly int ID_LightAbsorption     = Shader.PropertyToID("_CloudLightAbsorption");
    static readonly int ID_LightAbsorptionSun  = Shader.PropertyToID("_CloudLightAbsorptionSun");
    static readonly int ID_DarknessThreshold   = Shader.PropertyToID("_CloudDarknessThreshold");
    static readonly int ID_CloudTint           = Shader.PropertyToID("_CloudTint");
    static readonly int ID_NoiseScale          = Shader.PropertyToID("_CloudNoiseScale");
    static readonly int ID_NoiseOffset         = Shader.PropertyToID("_CloudOffset");
    static readonly int ID_AnimSpeed           = Shader.PropertyToID("_CloudSpeed");
    static readonly int ID_NumMarchPoints      = Shader.PropertyToID("_NumCloudMarchPoints");
    static readonly int ID_NumLightPoints      = Shader.PropertyToID("_NumCloudLightPoints");

    // ── Noise texture cache ─────────────────────────────────────────────────
    Texture3D noiseTexture;
    int cachedSeed       = int.MinValue;
    int cachedResolution = -1;
    int cachedNumCells   = -1;

    void OnEnable()
    {
        RegenerateNoiseIfNeeded();
        PushToShader();
    }

    void LateUpdate() => PushToShader();

    public void PushToShader()
    {
        if (planet == null || planet.cloudSettings == null) return;

        // If clouds are switched off, zero the density and bail — no render work needed.
        if (!planet.cloudSettings.active)
        {
            Shader.SetGlobalFloat(ID_DensityMultiplier, 0f);
            return;
        }

        RegenerateNoiseIfNeeded();

        CloudSettings s      = planet.cloudSettings;
        float planetRadius   = planet.shapeSettings != null ? planet.shapeSettings.planetRadius : 1f;
        float innerRadius    = planetRadius * s.cloudLayerScale;
        float outerRadius    = innerRadius  + planetRadius * s.cloudLayerDepth;
        Vector3 dirToSun     = sun != null ? -sun.transform.forward : Vector3.up;

        if (noiseTexture != null)
            Shader.SetGlobalTexture(ID_CloudNoise, noiseTexture);

        Shader.SetGlobalVector(ID_PlanetCentre,       transform.position);
        Shader.SetGlobalFloat (ID_PlanetRadius,       planetRadius);
        Shader.SetGlobalVector(ID_DirToSun,           dirToSun);
        Shader.SetGlobalFloat (ID_CloudInnerRadius,   innerRadius);
        Shader.SetGlobalFloat (ID_CloudOuterRadius,   outerRadius);
        Shader.SetGlobalFloat (ID_DensityThreshold,   s.densityThreshold);
        Shader.SetGlobalFloat (ID_DensityMultiplier,  s.densityMultiplier);
        Shader.SetGlobalFloat (ID_LightAbsorption,    s.lightAbsorption);
        Shader.SetGlobalFloat (ID_LightAbsorptionSun, s.lightAbsorptionSun);
        Shader.SetGlobalFloat (ID_DarknessThreshold,  s.darknessThreshold);
        Shader.SetGlobalColor (ID_CloudTint,          s.tint);
        Shader.SetGlobalFloat (ID_NoiseScale,         s.noiseScale);
        Shader.SetGlobalVector(ID_NoiseOffset,        s.noiseOffset);
        Shader.SetGlobalFloat (ID_AnimSpeed,          s.animationSpeed);
        Shader.SetGlobalInt   (ID_NumMarchPoints,     s.marchPoints);
        Shader.SetGlobalInt   (ID_NumLightPoints,     s.lightMarchPoints);
    }

    // ── Noise generation ────────────────────────────────────────────────────

    void RegenerateNoiseIfNeeded()
    {
        if (planet == null || planet.cloudSettings == null) return;
        CloudSettings s = planet.cloudSettings;

        if (noiseTexture != null
            && cachedSeed       == s.noiseSeed
            && cachedResolution == s.textureResolution
            && cachedNumCells   == s.numWorleyCells)
            return;

        DestroyNoise();
        noiseTexture    = GenerateWorleyNoise(s.textureResolution, s.numWorleyCells, s.noiseSeed);
        cachedSeed       = s.noiseSeed;
        cachedResolution = s.textureResolution;
        cachedNumCells   = s.numWorleyCells;
    }

    void DestroyNoise()
    {
        if (noiseTexture == null) return;
        if (Application.isPlaying) Destroy(noiseTexture);
        else                       DestroyImmediate(noiseTexture);
        noiseTexture = null;
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat(ID_DensityMultiplier, 0f);
        DestroyNoise();
    }

    // Generates a tileable 3D Worley (cellular) noise texture.
    // One random point is placed inside each cell of a numCells×numCells×numCells grid.
    // For each voxel, the value = 1 − (distance to nearest point), giving the
    // characteristic fluffy round shapes ideal for clouds.
    static Texture3D GenerateWorleyNoise(int resolution, int numCellsPerAxis, int seed)
    {
        var rng      = new System.Random(seed);
        float cSize  = 1f / numCellsPerAxis;

        // One random point per cell
        var pts = new Vector3[numCellsPerAxis, numCellsPerAxis, numCellsPerAxis];
        for (int z = 0; z < numCellsPerAxis; z++)
        for (int y = 0; y < numCellsPerAxis; y++)
        for (int x = 0; x < numCellsPerAxis; x++)
            pts[x, y, z] = new Vector3(
                (x + (float)rng.NextDouble()) * cSize,
                (y + (float)rng.NextDouble()) * cSize,
                (z + (float)rng.NextDouble()) * cSize);

        // Maximum expected distance ≈ half the diagonal of one cell
        float maxDist = Mathf.Sqrt(3f) * cSize * 0.75f;

        var colors = new Color[resolution * resolution * resolution];

        for (int z = 0; z < resolution; z++)
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            float px = x / (float)resolution;
            float py = y / (float)resolution;
            float pz = z / (float)resolution;

            int cx = Mathf.FloorToInt(px * numCellsPerAxis) % numCellsPerAxis;
            int cy = Mathf.FloorToInt(py * numCellsPerAxis) % numCellsPerAxis;
            int cz = Mathf.FloorToInt(pz * numCellsPerAxis) % numCellsPerAxis;

            float minDist = float.MaxValue;

            // Check 3×3×3 neighbourhood (sufficient when one point per cell)
            for (int dz = -1; dz <= 1; dz++)
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = (cx + dx + numCellsPerAxis) % numCellsPerAxis;
                int ny = (cy + dy + numCellsPerAxis) % numCellsPerAxis;
                int nz = (cz + dz + numCellsPerAxis) % numCellsPerAxis;

                Vector3 pt = pts[nx, ny, nz];

                // Wrap-around distance (tile-safe)
                float ddx = Mathf.Abs(px - pt.x); ddx = Mathf.Min(ddx, 1f - ddx);
                float ddy = Mathf.Abs(py - pt.y); ddy = Mathf.Min(ddy, 1f - ddy);
                float ddz = Mathf.Abs(pz - pt.z); ddz = Mathf.Min(ddz, 1f - ddz);
                float dist = Mathf.Sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
                if (dist < minDist) minDist = dist;
            }

            float v = 1f - Mathf.Clamp01(minDist / maxDist);
            int idx = x + y * resolution + z * resolution * resolution;
            colors[idx] = new Color(v, v, v, 1f);
        }

        var tex = new Texture3D(resolution, resolution, resolution, TextureFormat.RGBA32, false);
        tex.wrapMode   = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels(colors);
        tex.Apply();
        return tex;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // Noise settings changed — force regeneration on the next PushToShader call
        cachedSeed       = int.MinValue;
        RegenerateNoiseIfNeeded();
        PushToShader();
    }
#endif
}
