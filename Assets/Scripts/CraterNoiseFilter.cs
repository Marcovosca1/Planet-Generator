using UnityEngine;

// Procedurally places craters on the unit sphere and evaluates the classic
// bowl + raised-rim profile used in Sebastian Lague's moon generation.
//
// Each crater contributes:
//   - a concave cavity (smooth-clamped to a flat floor)
//   - a raised rim just outside the crater edge
// The result is a displacement value that ShapeGenerator adds to the radius.
public class CraterNoiseFilter : INoiseFilter
{
    readonly NoiseSettings.CraterNoiseSettings settings;

    struct Crater { public Vector3 centre; public float radius; }
    readonly Crater[] craters;

    public CraterNoiseFilter(NoiseSettings.CraterNoiseSettings s, int seed)
    {
        settings = s;
        var rng  = new System.Random(seed);
        craters  = new Crater[s.numCraters];

        for (int i = 0; i < s.numCraters; i++)
        {
            float theta = Mathf.Acos(1f - 2f * (float)rng.NextDouble());
            float phi   = (float)rng.NextDouble() * 2f * Mathf.PI;
            craters[i] = new Crater
            {
                centre = new Vector3(
                    Mathf.Sin(theta) * Mathf.Cos(phi),
                    Mathf.Cos(theta),
                    Mathf.Sin(theta) * Mathf.Sin(phi)),
                radius = Mathf.Lerp(s.craterSizeMin, s.craterSizeMax, (float)rng.NextDouble()),
            };
        }
    }

    public float Evaluate(Vector3 point)
    {
        float elevation = 0f;

        foreach (var c in craters)
        {
            float r = c.radius;
            float d = (point - c.centre).magnitude / r;

            // Skip if outside the region the rim can reach.
            float cutoff = 1f + settings.rimWidth + settings.smoothness * 2f;
            if (d > cutoff) continue;

            elevation += CraterShape(d) * r;
        }

        return elevation * settings.strength;
    }

    // ── Crater profile ────────────────────────────────────────────────────────
    // d = 0 at centre, d = 1 at edge, d > 1 outside.

    float CraterShape(float d)
    {
        // Cavity: parabola clamped to a flat floor.
        float cavity = SmoothMin(d * d - 1f, settings.floorHeight, settings.smoothness);

        // Rim: quadratic spike just outside the crater lip.
        float rimX = Mathf.Min(d - 1f - settings.rimWidth, 0f);
        float rim  = settings.rimSteepness * rimX * rimX;

        return SmoothMax(cavity, rim, settings.smoothness);
    }

    // ── Smooth min/max (polynomial blend) ────────────────────────────────────

    static float SmoothMin(float a, float b, float k)
    {
        k = Mathf.Max(k, 1e-5f);
        float h = Mathf.Clamp01((b - a + k) / (2f * k));
        return a * h + b * (1f - h) - k * h * (1f - h);
    }

    static float SmoothMax(float a, float b, float k) => -SmoothMin(-a, -b, k);
}
