using System;

public class GameUniverse
{
    public double UniverseRadius;
    public double WinRadius;
}

// TODO :
// Need to add common method for Orb
// For example, take in other Orbs and grow, etc.
public abstract class Orb
{
    public double OrbRadius;
    public double OrbMass;
}

public class PlayerOrb : Orb
{

}

public class EnemyOrb : Orb
{

}

public class SunOrb : Orb
{
    public bool IsStatic = true;
    public double GravityForce;
}

public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Hello, World!");
    }
}
