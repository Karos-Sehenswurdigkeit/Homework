using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Motion;

/// <summary>
/// Advances one dynamic orb by one time step using symplectic Euler integration.
/// Acceleration is supplied by the caller; this service does not compute forces,
/// apply interaction rules or own the simulation clock.
/// </summary>
public sealed class SymplecticEulerIntegrator
{
    public void Integrate(Orb orb, Vector2 acceleration, float deltaSeconds)
    {
        ArgumentNullException.ThrowIfNull(orb);

        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds),
                "Time step must be finite and positive.");
        if (!Orb.IsFinite(acceleration))
            throw new ArgumentException("Acceleration must be finite.", nameof(acceleration));

        if (orb.IsStatic || orb.IsRemoved)
            return;

        // Symplectic Euler: update velocity first, then position.
        Vector2 newVelocity = orb.VelocityXY + acceleration * deltaSeconds;
        Vector2 newPosition = orb.PositionXY + newVelocity * deltaSeconds;

        // Validate the entire new state before modifying the orb.
        if (!Orb.IsFinite(newVelocity) || !Orb.IsFinite(newPosition))
            throw new InvalidOperationException("Integration produced a non-finite state.");

        orb.VelocityXY = newVelocity;
        orb.PositionXY = newPosition;
    }
}
