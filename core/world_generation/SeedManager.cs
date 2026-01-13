using System;
using Godot;

public partial class SeedManager : Node
{
    private static SeedManager _instance;

    private int _seed;
    private bool _initialized;
    private int _accessCount;

    public override void _EnterTree()
    {
        if (_instance == null)
            _instance = this;
        else
        {
            GD.PushError(
                "Multiple SeedManager instances detected. There should only be one SeedManager in the scene tree."
            );
            QueueFree();
        }
    }

    public static SeedManager Instance
    {
        get
        {
            if (_instance == null)
                throw new InvalidOperationException(
                    "SeedManager instance not found. Add it to the scene tree or set it as an Autoload."
                );
            return _instance;
        }
    }

    public int Seed
    {
        get
        {
            if (!_initialized)
                Initialize(); // lazy random init
            return _seed;
        }
    }

    public void Initialize(int seed)
    {
        if (_initialized)
            return;

        if (seed < 0)
            GD.PrintErr(
                "Warning: SeedManager.Initialize called with negative seed. Converting to positive."
            );

        _seed = Math.Abs(seed);
        _initialized = true;
        _accessCount = 0;
    }

    public void Initialize()
    {
        if (_initialized)
            return;

        _seed = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, int.MaxValue);
        _initialized = true;
        _accessCount = 0;
    }

    public int NextSeed()
    {
        if (!_initialized)
            Initialize();

        _accessCount++;
        return _seed + _accessCount * 9973; // prime step
    }
}
