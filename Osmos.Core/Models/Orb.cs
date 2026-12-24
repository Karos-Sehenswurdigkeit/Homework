using System.Numerics;

namespace Osmos.Core.Models;

/// <summary>
/// Entity in the simulation. Created only via IOrbFactory (internal ctor).
/// Mutated only by Osmos.Core services and GameWorld.
/// </summary>
public sealed class Orb : IOrbView
{
    public const float MinMass = 1e-4f;

    private Vector2 _position;
    private Vector2 _velocity;

    public int Id { get; }
    public OrbKind Kind { get; }
    public float Density { get; }
    public float Mass { get; private set; }
    public bool IsRemoved { get; private set; }

    /// <summary>True iff Kind == Sun. Its position, mass, radius and zero velocity are invariant.</summary>
    public bool IsStatic => Kind == OrbKind.Sun;

    /// <summary>Derived from mass: Radius = sqrt(Mass / (Density * pi)). 2D disc.</summary>
    public float Radius => MathF.Sqrt(Mass / (Density * MathF.PI));

    public Vector2 PositionXY
    {
        get => _position;
        internal set
        {
            if (!IsFinite(value)) throw new ArgumentException("Position must be finite.", nameof(value));
            if (IsStatic && value != Vector2.Zero)
                throw new InvalidOperationException("The Sun cannot move from the origin.");
            _position = value;
        }
    }

    public Vector2 VelocityXY
    {
        get => _velocity;
        internal set
        {
            if (!IsFinite(value)) throw new ArgumentException("Velocity must be finite.", nameof(value));
            _velocity = Kind == OrbKind.Sun ? Vector2.Zero : value;
        }
    }

    internal Orb(int id, OrbKind kind, float density, float mass, Vector2 position, Vector2 velocity)
    {
        if (id < 0) throw new ArgumentOutOfRangeException(nameof(id));
        if (!Enum.IsDefined(typeof(OrbKind), kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (density <= 0f || !float.IsFinite(density)) throw new ArgumentOutOfRangeException(nameof(density));
        if (mass < MinMass || !float.IsFinite(mass)) throw new ArgumentOutOfRangeException(nameof(mass));
        if (!IsFinite(position)) throw new ArgumentException("Position must be finite.", nameof(position));
        if (kind == OrbKind.Sun && position != Vector2.Zero)
            throw new ArgumentException("The Sun must be created at the origin.", nameof(position));
        if (!IsFinite(velocity)) throw new ArgumentException("Velocity must be finite.", nameof(velocity));

        Id = id;
        Kind = kind;
        Density = density;
        Mass = mass;
        _position = position;
        _velocity = kind == OrbKind.Sun ? Vector2.Zero : velocity;
    }

    public void IncreaseMass(float inMass)
    {
        if (inMass < 0f || !float.IsFinite(inMass)) throw new ArgumentOutOfRangeException(nameof(inMass));
        if (IsStatic && inMass != 0f)
            throw new InvalidOperationException("The Sun's mass is fixed.");
        Mass += inMass;
    }

    public void DecreaseMass(float outMass)
    {
        if (outMass < 0f || !float.IsFinite(outMass)) throw new ArgumentOutOfRangeException(nameof(outMass));
        if (IsStatic && outMass != 0f)
            throw new InvalidOperationException("The Sun's mass is fixed.");
        Mass = MathF.Max(MinMass, Mass - outMass);
    }

    public void SetMass(float newMass)
    {
        if (newMass < MinMass || !float.IsFinite(newMass)) throw new ArgumentOutOfRangeException(nameof(newMass));
        if (IsStatic && newMass != Mass)
            throw new InvalidOperationException("The Sun's mass is fixed.");
        Mass = newMass;
    }

    public void MarkRemoved()
    {
        if (IsStatic)
            throw new InvalidOperationException("The Sun cannot be removed.");
        IsRemoved = true;
    }

    public static bool IsFinite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);
}
