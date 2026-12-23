using System.Numerics;

namespace Osmos.Core.Models;

public readonly record struct AbsorptionEvent(int AbsorberId, int AbsorbedId);

public readonly record struct BoundaryEvent(int OrbId, OrbKind Kind);

public readonly record struct SplitResult
{
    public bool Success { get; init; }
    public Orb? NewEnemy { get; init; }
    public float NewPlayerMass { get; init; }
    public Vector2 NewPlayerVelocity { get; init; }
    public string? FailureReason { get; init; }

    public static SplitResult Ok(Orb newEnemy, float newPlayerMass, Vector2 newPlayerVelocity) =>
        new()
        {
            Success = true,
            NewEnemy = newEnemy,
            NewPlayerMass = newPlayerMass,
            NewPlayerVelocity = newPlayerVelocity
        };

    public static SplitResult Fail(string reason) =>
        new() { Success = false, FailureReason = reason };
}

public sealed class GameEndedEventArgs : EventArgs
{
    public GameStatus Status { get; }
    public GameEndedEventArgs(GameStatus status) => Status = status;
}

public sealed class OrbAbsorbedEventArgs : EventArgs
{
    public int AbsorberId { get; }
    public int AbsorbedId { get; }
    public OrbAbsorbedEventArgs(int absorberId, int absorbedId)
    {
        AbsorberId = absorberId;
        AbsorbedId = absorbedId;
    }
}

public sealed class PlayerSplitEventArgs : EventArgs
{
    public int NewEnemyId { get; }
    public PlayerSplitEventArgs(int newEnemyId) => NewEnemyId = newEnemyId;
}
