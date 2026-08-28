using Orbit.Core.Intelligence;

namespace Orbit.Tests;

public class MathTests
{
    [Fact]
    public void Simple_addition()
    {
        Assert.True(OrbitMathSolver.TrySolve("2+2", out var a));
        Assert.Equal("2 + 2 = 4", a);
    }

    [Fact]
    public void What_is_times()
    {
        Assert.True(OrbitMathSolver.TrySolve("what is 15 times 7", out var a));
        Assert.Equal("15 × 7 = 105", a);
    }

    [Fact]
    public void Parentheses_expression()
    {
        Assert.True(OrbitMathSolver.TrySolve("(10+5)*2", out var a));
        Assert.Equal("(10 + 5) × 2 = 30", a);
    }

    [Fact]
    public void Power_expression()
    {
        Assert.True(OrbitMathSolver.TrySolve("2^8", out var a));
        Assert.Equal("2 ^ 8 = 256", a);
    }
}
