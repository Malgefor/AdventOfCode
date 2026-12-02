using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class FailureTests
{
    [Fact]
    public async Task Run_PartThrowsNotImplemented_PrintsNotImplementedAndExitsZero()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2095, 3, "1");

        // Act
        var result = await harness.Run("2095", "3");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Part 1: not implemented"),
            () => result.Output.ShouldContain("Part 2: part 2 still runs ("));
    }

    [Fact]
    public async Task Run_PartThrows_PrintsExceptionWithStackTraceKeepsRunningAndExitsOne()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2095, 1, "1");
        harness.WriteInput(2095, 3, "1");

        // Act
        var result = await harness.Run("2095");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldContain("Part 1: ❌ System.InvalidOperationException: fixture crash"),
            () => result.Output.ShouldContain("at AdventOfCode2095.Day1.Day1.Part1("),
            () => result.Output.ShouldContain("Part 2: after the crash ("),
            () => result.Output.ShouldContain("Part 2: part 2 still runs ("));
    }

    [Fact]
    public async Task Run_PartReturnsNull_ReportsAnErrorAndExitsOne()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2095, 2, "1");

        // Act
        var result = await harness.Run("2095", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldMatch(@"Part 1: ❌ returned null \(\d+(\.\d+)? ms\)"),
            () => result.Output.ShouldContain("Part 2: after the null ("));
    }

    [Fact]
    public async Task Run_LegacyDayThrows_PrintsExceptionWithStackTraceKeepsRunningAndExitsOne()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.LegacyFailures, new NoNetworkHandler());

        // Act
        var result = await harness.Run("--all");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldContain("Part 1: before the crash ("),
            () => result.Output.ShouldContain("Part 2: ❌ System.InvalidOperationException: legacy crash"),
            () => result.Output.ShouldContain("at AdventOfCode2094.Day1.CrashingLegacyDay.PuzzleResults()"),
            () => result.Output.ShouldContain("Part 1: ❌ System.InvalidOperationException: eager legacy crash"),
            () => result.Output.ShouldContain("--- 2094 Day 4 ---"));
    }

    [Fact]
    public async Task Run_LegacyPartThrowsNotImplemented_PrintsNotImplementedAndExitsZero()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.LegacyFailures, new NoNetworkHandler());

        // Act
        var result = await harness.Run("2094", "3");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Part 1: finished part ("),
            () => result.Output.ShouldContain("Part 2: not implemented"));
    }

    [Fact]
    public async Task Run_LegacyPartReturnsNull_ReportsAnErrorAndExitsOne()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.LegacyFailures, new NoNetworkHandler());

        // Act
        var result = await harness.Run("2094", "4");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldMatch(@"Part 1: ❌ returned null \(\d+(\.\d+)? ms\)"),
            () => result.Output.ShouldContain("Part 2: after the null ("));
    }
}
