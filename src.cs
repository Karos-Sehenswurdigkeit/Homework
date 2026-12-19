using System;

public class GameUniverse
{
    public double UniverseRadius;
    public double VictoryRadius;
}

// A helper function to handle collision generally
public static class Collision
{
    public void Absorb(Orb largerOrb, Orb smallerOrb)
    {
        largerOrb.MassIncrease(smallerOrb.OrbMass);
        // TODO:
        // Add deconstruction for absorbed Orb
    }
}

// A helper function to collise the orb if it touches the edge
public static class Boundary
{
    public void IsTouchEdge(Orb orbEntity, double UniverseRadius)
    {
    }
}

// All Orb kinds are of one class
// For the Sun, use the IsStatic property
public abstract class Orb
{
    // HACK
    // Do we need a constructor?
    // I think we need one
    // Vote: (please fill in as comment)
    // Needed: XIAO, Mob
    // Not needed:
    public Vector2 PositionXY { get; set; }
    public bool IsStatic { get; init; }
    public double OrbMass { get; set; }
    public double OrbRadius
    {
       get{
           return MathF.Sqrt(OrbMass);
       }
    }

    public void MassIncrease(double inMass)
    {
        OrbMass += inMass;
    }
    public void MassDecrease(double outMass)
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
