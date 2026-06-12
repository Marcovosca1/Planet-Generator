using UnityEngine;

public static class NoiseFilterFactory
{
    public static INoiseFilter CreateNoiseFilter(NoiseSettings settings, int seed = 0)
    {
        switch (settings.filterType)
        {
            case NoiseSettings.FilterType.Simple:
                return new SimpleNoiseFilter(settings.simpleNoiseSettings, seed);
            case NoiseSettings.FilterType.Rigid:
                return new RigidNoiseFilter(settings.rigidNoiseSettings, seed);
            case NoiseSettings.FilterType.Crater:
                return new CraterNoiseFilter(settings.craterNoiseSettings, seed);
        }
        return null;
    }
}
