using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class AcceptTests
{
    [Fact]
    public async Task Run_AcceptExplicitPart_RunsOnlyThatPartAndCreatesTheLog()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        var logPath = Path.Combine(harness.DayFolder(2099, 1), "answers.txt");

        // Act
        var result = await harness.Run("--accept", "2099", "1", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldNotContain("Part 1:"),
            () => result.Output.ShouldContain($"Recorded part 2: 2 accepted in {logPath}"),
            () => ReadLog(logPath).ShouldBe("2: 2 accepted\n"));
    }

    [Fact]
    public async Task Run_AcceptWithoutPart_TargetsFirstPartWithoutAcceptedAnswer()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        var logPath = harness.WriteDayFile(2099, 1, "answers.txt", "1: 5 wrong\n1: 6 accepted\n");

        // Act
        var result = await harness.Run("2099", "1", "--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldNotContain("Part 1:"),
            () => result.Output.ShouldContain("Part 2: 2 ("),
            () => ReadLog(logPath).ShouldBe("1: 5 wrong\n1: 6 accepted\n2: 2 accepted\n"));
    }

    [Fact]
    public async Task Run_AcceptWithoutTarget_RecordsPartOneOfTheLatestDay()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 2, "x\ny");
        var logPath = Path.Combine(harness.DayFolder(2099, 2), "answers.txt");

        // Act
        var result = await harness.Run("--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("--- 2099 Day 2 ---"),
            () => result.Output.ShouldNotContain("Part 2:"),
            () => ReadLog(logPath).ShouldBe("1: x|y accepted\n"));
    }

    [Fact]
    public async Task Run_AcceptWhenBothPartsAccepted_SaysSoRunsNothingAndLeavesLogUnchanged()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        var logPath = harness.WriteDayFile(2099, 1, "answers.txt", "1: 6 accepted\n2: 2 accepted\n");

        // Act
        var result = await harness.Run("2099", "1", "--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Both parts are already accepted, nothing to record"),
            () => result.Output.ShouldNotContain("Part "),
            () => ReadLog(logPath).ShouldBe("1: 6 accepted\n2: 2 accepted\n"));
    }

    [Fact]
    public async Task Run_AcceptExplicitPartThatIsAlreadyAccepted_RunsItButRecordsNothing()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        var logPath = harness.WriteDayFile(2099, 1, "answers.txt", "1: 6 accepted\n");

        // Act
        var result = await harness.Run("2099", "1", "1", "--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldMatch(@"Part 1: 6 \(\d+(\.\d+)? ms\) ✅"),
            () => result.Output.ShouldContain("Nothing recorded for part 1: it already has an accepted answer: 6"),
            () => ReadLog(logPath).ShouldBe("1: 6 accepted\n"));
    }

    [Fact]
    public async Task Run_AcceptOnLogWithoutTrailingNewline_AppendsOnItsOwnLine()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        var logPath = harness.WriteDayFile(2099, 1, "answers.txt", "1: 6 accepted");

        // Act
        var result = await harness.Run("2099", "1", "--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => ReadLog(logPath).ShouldBe("1: 6 accepted\n2: 2 accepted\n"));
    }

    [Theory]
    [InlineData(2091, 1, 2, true, "its examples didn't pass", 1)]
    [InlineData(2091, 1, 1, false, "its examples didn't pass", 0)]
    [InlineData(2099, 1, 1, false, "there's no input", 0)]
    [InlineData(2095, 3, 1, true, "it's not implemented", 0)]
    [InlineData(2095, 2, 1, true, "it returned null", 1)]
    [InlineData(2095, 1, 1, true, "it threw an exception", 1)]
    public async Task Run_AcceptWithoutRealAnswer_SaysWhyAndRecordsNothing(
        int year, int day, int part, bool withExampleAndInput, string reason, int exitCode)
    {
        // Arrange
        using var harness = new RunnerHarness();
        if (withExampleAndInput)
        {
            harness.WriteDayFile(year, day, "example.txt", "1\n2\n3");
            harness.WriteInput(year, day, "1\n2\n3");
        }

        // Act
        var result = await harness.Run($"{year}", $"{day}", $"{part}", "--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(exitCode),
            () => result.Output.ShouldContain($"Nothing recorded for part {part}: {reason}"),
            () => File.Exists(Path.Combine(harness.DayFolder(year, day), "answers.txt")).ShouldBeFalse());
    }

    [Theory]
    [InlineData("--accept", "--all")]
    [InlineData("2099", "--accept")]
    public async Task Run_AcceptWithoutSingleDayTarget_PrintsUsageAndExitsWithUsageCode(params string[] args)
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run(args);

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("--accept needs a single day"),
            () => result.Output.ShouldContain("Usage: AdventOfCode.Runner"),
            () => result.Output.ShouldNotContain("--- "));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Run_AcceptAnswerSpanningLines_SaysWhyAndRecordsNothing(int part)
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2090, 1, "AB\nCD");

        // Act
        var result = await harness.Run("2090", "1", $"{part}", "--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain(
                $"Nothing recorded for part {part}: its answer spans more than one line, which answers.txt can't hold"),
            () => File.Exists(Path.Combine(harness.DayFolder(2090, 1), "answers.txt")).ShouldBeFalse());
    }

    [Fact]
    public async Task Run_AcceptOnLegacyDay_RefusesWithUsageCodeAndRunsNothing()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("2097", "1", "--accept");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("--accept doesn't work on 2097 Day 1: legacy days only support plain runs"),
            () => result.Output.ShouldNotContain("--- "),
            () => File.Exists(Path.Combine(harness.DayFolder(2097, 1), "answers.txt")).ShouldBeFalse());
    }

    private static string ReadLog(string path) => File.ReadAllText(path).ReplaceLineEndings("\n");
}
