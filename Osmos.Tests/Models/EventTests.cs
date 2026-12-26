using System.Numerics;
using Osmos.Core.Models;
using Osmos.Tests.Support;
using Xunit;

namespace Osmos.Tests.Models;

public class EventTests
{
    [Fact]
    public void SplitResult_Ok_CarriesEnemyAndPlayerState()
    {
        var enemy = TestOrbBuilder.Enemy(mass: 25f);
        var r = SplitResult.Ok(enemy, newPlayerMass: 75f, newPlayerVelocity: new Vector2(-1f, 0f));
        Assert.True(r.Success);
        Assert.Same(enemy, r.NewEnemy);
        AssertNear.Equal(75f, r.NewPlayerMass);
        AssertNear.Equal(new Vector2(-1f, 0f), r.NewPlayerVelocity);
        Assert.Null(r.FailureReason);
    }

    [Fact]
    public void SplitResult_Fail_CarriesReason()
    {
        var r = SplitResult.Fail("cooldown");
        Assert.False(r.Success);
        Assert.Null(r.NewEnemy);
        Assert.Equal("cooldown", r.FailureReason);
    }

    [Fact]
    public void AbsorptionEvent_ValueEquality()
    {
        var a = new AbsorptionEvent(1, 2);
        var b = new AbsorptionEvent(1, 2);
        Assert.Equal(a, b);
    }
}
