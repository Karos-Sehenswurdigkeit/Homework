using Osmos.Core.Models;

namespace Osmos.Core.Game;

public interface IWinLoseEvaluator
{
    /// <summary>
    /// Lost if player.IsRemoved; otherwise Won if player.Radius >= config.WinRadius;
    /// otherwise Running. Lost takes priority. No side effects.
    /// </summary>
    GameStatus Evaluate(Orb player, GameConfig config);
}
