using System.Collections.Generic;
using UnityEngine;

// Attach to the same GameObject as Planet.
// Call Generate() whenever the planet regenerates; rendering happens automatically
// each frame via DrawMeshInstanced with a simple camera-distance LOD.
[ExecuteAlways]
public class PlanetVegetation : MonoBehaviour
{
    public Planet planet;

    // ── Internal structures ──────────────────────────────────────────────────

    // All mesh+material pairs extracted from one prefab (handles multi-child prefabs).
    struct MeshEntry
    {
        public Mesh       mesh;
        public Material[] mats;
    }

    // One batch per biome rule: same Matrix4x4 chunks, different prefab geometry per LOD.
    struct RuleBatch
    {
        public MeshEntry[]   nearEntries;
        public MeshEntry[]   farEntries;
        public Matrix4x4[][] chunks;
    }

    List<RuleBatch> batches = new List<RuleBatch>();

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void OnEnable()
    {
        if (planet != null && planet.ShapeGen?.elevationMinMax != null)
            Generate();
    }

    void Update() => DrawInstances();

    // ── Public API ────────────────────────────────────────────────────────────

    public void Generate()
    {
        batches.Clear();

        if (planet == null || planet.vegetationSettings == null) return;

        VegetationSettings vs = planet.vegetationSettings;
        if (!vs.active) return;
        if (vs.biomeRules == null || vs.biomeRules.Length == 0) return;

        ShapeGenerator sg = planet.ShapeGen;
        ColorGenerator cg = planet.ColorGen;
        if (sg == null || cg == null || sg.elevationMinMax == null) return;

        float elevMin   = sg.elevationMinMax.Min;
        float elevMax   = sg.elevationMinMax.Max;
        float elevRange = elevMax - elevMin;

        var rng = new System.Random(planet.shapeSettings.seed ^ 0x4FE6A);

        var ruleMatrices = new List<Matrix4x4>[vs.biomeRules.Length];
        for (int r = 0; r < vs.biomeRules.Length; r++)
            ruleMatrices[r] = new List<Matrix4x4>();

        int n = vs.sampleCount;
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = FibonacciPoint(i, n);
            dir = (dir + new Vector3(
                (float)(rng.NextDouble() - 0.5) * 0.02f,
                (float)(rng.NextDouble() - 0.5) * 0.02f,
                (float)(rng.NextDouble() - 0.5) * 0.02f)).normalized;

            float unscaled = sg.CalculateUnscaledElevation(dir);

            // Unscaled < 0 means below sea level — always skip regardless of minElevation.
            if (unscaled < 0f) continue;

            // Normalize within the above-water elevation band [0, elevMax] so that
            // minElevation/maxElevation refer to fractions of the land height, not
            // the full range that includes underwater terrain.
            float normElev = elevMax > 1e-5f ? unscaled / elevMax : 0f;

            if (normElev < vs.minElevation || normElev > vs.maxElevation) continue;

            float biome = cg.BiomePercentFromPoint(dir);

            for (int r = 0; r < vs.biomeRules.Length; r++)
            {
                var rule = vs.biomeRules[r];
                if (biome < rule.biomeIndexMin || biome > rule.biomeIndexMax) continue;
                if ((float)rng.NextDouble() > rule.density) continue;

                Vector3    localPos  = dir * sg.GetScaledElevation(unscaled);
                Vector3    worldPos  = transform.TransformPoint(localPos);
                Vector3    worldUp   = transform.TransformDirection(dir).normalized;
                float      yaw       = (float)rng.NextDouble() * 360f;
                float      scale     = Mathf.Lerp(rule.scaleRange.x, rule.scaleRange.y,
                                                   (float)rng.NextDouble());

                Quaternion rot = Quaternion.AngleAxis(yaw, worldUp)
                               * Quaternion.FromToRotation(Vector3.up, worldUp);

                ruleMatrices[r].Add(Matrix4x4.TRS(worldPos, rot, Vector3.one * scale));
                break;
            }
        }

