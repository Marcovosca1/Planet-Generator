using UnityEngine;

// Attach to any GameObject in the scene (e.g. the Planet).
// Pushes atmosphere parameters as global shader uniforms every frame so the
// Atmosphere.shader fullscreen pass (via FullScreenPassRendererFeature) can
// read them without needing a material reference here.
[ExecuteAlways]
public class AtmosphereController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The Planet script — used to read the current planet radius automatically.")]
    public Planet planet;

    [Tooltip("The directional light that acts as the sun. If null, Vector3.up is used.")]
    public Light sun;

    [Header("Settings")]
    public AtmosphereSettings settings;

    // ── Shader property IDs (cached to avoid string hashing every frame) ────
    static readonly int ID_PlanetCentre        = Shader.PropertyToID("_PlanetCentre");
    static readonly int ID_AtmosphereRadius    = Shader.PropertyToID("_AtmosphereRadius");
    static readonly int ID_PlanetRadius        = Shader.PropertyToID("_PlanetRadius");
    static readonly int ID_DirToSun            = Shader.PropertyToID("_DirToSun");
    static readonly int ID_SunIntensity        = Shader.PropertyToID("_SunIntensity");
    static readonly int ID_ScatterCoeff        = Shader.PropertyToID("_ScatteringCoefficients");
    static readonly int ID_MieCoeff            = Shader.PropertyToID("_MieScatteringCoefficients");
    static readonly int ID_MieG                = Shader.PropertyToID("_MieG");
    static readonly int ID_DensityFalloff      = Shader.PropertyToID("_DensityFalloff");
    static readonly int ID_NumInScatter        = Shader.PropertyToID("_NumInScatterPoints");
    static readonly int ID_NumOpticalDepth     = Shader.PropertyToID("_NumOpticalDepthPoints");

    void OnEnable()  => PushToShader();
    void LateUpdate() => PushToShader();

    void PushToShader()
    {
        if (settings == null) return;

        float planetRadius = planet != null ? planet.shapeSettings.planetRadius : 1f;
        float atmosphereRadius = planetRadius * settings.atmosphereScale;

        Vector3 dirToSun = sun != null ? -sun.transform.forward : Vector3.up;
        Vector3 scatter  = settings.ScatteringCoefficients();

        // Mie scattering is wavelength-independent (grey), scaled by mieStrength
        Vector3 mie = Vector3.one * settings.mieScatteringStrength;

        Shader.SetGlobalVector(ID_PlanetCentre,     transform.position);
        Shader.SetGlobalFloat (ID_AtmosphereRadius, atmosphereRadius);
        Shader.SetGlobalFloat (ID_PlanetRadius,     planetRadius);
        Shader.SetGlobalVector(ID_DirToSun,         dirToSun);
        Shader.SetGlobalFloat (ID_SunIntensity,     settings.sunIntensity);
        Shader.SetGlobalVector(ID_ScatterCoeff,     scatter);
        Shader.SetGlobalVector(ID_MieCoeff,         mie);
        Shader.SetGlobalFloat (ID_MieG,             settings.mieG);
        Shader.SetGlobalFloat (ID_DensityFalloff,   settings.densityFalloff);
        Shader.SetGlobalInt   (ID_NumInScatter,     settings.inScatterPoints);
        Shader.SetGlobalInt   (ID_NumOpticalDepth,  settings.opticalDepthPoints);
    }

#if UNITY_EDITOR
    void OnValidate() => PushToShader();
#endif
}
