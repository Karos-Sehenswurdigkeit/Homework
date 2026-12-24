using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Interaction;

/// <summary>
/// Resolves overlapping orb pairs using instant absorption with conservation of momentum.
/// Larger orb absorbs smaller orb; Sun stays static even after absorbing; equal-mass ties
/// are resolved deterministically by smaller Id absorbing larger Id.
/// </summary>
public sealed class MomentumAbsorptionResolver : ICollisionResolver
{
    private const float MassEpsilon = 1e-5f;

    public IReadOnlyList<AbsorptionEvent> Resolve(IList<Orb> orbs, GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(orbs);
        ArgumentNullException.ThrowIfNull(config);

        var events = new List<AbsorptionEvent>();

        for (int i = 0; i < orbs.Count; i++)
        {
            Orb first = orbs[i];
            if (first.IsRemoved)
            {
                continue;
            }

            for (int j = i + 1; j < orbs.Count; j++)
            {
                Orb second = orbs[j];
                if (second.IsRemoved || first.Id == second.Id)
                {
                    continue;
                }

                if (!Geometry.IsOverlapping(first, second))
                {
                    continue;
                }

                if (!TrySelectPair(first, second, out Orb? absorber, out Orb? absorbed))
                {
                    continue;
                }

                Absorb(absorber!, absorbed!);
                events.Add(new AbsorptionEvent(absorber!.Id, absorbed!.Id));

                if (first.IsRemoved)
                {
                    break;
                }
            }
        }

        return events;
    }

    private static bool TrySelectPair(Orb first, Orb second, out Orb? absorber, out Orb? absorbed)
    {
        if (first.IsStatic && second.IsStatic)
        {
            absorber = null;
            absorbed = null;
            return false;
        }

        if (first.IsStatic)
        {
            absorber = first;
            absorbed = second;
            return true;
        }

        if (second.IsStatic)
        {
            absorber = second;
            absorbed = first;
            return true;
        }

        float massDifference = first.Mass - second.Mass;
        if (massDifference > MassEpsilon)
        {
            absorber = first;
            absorbed = second;
        }
        else if (massDifference < -MassEpsilon)
        {
            absorber = second;
            absorbed = first;
        }
        else if (first.Id <= second.Id)
        {
            absorber = first;
            absorbed = second;
        }
        else
        {
            absorber = second;
            absorbed = first;
        }

        return true;
    }

    private static void Absorb(Orb absorber, Orb absorbed)
    {
        float absorbedMass = absorbed.Mass;
        float totalMass = absorber.Mass + absorbedMass;

        if (!absorber.IsStatic && totalMass > 0f)
        {
            Vector2 totalMomentum = (absorber.VelocityXY * absorber.Mass) + (absorbed.VelocityXY * absorbedMass);
            absorber.VelocityXY = totalMomentum / totalMass;
        }

        if (!absorber.IsStatic)
        {
            absorber.IncreaseMass(absorbedMass);
        }
        absorbed.MarkRemoved();
    }
}
