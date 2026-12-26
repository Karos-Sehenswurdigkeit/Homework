using Osmos.Core.Models;

namespace Osmos.Core.Interaction;

public interface ICollisionResolver
{
    /// <summary>
    /// Detects overlapping pairs, larger absorbs smaller, updates momentum and mass,
    /// marks absorbed orbs IsRemoved. Does NOT remove from the list or raise events.
    /// Sun absorbs but stays static. For equal-mass ties within tolerance,
    /// the orb with the smaller Id absorbs the larger Id.
    /// </summary>
    IReadOnlyList<AbsorptionEvent> Resolve(IList<Orb> orbs, GameConfig config);
}
