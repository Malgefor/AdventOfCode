using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class LegacyDayTests
{
    [Fact]
    public async Task Run_LegacyDay_PrintsEachYieldedAnswerReadFromItsEmbeddedInput()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("2097", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("--- 2097 Day 1 ---"),
            () => result.Output.ShouldMatch(@"Part 1: 7 \(\d+(\.\d+)? ms\)"),
            () => result.Output.ShouldMatch(@"Part 2: 12 \(\d+(\.\d+)? ms\)"));
    }

    [Fact]
    public async Task Run_LegacyDayWithPartFilter_StillRunsTheWholeDay()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("2097", "1", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Part 1: 7 ("),
            () => result.Output.ShouldContain("Part 2: 12 ("));
    }

    [Fact]
    public async Task Run_NoTargetAndLegacyDayIsHighest_RunsTheLegacyDay()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.LegacyLatest, new NoNetworkHandler());

        // Act
        var result = await harness.Run();

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("--- 2096 Day 2 ---"),
            () => result.Output.ShouldContain("Part 1: legacy latest ("),
            () => result.Output.ShouldNotContain("--- 2096 Day 1 ---"));
    }
}
