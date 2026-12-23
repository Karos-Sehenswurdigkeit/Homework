using System.Numerics;
using Osmos.Core.Models;

namespace Osmos.Core.Game;

/// <summary>
/// The only surface the WPF layer may use to read state and send commands.
/// </summary>
public interface IGameSimulation
{
    GameStatus Status { get; }
    GameConfig Config { get; }
    IOrbView Player { get; }
    IOrbView Sun { get; }

    /// <summary>All active orbs including Sun and Player. Excludes removed orbs.</summary>
    IReadOnlyList<IOrbView> Orbs { get; }

    float UniverseRadius { get; }
    float WinRadius { get; }

    void Step(float fixedDeltaSeconds);

    /// <summary>World-space direction from player toward mouse. Normalized inside Core.</summary>
    SplitResult RequestSplit(Vector2 worldDirection);

    /// <summary>Rebuilds initial stage from Config; resets status, cooldown, IDs, RNG.</summary>
    void Reset();

    event EventHandler<GameEndedEventArgs>? GameEnded;
    event EventHandler<OrbAbsorbedEventArgs>? OrbAbsorbed;
    event EventHandler<PlayerSplitEventArgs>? PlayerSplit;
}
