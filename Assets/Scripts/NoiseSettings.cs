using UnityEngine;

[System.Serializable]
public class NoiseSettings
{
    public enum FilterType { Simple, Rigid, Crater };
    public FilterType filterType;

    [ConditionalHide("filterType", 0)]
    public SimpleNoiseSettings simpleNoiseSettings;
    [ConditionalHide("filterType", 1)]
    public RigidNoiseSettings rigidNoiseSettings;
    [ConditionalHide("filterType", 2)]
    public CraterNoiseSettings craterNoiseSettings;

    [System.Serializable]
    public class SimpleNoiseSettings
    {
        public float strength = 1;
        [Range(1, 8)]
        public int numLayers = 1;
        public float baseRoughness = 1;
        public float roughness = 2;
        public float persistence = 0.5f;
        public Vector3 centre;
        public float minValue;
    }

    [System.Serializable]
    public class RigidNoiseSettings : SimpleNoiseSettings
    {
        public float weightMultiplier = 0.8f;
    }

    [System.Serializable]
    public class CraterNoiseSettings
    {
        [Tooltip("Total number of craters distributed across the sphere.")]
        [Range(0, 200)] public int numCraters = 30;

        [Tooltip("Minimum crater radius as a fraction of the unit sphere.")]
        [Range(0.01f, 1f)] public float craterSizeMin = 0.03f;
        [Tooltip("Maximum crater radius as a fraction of the unit sphere.")]
        [Range(0.01f, 1f)] public float craterSizeMax = 0.2f;

        [Tooltip("How far outside the crater edge the rim extends.")]
        [Range(0f, 1f)] public float rimWidth = 0.1f;
        [Tooltip("Height of the raised rim relative to the crater radius.")]
        [Range(0f, 3f)] public float rimSteepness = 0.6f;

        [Tooltip("Depth of the flat floor. 0 = no floor, -1 = maximally flat.")]
        [Range(-1f, 0f)] public float floorHeight = -0.4f;

        [Tooltip("Controls how smoothly the cavity, floor and rim blend together.")]
        [Range(0f, 1f)] public float smoothness = 0.25f;

        [Tooltip("Overall displacement strength. Negative values carve into the surface.")]
        public float strength = -1f;
    }

}
