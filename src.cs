using System;

public class GameUniverse
{
    public double UniverseRadius;
    public double VictoryRadius;
}

public static class Collision
{
    public void Absorb(Orb largerOrb, Orb smallerOrb)
    {
        largerOrb.MassIncrease(smallerOrb.OrbMass);
        // TODO:
        // Add deconstruction for absorbed Orb
    }
}

public static class Boundary
{
    public void IsTouchEdge(Orb orbEntity, double UniverseRadius)
    {
    }
}

public abstract class Orb
{
    // HACK
    // Do we need a constructor?
    // I think we need one
    // Vote: (please fill in as comment)
    // Needed: XIAO,
    // Not needed:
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
