using System;

public class GameUniverse
{
    public double UniverseRadius;
    public double WinRadius;
}

public class Collision
{
    public void Absorb(Orb largerOrb, Orb smallerOrb)
    {
    }
}

// TODO :
// Need to add common method for Orb
// For example, take in other Orbs and grow, etc.
public abstract class Orb
{
    // HACK
    // Do we need a constructor?
    public bool IsStatic { get; init; }
    public double OrbMass { get; set; }
    public double OrbRadius => Math.Sqrt(OrbMass);
}

public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Hello, World!");
    }
}
