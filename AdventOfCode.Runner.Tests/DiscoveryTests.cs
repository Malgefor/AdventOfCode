using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class DiscoveryTests
{
    [Fact]
    public async Task Run_DayTypesInMismatchedNamespaces_WarnsNamingEachTypeAndIgnoresThem()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.Misnamespaced, new NoNetworkHandler());
        harness.WriteInput(2093, 1, "1");

        // Act
        var result = await harness.Run("--all");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("⚠ Ignored AdventOfCode2093.Days.Day2.TypoDay"),
            () => result.Output.ShouldContain("⚠ Ignored AdventOfCode2093.DayThree.LegacyTypoDay"),
            () => result.Output.ShouldContain("Part 1: well named ("),
            () => result.Output.ShouldNotContain("should be ignored"));
    }

    [Fact]
    public async Task Run_DayNumberWithLeadingZeroOrZero_WarnsAndIgnoresTheDay()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.Misnamespaced, new NoNetworkHandler());

        // Act
        var result = await harness.Run("--all");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("⚠ Ignored AdventOfCode2093.Day04.LeadingZeroDay"),
            () => result.Output.ShouldContain("⚠ Ignored AdventOfCode2093.Day0.DayZero"),
            () => result.Output.ShouldNotContain("--- 2093 Day 4 ---"),
            () => result.Output.ShouldNotContain("--- 2093 Day 0 ---"));
    }

    [Fact]
    public async Task Run_TargetDayOnlyInMismatchedNamespace_WarnsBeforeReportingTheDayMissing()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.Misnamespaced, new NoNetworkHandler());

        // Act
        var result = await harness.Run("2093", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("⚠ Ignored AdventOfCode2093.Days.Day2.TypoDay"),
            () => result.Output.ShouldContain("No day found for 2093 day 2"));
    }

    [Fact]
    public async Task Run_TwoTypesClaimTheSameDay_ReportsBothTypesRunsNothingAndExitsTwo()
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.Duplicates, new NoNetworkHandler());
        harness.WriteInput(2092, 2, "1");

        // Act
        var result = await harness.Run("2092", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("2092 Day 1 is claimed by more than one type"),
            () => result.Output.ShouldContain("AdventOfCode2092.Day1.Day1"),
            () => result.Output.ShouldContain("AdventOfCode2092.Day1.LegacyDay1"),
            () => result.Output.ShouldNotContain("--- "));
    }
}
