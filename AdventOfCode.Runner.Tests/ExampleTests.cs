using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class ExampleTests
{
    [Fact]
    public async Task Run_AllExamplesPass_PrintsEachInDeclarationOrderThenRunsRealInput()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteDayFile(2091, 1, "example.txt", "1\n2\n3\n");
        harness.WriteDayFile(2091, 1, "example2.txt", "4\n5\n6\n");
        harness.WriteInput(2091, 1, "10\n20");

        // Act
        var result = await harness.Run("2091", "1", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldMatch(
                @"Part 1 example example\.txt: ✅ 6 \(\d+(\.\d+)? ms\)\r?\n" +
                @"Part 1 example example2\.txt: ✅ 15 \(\d+(\.\d+)? ms\)\r?\n" +
                @"Part 1: 30 \(\d+(\.\d+)? ms\)"));
    }

    [Fact]
    public async Task Run_ExampleFails_ShowsExpectedVersusActualSkipsRealInputRunsOtherPartAndExitsOne()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteDayFile(2091, 1, "example.txt", "1\n2\n3\n");
        harness.WriteDayFile(2091, 1, "example2.txt", "4\n5\n6\n");
        harness.WriteInput(2091, 1, "10\n20");

        // Act
        var result = await harness.Run("2091", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldContain("Part 1: 30 ("),
            () => result.Output.ShouldMatch(@"Part 2 example example\.txt: ❌ expected 99, got 3 \(\d+(\.\d+)? ms\)"),
            () => result.Output.ShouldNotContain("Part 2: "));
    }

    [Fact]
    public async Task Run_MissingExampleFile_WarnsWithFullPathSkipsRealInputAndExitsZero()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var examplePath = Path.Combine(harness.DayFolder(2091, 1), "example.txt");
        harness.WriteDayFile(2091, 1, "example2.txt", "4\n5\n6\n");
        harness.WriteInput(2091, 1, "10\n20");

        // Act
        var result = await harness.Run("2091", "1", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain($"Part 1 example example.txt: ⚠ No example, paste it into {examplePath}"),
            () => result.Output.ShouldContain("Part 1 example example2.txt: ✅ 15 ("),
            () => result.Output.ShouldNotContain("Part 1: "));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\r\n")]
    public async Task Run_EmptyExampleFile_WarnsWithFullPathSkipsRealInputAndExitsZero(string content)
    {
        // Arrange
        using var harness = new RunnerHarness();
        var examplePath = harness.WriteDayFile(2091, 1, "example.txt", content);
        harness.WriteDayFile(2091, 1, "example2.txt", "4\n5\n6\n");
        harness.WriteInput(2091, 1, "10\n20");

        // Act
        var result = await harness.Run("2091", "1", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain($"Part 1 example example.txt: ⚠ No example, paste it into {examplePath}"),
            () => result.Output.ShouldContain("Part 1 example example2.txt: ✅ 15 ("),
            () => result.Output.ShouldNotContain("Part 1: "));
    }

    [Fact]
    public async Task Run_PartDependsOnIsExample_GetsTrueForExamplesAndFalseForRealInput()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteDayFile(2091, 2, "example.txt", "a\n");
        harness.WriteInput(2091, 2, "a\nb\nc");

        // Act
        var result = await harness.Run("2091", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Part 1 example example.txt: ✅ 10 ("),
            () => result.Output.ShouldContain("Part 1: 3000 ("),
            () => result.Output.ShouldContain("Part 2: no examples, example run: False ("),
            () => result.Output.ShouldNotContain("Part 2 example"));
    }

    [Fact]
    public async Task Run_ExampleThrowsNotImplemented_PrintsNotImplementedStopsThePartAndExitsZero()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteDayFile(2091, 3, "example.txt", "1");
        harness.WriteDayFile(2091, 3, "example2.txt", "2");
        harness.WriteInput(2091, 3, "1");

        // Act
        var result = await harness.Run("2091", "3", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Part 1: not implemented"),
            () => result.Output.ShouldNotContain("example2.txt"));
    }

    [Fact]
    public async Task Run_ExampleThrows_PrintsExceptionWithStackTraceStopsThePartAndExitsOne()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteDayFile(2091, 3, "example.txt", "1");
        harness.WriteDayFile(2091, 3, "example2.txt", "2");
        harness.WriteInput(2091, 3, "1");

        // Act
        var result = await harness.Run("2091", "3");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldContain("Part 1: not implemented"),
            () => result.Output.ShouldContain("Part 2: ❌ System.InvalidOperationException: example crash"),
            () => result.Output.ShouldContain("at AdventOfCode2091.Day3.Day3.Part2("),
            () => result.Output.ShouldNotContain("example2.txt"));
    }
}
