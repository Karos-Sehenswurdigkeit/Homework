using System.Numerics;
using Osmos.Core.Game;
using Osmos.Core.Models;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Game;

public sealed class WinLoseEvaluatorTests
{
    [Fact]
    public void Evaluate_ActivePlayerBelowWinRadius_ReturnsRunning()
    {
        var config = GameConfig.Default;
        var player = TestOrbBuilder.Player(mass: config.PlayerInitialMass, density: config.Density);
        var evaluator = new WinLoseEvaluator();

        Assert.True(player.Radius < config.WinRadius);
        Assert.Equal(GameStatus.Running, evaluator.Evaluate(player, config));
    }

    [Fact]
    public void Evaluate_ActivePlayerAtExactWinRadius_ReturnsWon()
    {
        const float winRadius = 10f;
        const float density = 1f;
        float exactWinMass = density * MathF.PI * winRadius * winRadius;
        var config = GameConfig.Default with { Density = density, WinRadius = winRadius };
        var player = TestOrbBuilder.Player(mass: exactWinMass, density: density);
        var evaluator = new WinLoseEvaluator();

        AssertNear.Equal(winRadius, player.Radius);
        Assert.Equal(GameStatus.Won, evaluator.Evaluate(player, config));
    }

    [Fact]
    public void Evaluate_ActivePlayerAboveWinRadius_ReturnsWon()
    {
        const float winRadius = 10f;
        const float density = 1f;
        float largerMass = density * MathF.PI * (winRadius + 2f) * (winRadius + 2f);
        var config = GameConfig.Default with { Density = density, WinRadius = winRadius };
        var player = TestOrbBuilder.Player(mass: largerMass, density: density);
        var evaluator = new WinLoseEvaluator();

        Assert.Equal(GameStatus.Won, evaluator.Evaluate(player, config));
    }

    [Fact]
    public void Evaluate_RemovedPlayerBelowWinRadius_ReturnsLost()
    {
        var config = GameConfig.Default;
        var player = TestOrbBuilder.Player(mass: config.PlayerInitialMass, density: config.Density);
        player.MarkRemoved();
        var evaluator = new WinLoseEvaluator();

        Assert.Equal(GameStatus.Lost, evaluator.Evaluate(player, config));
    }

    [Fact]
    public void Evaluate_RemovedPlayerAtOrAboveWinRadius_LostTakesPriorityOverWon()
    {
        const float winRadius = 10f;
        const float density = 1f;
        float winMass = density * MathF.PI * winRadius * winRadius;
        var config = GameConfig.Default with { Density = density, WinRadius = winRadius };
        var player = TestOrbBuilder.Player(mass: winMass * 1.5f, density: density);
        player.MarkRemoved();
        var evaluator = new WinLoseEvaluator();

        Assert.True(player.Radius >= config.WinRadius);
        Assert.Equal(GameStatus.Lost, evaluator.Evaluate(player, config));
    }

    [Fact]
    public void Evaluate_DoesNotMutatePlayerOrConfig()
    {
        var config = GameConfig.Default;
        var position = new Vector2(10f, 20f);
        var velocity = new Vector2(3f, -4f);
        var player = TestOrbBuilder.Player(pos: position, vel: velocity, mass: 25f, density: config.Density);
        var evaluator = new WinLoseEvaluator();

        _ = evaluator.Evaluate(player, config);

        AssertNear.Equal(position, player.PositionXY);
        AssertNear.Equal(velocity, player.VelocityXY);
        AssertNear.Equal(25f, player.Mass);
        Assert.False(player.IsRemoved);
    }

    [Fact]
    public void Evaluate_NullArguments_ThrowsArgumentNullException()
    {
        var config = GameConfig.Default;
        var player = TestOrbBuilder.Player();
        var evaluator = new WinLoseEvaluator();

        Assert.Throws<ArgumentNullException>(() => evaluator.Evaluate(null!, config));
        Assert.Throws<ArgumentNullException>(() => evaluator.Evaluate(player, null!));
    }
}
