using System.Numerics;

namespace Osmos.Core.Models;

/// <summary>
/// Read-only projection of an orb for the UI layer.
/// Renderer/HUD must not cast this back to Orb or retain it across frames.
/// </summary>
public interface IOrbView
{
    int Id { get; }
    OrbKind Kind { get; }
    Vector2 PositionXY { get; }
    Vector2 VelocityXY { get; }
    float Mass { get; }
    float Radius { get; }
    bool IsStatic { get; }
    bool IsRemoved { get; }
}
