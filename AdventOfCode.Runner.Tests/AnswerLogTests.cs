using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class AnswerLogTests
{
    [Fact]
    public async Task Run_RealAnswerEqualsAcceptedAnswer_MarksItPassing()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteDayFile(2099, 1, "answers.txt", "1: 6 accepted\n");

        // Act
        var result = await harness.Run("2099", "1", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldMatch(@"Part 1: 6 \(\d+(\.\d+)? ms\) ✅"));
    }

    [Fact]
    public async Task Run_RealAnswerDiffersFromAcceptedAnswer_MarksRegressionWithAcceptedValueAndExitsOne()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteDayFile(2099, 1, "answers.txt", "1: 7 accepted\n2: 2 accepted\n");

        // Act
        var result = await harness.Run("2099", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldMatch(@"Part 1: 6 \(\d+(\.\d+)? ms\) ❌ accepted answer is 7"),
            () => result.Output.ShouldMatch(@"Part 2: 2 \(\d+(\.\d+)? ms\) ✅"));
    }

    [Fact]
    public async Task Run_NoAcceptedAnswerForPart_ShowsNoMarker()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteDayFile(2099, 1, "answers.txt", "1: 5 too low\n1: 9 wrong\n");

        // Act
        var result = await harness.Run("2099", "1", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldMatch(@"Part 1: 6 \(\d+(\.\d+)? ms\)\r?\n"),
            () => result.Output.ShouldNotContain("✅"),
            () => result.Output.ShouldNotContain("❌"));
    }

    [Fact]
    public async Task Run_LegacyDayWithAcceptedAnswers_MarksEachPart()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteDayFile(2097, 1, "answers.txt", "1: 7 accepted\n2: 13 accepted\n");

        // Act
        var result = await harness.Run("2097", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => result.Output.ShouldMatch(@"Part 1: 7 \(\d+(\.\d+)? ms\) ✅"),
            () => result.Output.ShouldMatch(@"Part 2: 12 \(\d+(\.\d+)? ms\) ❌ accepted answer is 13"));
    }

    [Fact]
    public async Task Run_LogWithCommentsBlankLinesVerdictsAndCrlf_ParsesEntriesAndWarnsAboutUnparseableLine()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 2, "a b\nc");
        var logPath = harness.WriteDayFile(
            2099,
            2,
            "answers.txt",
            "# backfilled by hand\r\n\r\n1: a b|c too high\r\n1: a b|c accepted\r\n1: a too low\r\nnot an entry\r\n3: 1 accepted\r\n");

        // Act
        var result = await harness.Run("2099", "2", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldMatch(@"Part 1: a b\|c \(\d+(\.\d+)? ms\) ✅"),
            () => result.Output.ShouldContain($"⚠ Ignored line 6 of {logPath}"),
            () => result.Output.ShouldContain($"⚠ Ignored line 7 of {logPath}"),
            () => result.Output.ShouldNotContain("line 1 of"),
            () => result.Output.ShouldNotContain("line 2 of"));
    }

    [Fact]
    public async Task Run_PartHasMoreThanOneAcceptedAnswer_WarnsOnceAndUsesTheFirst()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n3");
        var logPath = harness.WriteDayFile(2099, 1, "answers.txt", "1: 6 accepted\n1: 8 accepted\n");

        // Act
        var result = await harness.Run("2099", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain($"⚠ Part 1 has more than one accepted answer in {logPath}, using the first: 6"),
            () => result.Output.Split("more than one accepted").Length.ShouldBe(2),
            () => result.Output.ShouldMatch(@"Part 1: 6 \(\d+(\.\d+)? ms\) ✅"));
    }
}
