using Game.Core.Models;

namespace Game.Core.Interaction;

public interface IBoundaryRule
{
    /// <summary>
    /// Marks orbs with |Position| + Radius >= universeRadius as IsRemoved.
    /// Sun is exempt. Returns events; does NOT remove from list or change Status.
    /// </summary>
    IReadOnlyList<BoundaryEvent> Apply(IList<Orb> orbs, float universeRadius);
}
