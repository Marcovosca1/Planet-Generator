using UnityEngine;

[CreateAssetMenu(menuName = "Planet/Atmosphere Settings")]
public class AtmosphereSettings : ScriptableObject
{
    [Header("Geometry")]
    [Tooltip("How much larger than the planet radius the atmosphere extends.")]
    public float atmosphereScale = 1.15f;

    [Header("Scattering")]
    [Tooltip("Overall brightness of the atmosphere.")]
    public float sunIntensity = 20f;

    [Tooltip("Controls how quickly atmosphere density falls with altitude. Higher = thinner.")]
    [Range(1f, 20f)]
    public float densityFalloff = 7f;

    [Tooltip("Strength of the wavelength-based (Rayleigh) scattering. Higher = more colourful sky.")]
    public float scatteringStrength = 20f;

    [Tooltip("The three wavelengths used for red, green, and blue scattering (nanometres).")]
    public Vector3 wavelengths = new Vector3(700f, 530f, 440f);

    [Header("Mie Scattering (Sun Halo)")]
    [Tooltip("Overall strength of the sun-halo (Mie) scattering.")]
    [Range(0f, 10f)]
    public float mieScatteringStrength = 1f;

    [Tooltip("Anisotropy factor. Higher values tighten the halo around the sun.")]
    [Range(0f, 0.999f)]
    public float mieG = 0.85f;

    [Header("Quality")]
    [Range(2, 20)]
    public int inScatterPoints = 10;
    [Range(2, 10)]
    public int opticalDepthPoints = 10;

    // Returns the normalised Rayleigh scattering coefficients derived from the
    // three wavelengths.  Blue is always ~1; red and green are fractions.
    public Vector3 ScatteringCoefficients()
    {
        float r = Mathf.Pow(400f / wavelengths.x, 4f) * scatteringStrength;
        float g = Mathf.Pow(400f / wavelengths.y, 4f) * scatteringStrength;
        float b = Mathf.Pow(400f / wavelengths.z, 4f) * scatteringStrength;
        return new Vector3(r, g, b);
    }
}