        for (int r = 0; r < vs.biomeRules.Length; r++)
        {
            var rule = vs.biomeRules[r];
            batches.Add(new RuleBatch
            {
                nearEntries = ExtractFromPrefab(rule.nearPrefab),
                farEntries  = ExtractFromPrefab(rule.farPrefab),
                chunks      = ToChunks(ruleMatrices[r]),
            });
        }
    }

    // ── Rendering ────────────────────────────────────────────────────────────

    void DrawInstances()
    {
        if (batches.Count == 0) return;
        if (planet == null || planet.vegetationSettings == null) return;
        if (!planet.vegetationSettings.active) return;

        Camera cam = Camera.main;
#if UNITY_EDITOR
        if (cam == null)
            cam = UnityEditor.SceneView.lastActiveSceneView?.camera;
#endif
        if (cam == null) return;

        VegetationSettings vs          = planet.vegetationSettings;
        float              planetRadius = planet.shapeSettings != null
                                          ? planet.shapeSettings.planetRadius : 1f;
        float camDist = (cam.transform.position - transform.position).magnitude - planetRadius;

        if (camDist > vs.farDistance) return;
        bool useNear = camDist <= vs.nearDistance;

        foreach (var batch in batches)
        {
            MeshEntry[] entries = useNear ? batch.nearEntries : batch.farEntries;
            if (entries == null || entries.Length == 0) continue;

            foreach (var entry in entries)
            {
                if (entry.mesh == null || entry.mats == null) continue;
                foreach (var chunk in batch.chunks)
                    for (int s = 0; s < entry.mats.Length; s++)
                        if (entry.mats[s] != null)
                            Graphics.DrawMeshInstanced(entry.mesh, s, entry.mats[s], chunk);
            }
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static MeshEntry[] ExtractFromPrefab(GameObject prefab)
    {
        if (prefab == null) return null;

        var filters = prefab.GetComponentsInChildren<MeshFilter>();
        if (filters.Length == 0) return null;

        var entries = new MeshEntry[filters.Length];
        for (int i = 0; i < filters.Length; i++)
        {
            var mr   = filters[i].GetComponent<MeshRenderer>();
            var mats = mr != null ? mr.sharedMaterials : null;

            if (mats != null)
                foreach (var mat in mats)
                    EnsureInstancing(mat);

            entries[i] = new MeshEntry
            {
                mesh = filters[i].sharedMesh,
                mats = mats,
            };
        }
        return entries;
    }

    static void EnsureInstancing(Material mat)
    {
        if (mat == null || mat.enableInstancing) return;
        mat.enableInstancing = true;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(mat);
        Debug.Log($"[PlanetVegetation] Enabled GPU instancing on material '{mat.name}'.");
#endif
    }

    // Evenly distributes N points on a unit sphere using the golden-angle method.
    static Vector3 FibonacciPoint(int i, int n)
    {
        float theta = Mathf.Acos(1f - 2f * (i + 0.5f) / n);
        float phi   = Mathf.PI * (1f + Mathf.Sqrt(5f)) * i;
        return new Vector3(
            Mathf.Sin(theta) * Mathf.Cos(phi),
            Mathf.Cos(theta),
            Mathf.Sin(theta) * Mathf.Sin(phi));
    }

    static Matrix4x4[][] ToChunks(List<Matrix4x4> list)
    {
        int numChunks = Mathf.CeilToInt(list.Count / 1023f);
        if (numChunks == 0) return new Matrix4x4[0][];

        var result = new Matrix4x4[numChunks][];
        for (int c = 0; c < numChunks; c++)
        {
            int start = c * 1023;
            int count = Mathf.Min(1023, list.Count - start);
            result[c] = new Matrix4x4[count];
            list.CopyTo(start, result[c], 0, count);
        }
        return result;
    }

#if UNITY_EDITOR
    void OnValidate() => Generate();
#endif
}
