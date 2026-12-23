using Osmos.Core.Models;

namespace Osmos.Core.Interaction;

/// <summary>
/// Absorbs non-static orbs that reach or cross the circular universe boundary.
/// Sun orbs are exempt. Orbs are marked removed without altering the list or GameStatus.
/// </summary>
public sealed class BoundaryAbsorber : IBoundaryRule
{
    public IReadOnlyList<BoundaryEvent> Apply(IList<Orb> orbs, float universeRadius)
    {
        ArgumentNullException.ThrowIfNull(orbs);
        if (!float.IsFinite(universeRadius) || universeRadius <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(universeRadius), "Universe radius must be finite and positive.");
        }

        var events = new List<BoundaryEvent>();

        for (int i = 0; i < orbs.Count; i++)
        {
            Orb orb = orbs[i];
            if (orb.IsRemoved || orb.IsStatic)
            {
                continue;
            }

            if (Geometry.IsOutside(orb, universeRadius))
            {
                orb.MarkRemoved();
                events.Add(new BoundaryEvent(orb.Id, orb.Kind));
            }
        }

        return events;
    }
}
