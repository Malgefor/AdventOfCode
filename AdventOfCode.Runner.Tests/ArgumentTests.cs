using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class ArgumentTests
{
    [Theory]
    [InlineData("abc")]
    [InlineData("2099", "x")]
    [InlineData("2099", "1", "3")]
    [InlineData("2099", "1", "1", "1")]
    [InlineData("--bogus")]
    [InlineData("--all", "2099")]
    public async Task Run_InvalidArguments_PrintsUsageAndExitsWithUsageCode(params string[] args)
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run(args);

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("Usage: AdventOfCode.Runner"),
            () => result.Output.ShouldNotContain("--- "));
    }
}
