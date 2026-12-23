using Osmos.Core.Models;

namespace Osmos.Core.Interaction;

public interface ICollisionResolver
{
    /// <summary>
    /// Detects overlapping pairs, larger absorbs smaller, updates momentum and mass,
    /// marks absorbed orbs IsRemoved. Does NOT remove from the list or raise events.
    /// Sun absorbs but stays static. Equal-mass tie rule is config-defined.
    /// </summary>
    IReadOnlyList<AbsorptionEvent> Resolve(IList<Orb> orbs, GameConfig config);
}
