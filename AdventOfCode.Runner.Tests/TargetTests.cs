using System.Text.RegularExpressions;

using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class TargetTests
{
    [Fact]
    public async Task Run_YearAndDay_RunsBothPartsOfThatDayWithTheirTimings()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n");

        // Act
        var result = await harness.Run("2099", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("--- 2099 Day 1 ---"),
            () => result.Output.ShouldMatch(@"Part 1: 3 \(\d+(\.\d+)? ms\)"),
            () => result.Output.ShouldMatch(@"Part 2: 1\.5 \(\d+(\.\d+)? ms\)"),
            () => result.Output.ShouldNotContain("2099 Day 2"));
    }

    [Fact]
    public async Task Run_YearDayAndPart_RunsOnlyThatPart()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n");

        // Act
        var result = await harness.Run("2099", "1", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Part 2: 1.5 ("),
            () => result.Output.ShouldNotContain("Part 1:"));
    }

    [Fact]
    public async Task Run_YearOnly_RunsEveryDayOfThatYearInOrder()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("2099");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.IndexOf("--- 2099 Day 1 ---", StringComparison.Ordinal).ShouldBeGreaterThanOrEqualTo(0),
            () => result.Output.IndexOf("--- 2099 Day 2 ---", StringComparison.Ordinal)
                .ShouldBeGreaterThan(result.Output.IndexOf("--- 2099 Day 1 ---", StringComparison.Ordinal)),
            () => result.Output.ShouldNotContain("2098 Day 25"));
    }

    [Fact]
    public async Task Run_AllFlag_RunsEveryDayOfEveryYear()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("--all");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("--- 2098 Day 25 ---"),
            () => result.Output.ShouldContain("--- 2099 Day 1 ---"),
            () => result.Output.ShouldContain("--- 2099 Day 2 ---"));
    }

    [Fact]
    public async Task Run_NoArguments_RunsOnlyTheHighestYearThenHighestDay()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run();

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("--- 2099 Day 2 ---"),
            () => result.Output.ShouldNotContain("2099 Day 1 "),
            () => result.Output.ShouldNotContain("2098 Day 25"));
    }

    [Fact]
    public async Task Run_DayNamespaceWithAbstractAndConstructorlessDays_RunsOnlyTheRunnableDay()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n");

        // Act
        var result = await harness.Run("2099", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => Regex.Count(result.Output, "--- 2099 Day 1 ---").ShouldBe(1),
            () => result.Output.ShouldNotContain("abstract part"));
    }

    [Fact]
    public async Task Run_DayWithoutDayClass_ReportsItAndExitsWithUsageCode()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("2099", "24");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("No day found for 2099 day 24"));
    }
}
