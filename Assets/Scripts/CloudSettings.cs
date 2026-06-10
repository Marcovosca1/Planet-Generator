using UnityEngine;

[CreateAssetMenu(menuName = "Planet/Cloud Settings")]
public class CloudSettings : ScriptableObject
{
    [Header("Visibility")]
    [Tooltip("Toggle clouds on or off for this planet without removing the component.")]
    public bool active = true;

    [Header("Cloud Shell Geometry")]
    [Tooltip("Inner (base) radius as a multiple of planet radius. 1.02 = 2% above surface.")]
    public float cloudLayerScale = 1.02f;
    [Tooltip("Thickness of the cloud shell as a multiple of planet radius.")]
    public float cloudLayerDepth = 0.04f;

    [Header("Density")]
    [Range(0f, 1f)]  public float densityThreshold  = 0.40f;
    [Range(0f, 10f)] public float densityMultiplier = 4f;

    [Header("Lighting")]
    [Tooltip("Absorption along the view ray — how opaque/thick clouds appear.")]
    [Range(0f, 8f)]  public float lightAbsorption    = 0.75f;
    [Tooltip("Absorption toward the sun — controls how dark cloud undersides are.")]
    [Range(0f, 8f)]  public float lightAbsorptionSun = 2f;
    [Tooltip("Minimum brightness even deep in shadow (0 = fully black, 1 = no shadow).")]
    [Range(0f, 1f)]  public float darknessThreshold  = 0.15f;
    public Color tint = Color.white;

    [Header("Noise Shape")]
    [Tooltip("World-space scale of the noise. Higher = smaller, more numerous clouds.")]
    public float   noiseScale     = 5f;
    [Tooltip("Static offset applied to the noise sample position.")]
    public Vector3 noiseOffset;
    [Tooltip("Speed at which clouds drift over time.")]
    [Range(0f, 1f)]  public float animationSpeed = 0.03f;

    [Header("Quality")]
    [Tooltip("Ray-march steps through the cloud shell. Higher = better but slower.")]
    [Range(2, 64)]   public int marchPoints      = 16;
    [Tooltip("Steps toward the sun for cloud shadows. Higher = richer shading.")]
    [Range(1, 32)]   public int lightMarchPoints = 6;

    [Header("Noise Texture (3D Worley)")]
    [Tooltip("Size of the generated Worley noise cube (e.g. 64 = 64×64×64 voxels). " +
             "Change triggers regeneration — keep ≤128 to avoid hitches.")]
    [Range(16, 128)] public int textureResolution = 64;
    [Tooltip("Worley cells per axis. More cells = smaller, denser cloud puffs.")]
    [Range(3, 20)]   public int numWorleyCells    = 8;
    [Tooltip("Seed for the Worley noise placement. Change to get a different cloud pattern.")]
    public int noiseSeed = 42;
}
