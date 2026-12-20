using System;

public class GameUniverse
{
    public float UniverseRadius;
    public float VictoryRadius;
}

// A helper function to handle collision generally
public static class Collision
{
    public static void Absorb(Orb largerOrb, Orb smallerOrb)
    {
        largerOrb.MassIncrease(smallerOrb.OrbMass);
        // TODO:
        // Add deconstruction for absorbed Orb
    }
}

// A helper function to collise the orb if it touches the edge
public static class Boundary
{
    public static void IsTouchEdge(Orb orbEntity, float UniverseRadius)
    {
    }
}

// All Orb kinds are of one class
// For the Sun, use the IsStatic property
public class Orb
{
    // HACK
    // Do we need a constructor?
    // I think we need one
    // Vote: (please fill in as comment)
    // Needed: XIAO, Mob
    // Not needed:
    public bool IsStatic { get; init; }
    public float OrbMass { get; set; }
    public float OrbRadius
    {
       get{
           return MathF.Sqrt(OrbMass);
       }
    }

    public void MassIncrease(float inMass)
    {
        OrbMass += inMass;
    }
    public void MassDecrease(float outMass)
    {
        OrbMass -= outMass;
    }
}

public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Hello, World!");
    }
}
