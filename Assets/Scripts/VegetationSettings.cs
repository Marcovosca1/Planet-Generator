using UnityEngine;

[CreateAssetMenu(menuName = "Planet/Vegetation Settings")]
public class VegetationSettings : ScriptableObject
{
    [Header("Visibility")]
    [Tooltip("Toggle vegetation on/off without removing the component.")]
    public bool active = true;

    [Header("Placement")]
    [Tooltip("Number of candidate sample points distributed across the sphere. " +
             "Accepted instances will be fewer after density and biome filtering.")]
    [Range(100, 10000)] public int sampleCount = 3000;
    [Tooltip("Normalized elevation range [0=sea level, 1=peak] where vegetation can grow.")]
    [Range(0f, 1f)] public float minElevation = 0.05f;
    [Range(0f, 1f)] public float maxElevation = 0.75f;

    [Header("LOD Distances")]
    [Tooltip("Camera-to-surface distance below which near prefabs are shown.")]
    public float nearDistance = 60f;
    [Tooltip("Camera-to-surface distance beyond which vegetation is hidden.")]
    public float farDistance  = 250f;

    [Header("Biome Rules")]
    [Tooltip("Each rule maps a biome index range to a pair of prefabs. " +
             "The first matching rule wins per candidate point.")]
    public BiomeRule[] biomeRules = new BiomeRule[0];

    [System.Serializable]
    public class BiomeRule
    {
        public string name = "Forest";

        [Tooltip("Biome index range where this rule applies. 0 = first biome, 1 = last biome.")]
        [Range(0f, 1f)] public float biomeIndexMin = 0.2f;
        [Range(0f, 1f)] public float biomeIndexMax = 0.6f;

        [Tooltip("Fraction of candidates inside this biome range that become instances.")]
        [Range(0f, 1f)] public float density = 0.8f;

        [Tooltip("Nudge each instance this many world-units away from the surface along the normal. " +
                 "Use a small positive value to prevent the base from clipping into the terrain.")]
        public float surfaceOffset = 0f;

        [Header("Clustering")]
        [Tooltip("Number of cluster centres scattered across the biome zone. " +
                 "Trees only spawn near these centres, creating forest patches. " +
                 "Set to 0 to disable clustering (uniform distribution).")]
        [Range(0, 100)] public int clusterCount = 20;
        [Tooltip("Angular radius of each cluster in degrees. " +
                 "Smaller = tighter, denser patches. Larger = loose, spread-out groves.")]
        [Range(1f, 45f)] public float clusterRadius = 8f;

        [Header("Meshes")]
        [Tooltip("Full-detail prefab rendered when the camera is close. " +
                 "Supports multi-child prefabs (each child MeshFilter/MeshRenderer is drawn).")]
        public GameObject nearPrefab;

        [Tooltip("Billboard / impostor prefab rendered at mid distance.")]
        public GameObject farPrefab;

        [Tooltip("Uniform scale chosen randomly per instance.")]
        public Vector2 scaleRange = new Vector2(0.8f, 1.2f);
    }
}
