using System.Numerics;
using Xunit;

namespace Osmos.Tests.Support;

public static class AssertNear
{
    public const float Tol = 1e-3f;

    public static void Equal(float expected, float actual, float tol = Tol) =>
        Assert.True(MathF.Abs(expected - actual) <= tol,
            $"Expected {expected}, got {actual} (tol {tol}).");
    public static void Equal(Vector2 expected, Vector2 actual, float tol = Tol)
    {
        Equal(expected.X, actual.X, tol);
        Equal(expected.Y, actual.Y, tol);
    }
}
