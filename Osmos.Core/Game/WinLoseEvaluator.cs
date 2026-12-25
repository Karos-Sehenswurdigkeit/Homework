using Osmos.Core.Models;

namespace Osmos.Core.Game;

/// <summary>
/// Pure win/loss evaluator: Lost takes priority if the player is removed,
/// otherwise Won when player.Radius >= config.WinRadius, else Running.
/// </summary>
public sealed class WinLoseEvaluator : IWinLoseEvaluator
{
    public GameStatus Evaluate(Orb player, GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(config);

        if (player.IsRemoved)
        {
            return GameStatus.Lost;
        }

        if (player.Radius >= config.WinRadius)
        {
            return GameStatus.Won;
        }

        return GameStatus.Running;
    }
}
