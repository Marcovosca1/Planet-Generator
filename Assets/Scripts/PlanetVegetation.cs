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

    // One entry per MeshFilter found in a prefab.
    // The chunks already have the child-to-root offset baked in, so Draw()
    // never allocates and never needs to know the prefab hierarchy.
    struct MeshEntry
    {
        public Mesh          mesh;
        public Material[]    mats;
        public Matrix4x4[][] chunks;
    }

    struct RuleBatch
    {
        public MeshEntry[] nearEntries;
        public MeshEntry[] farEntries;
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

        float elevMax   = sg.elevationMinMax.Max;

        var rng = new System.Random(planet.shapeSettings.seed ^ 0x4FE6A);

        var ruleMatrices = new List<Matrix4x4>[vs.biomeRules.Length];
        for (int r = 0; r < vs.biomeRules.Length; r++)
            ruleMatrices[r] = new List<Matrix4x4>();

        // Pre-generate cluster centres per rule (unit-sphere directions).
        var clusterCentres = new Vector3[vs.biomeRules.Length][];
        for (int r = 0; r < vs.biomeRules.Length; r++)
        {
            var rule = vs.biomeRules[r];
            if (rule.clusterCount <= 0) { clusterCentres[r] = null; continue; }

            clusterCentres[r] = new Vector3[rule.clusterCount];
            for (int k = 0; k < rule.clusterCount; k++)
            {
                float t   = Mathf.Acos(1f - 2f * (float)rng.NextDouble());
                float phi = (float)rng.NextDouble() * 2f * Mathf.PI;
                clusterCentres[r][k] = new Vector3(
                    Mathf.Sin(t) * Mathf.Cos(phi),
                    Mathf.Cos(t),
                    Mathf.Sin(t) * Mathf.Sin(phi));
            }
        }

        int n = vs.sampleCount;
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = FibonacciPoint(i, n);
            dir = (dir + new Vector3(
                (float)(rng.NextDouble() - 0.5) * 0.02f,
                (float)(rng.NextDouble() - 0.5) * 0.02f,
                (float)(rng.NextDouble() - 0.5) * 0.02f)).normalized;

            float unscaled = sg.CalculateUnscaledElevation(dir);

            if (unscaled < 0f) continue;

            float normElev = elevMax > 1e-5f ? unscaled / elevMax : 0f;
            if (normElev < vs.minElevation || normElev > vs.maxElevation) continue;

            float biome = cg.BiomePercentFromPoint(dir);

            for (int r = 0; r < vs.biomeRules.Length; r++)
            {
                var rule = vs.biomeRules[r];
                if (biome < rule.biomeIndexMin || biome > rule.biomeIndexMax) continue;

                // Cluster check — skip candidates that aren't near any cluster centre.
                if (clusterCentres[r] != null)
                {
                    float cosLimit = Mathf.Cos(rule.clusterRadius * Mathf.Deg2Rad);
                    bool  inCluster = false;
                    foreach (var c in clusterCentres[r])
                        if (Vector3.Dot(dir, c) >= cosLimit) { inCluster = true; break; }
                    if (!inCluster) continue;
                }

                if ((float)rng.NextDouble() > rule.density) continue;

                Vector3    localPos = dir * sg.GetScaledElevation(unscaled);
                Vector3    worldUp  = transform.TransformDirection(dir).normalized;
                Vector3    worldPos = transform.TransformPoint(localPos)
                                    + worldUp * rule.surfaceOffset;
                float      yaw      = (float)rng.NextDouble() * 360f;
                float      scale    = Mathf.Lerp(rule.scaleRange.x, rule.scaleRange.y,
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
                nearEntries = BuildEntries(rule.nearPrefab, ruleMatrices[r]),
                farEntries  = BuildEntries(rule.farPrefab,  ruleMatrices[r]),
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
            if (entries == null) continue;

            foreach (var entry in entries)
            {
                if (entry.mesh == null || entry.mats == null || entry.chunks == null) continue;
                foreach (var chunk in entry.chunks)
                    for (int s = 0; s < entry.mats.Length; s++)
                        if (s < entry.mesh.subMeshCount && entry.mats[s] != null)
                            Graphics.DrawMeshInstanced(entry.mesh, s, entry.mats[s], chunk);
            }
        }
    }

    // ── Build helpers ─────────────────────────────────────────────────────────

    // Extracts every MeshFilter from the prefab hierarchy, baking each child's
    // local-to-root transform into the instance matrices so sub-objects are
    // positioned correctly without needing a scene instantiation.
    static MeshEntry[] BuildEntries(GameObject prefab, List<Matrix4x4> instanceMatrices)
    {
        if (prefab == null || instanceMatrices.Count == 0) return null;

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

            // Transform that maps from this child's local space to the prefab root's
            // local space. For a root-level MeshFilter this is identity; for a child
            // it captures the child's position, rotation and scale relative to the root.
            Matrix4x4 localToRoot = prefab.transform.worldToLocalMatrix
                                  * filters[i].transform.localToWorldMatrix;

            // Bake the offset into a copy of the instance matrices so Draw() is allocation-free.
            var baked = new List<Matrix4x4>(instanceMatrices.Count);
            foreach (var m in instanceMatrices)
                baked.Add(m * localToRoot);

            entries[i] = new MeshEntry
            {
                mesh   = filters[i].sharedMesh,
                mats   = mats,
                chunks = ToChunks(baked),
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

    // ── Math helpers ──────────────────────────────────────────────────────────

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
