using System.Security.Cryptography;

public class SeedManager
{
    private static int _seed;
    private static bool _initialized;
    private static int _accessCount = 0;

    public static int Seed
    {
        get
        {
            if (_initialized)
            {
                Initialize();
            }
            return _seed;
        }
    }

    public static void Initialize(int seed)
    {
        if (_initialized)
            return;

        if (seed < 0)
        {
            Godot.GD.PrintErr(
                "Warning: SeedManager.Initialize called with negative seed. Converting to positive."
            );
        }

        _seed = System.Math.Abs(seed); // SEED SHOULD NEVER BE < 0 (This creates problems when used with modulo for indexing)
        _initialized = true;
    }

    public static void Initialize()
    {
        if (_initialized)
            return;
        _seed = RandomNumberGenerator.GetInt32(0, int.MaxValue); // SEED SHOULD NEVER BE < 0 (This creates problems when used with modulo for indexing)
        _initialized = true;
    }

    public static int NextSeed()
    {
        _accessCount++;
        return _seed + _accessCount * 9973; // Using a prime number to reduce patterns
    }
}
