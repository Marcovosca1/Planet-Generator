using UnityEngine;

public class PlanetRandomizer : MonoBehaviour
{
    [Header("Current Seed")]
    [SerializeField] private int currentSeed;

    public event System.Action<int> OnPlanetRandomized;

    [Header("Planet Reference")]
    [SerializeField] private Planet planet;

    private void Awake()
    {
        if (planet == null)
            planet = GetComponent<Planet>();
    }

    public void RandomizePlanet()
    {
        currentSeed = UnityEngine.Random.Range(0, int.MaxValue);
        ApplySeedAndGenerate(currentSeed);
    }

    public void LoadSeed(int seed)
    {
        currentSeed = seed;
        ApplySeedAndGenerate(currentSeed);
    }

    public int GetCurrentSeed() => currentSeed;

    // ---------------------------------------------------------------
    private void ApplySeedAndGenerate(int seed)
    {
        UnityEngine.Random.InitState(seed);
        //planet.shapeSettings.noiseLayers[0].noiseSettings.seed = seed;
        planet.OnShapeSettingsUpdated();

        Debug.Log($"Planet randomized with seed: {seed}");

        OnPlanetRandomized?.Invoke(seed);
    }
}
