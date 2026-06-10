using UnityEngine;

// Attach to the same GameObject as the Planet (or any GameObject in the scene).
// Reads AtmosphereSettings from planet.atmosphereSettings and pushes them as
// global shader uniforms so the Atmosphere.shader fullscreen pass can read them.
[ExecuteAlways]
public class AtmosphereController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The Planet — provides both the radius and the AtmosphereSettings asset.")]
    public Planet planet;

    [Tooltip("The directional light acting as the sun. If null, Vector3.up is used.")]
    public Light sun;

    // ── Shader property IDs ─────────────────────────────────────────────────
    static readonly int ID_PlanetCentre     = Shader.PropertyToID("_PlanetCentre");
    static readonly int ID_AtmosphereRadius = Shader.PropertyToID("_AtmosphereRadius");
    static readonly int ID_PlanetRadius     = Shader.PropertyToID("_PlanetRadius");
    static readonly int ID_DirToSun         = Shader.PropertyToID("_DirToSun");
    static readonly int ID_SunIntensity     = Shader.PropertyToID("_SunIntensity");
    static readonly int ID_ScatterCoeff     = Shader.PropertyToID("_ScatteringCoefficients");
    static readonly int ID_MieCoeff         = Shader.PropertyToID("_MieScatteringCoefficients");
    static readonly int ID_MieG             = Shader.PropertyToID("_MieG");
    static readonly int ID_DensityFalloff   = Shader.PropertyToID("_DensityFalloff");
    static readonly int ID_NumInScatter     = Shader.PropertyToID("_NumInScatterPoints");
    static readonly int ID_NumOpticalDepth  = Shader.PropertyToID("_NumOpticalDepthPoints");

    void OnEnable()   => PushToShader();
    void LateUpdate() => PushToShader();

    public void PushToShader()
    {
        if (planet == null || planet.atmosphereSettings == null) return;

        AtmosphereSettings s = planet.atmosphereSettings;
        float planetRadius    = planet.shapeSettings != null ? planet.shapeSettings.planetRadius : 1f;
        float atmosphereRadius = planetRadius * s.atmosphereScale;

        Vector3 dirToSun = sun != null ? -sun.transform.forward : Vector3.up;
        Vector3 scatter  = s.ScatteringCoefficients();
        Vector3 mie      = Vector3.one * s.mieScatteringStrength;

        Shader.SetGlobalVector(ID_PlanetCentre,     transform.position);
        Shader.SetGlobalFloat (ID_AtmosphereRadius, atmosphereRadius);
        Shader.SetGlobalFloat (ID_PlanetRadius,     planetRadius);
        Shader.SetGlobalVector(ID_DirToSun,         dirToSun);
        Shader.SetGlobalFloat (ID_SunIntensity,     s.sunIntensity);
        Shader.SetGlobalVector(ID_ScatterCoeff,     scatter);
        Shader.SetGlobalVector(ID_MieCoeff,         mie);
        Shader.SetGlobalFloat (ID_MieG,             s.mieG);
        Shader.SetGlobalFloat (ID_DensityFalloff,   s.densityFalloff);
        Shader.SetGlobalInt   (ID_NumInScatter,     s.inScatterPoints);
        Shader.SetGlobalInt   (ID_NumOpticalDepth,  s.opticalDepthPoints);
    }

#if UNITY_EDITOR
    void OnValidate() => PushToShader();
#endif
}
