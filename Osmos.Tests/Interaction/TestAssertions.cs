using System.Numerics;
using Xunit;

namespace Osmos.Tests.Interaction;

internal static class TestAssertions
{
    public const float DefaultTolerance = 1e-4f;

    public static void Close(float expected, float actual, float tolerance = DefaultTolerance)
    {
        Assert.True(
            MathF.Abs(expected - actual) <= tolerance,
            $"Expected {expected} (±{tolerance}), but got {actual}.");
    }

    public static void Close(Vector2 expected, Vector2 actual, float tolerance = DefaultTolerance)
    {
        float distance = Vector2.Distance(expected, actual);
        Assert.True(
            distance <= tolerance,
            $"Expected {expected} (±{tolerance}), but got {actual} (distance {distance}).");
    }
}
