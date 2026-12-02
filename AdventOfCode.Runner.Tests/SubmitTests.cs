using System.Net;

using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class SubmitTests
{
    [Fact]
    public async Task Run_SubmitRightAnswer_PostsFormWithSessionCookieAndLogsAccepted()
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteSession("  cookie123 \n");
        var logPath = Path.Combine(harness.DayFolder(2099, 1), "answers.txt");

        // Act
        var result = await harness.Run("2099", "1", "--submit");

        // Assert
        var request = aoc.Requests.ShouldHaveSingleItem();
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldNotContain("Part 2:"),
            () => result.Output.ShouldContain(AocPages.RightAnswerSentence),
            () => ReadLog(logPath).ShouldBe("1: 6 accepted\n"),
            () => request.Method.ShouldBe(HttpMethod.Post),
            () => request.Uri.ShouldBe(new Uri("https://adventofcode.com/2099/day/1/answer")),
            () => request.ContentType.ShouldBe("application/x-www-form-urlencoded"),
            () => request.Body.ShouldBe("level=1&answer=6"),
            () => request.Cookie.ShouldBe("session=cookie123"),
            () => request.UserAgent.ShouldContain("AdventOfCode.Runner"),
            () => request.UserAgent.ShouldContain("github.com/Malgefor/AdventOfCode"),
            () => request.UserAgent.ShouldNotContain("@"));
    }

    [Theory]
    [InlineData(AocPages.TooHighSentence, "too high")]
    [InlineData(AocPages.TooLowSentence, "too low")]
    [InlineData(AocPages.WrongSentence, "wrong")]
    public async Task Run_SubmitWrongAnswer_PrintsSentenceLogsVerdictAndFails(string sentence, string verdict)
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(sentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteSession("cookie123");
        var logPath = harness.WriteDayFile(2099, 1, "answers.txt", "1: 5 wrong\n");

        // Act
        var result = await harness.Run("2099", "1", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(1),
            () => aoc.Requests.ShouldHaveSingleItem(),
            () => result.Output.ShouldContain(sentence),
            () => result.Output.ShouldContain($"Recorded part 1: 6 {verdict} in {logPath}"),
            () => ReadLog(logPath).ShouldBe($"1: 5 wrong\n1: 6 {verdict}\n"));
    }

    [Fact]
    public async Task Run_SubmitTooRecently_PrintsWaitSentenceAndLogsNothing()
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.TooRecentlySentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteSession("cookie123");

        // Act
        var result = await harness.Run("2099", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => aoc.Requests.ShouldHaveSingleItem(),
            () => result.Output.ShouldContain("You have 4m 21s left to wait."),
            () => File.Exists(Path.Combine(harness.DayFolder(2099, 1), "answers.txt")).ShouldBeFalse());
    }

    [Fact]
    public async Task Run_SubmitWrongLevel_SaysAlreadySolvedOrLockedAndLogsNothing()
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.WrongLevelSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteSession("cookie123");

        // Act
        var result = await harness.Run("2099", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain(AocPages.WrongLevelSentence),
            () => result.Output.ShouldContain("already solved or locked"),
            () => File.Exists(Path.Combine(harness.DayFolder(2099, 1), "answers.txt")).ShouldBeFalse());
    }

    public static TheoryData<string, RecordingAocHandler> UnreadableReplies() =>
        new()
        {
            { "AoC redirected to /2099/auth/login", RecordingAocHandler.Redirect("/2099/auth/login") },
            { "AoC answered HTTP 500", RecordingAocHandler.Status(HttpStatusCode.InternalServerError) },
            { "AoC's reply has no answer article", RecordingAocHandler.Page(AocPages.Unrecognised()) },
            { "AoC's reply wasn't recognised", RecordingAocHandler.Page(AocPages.Reply("Puzzle inputs differ by user.")) },
        };

    [Theory]
    [MemberData(nameof(UnreadableReplies))]
    public async Task Run_SubmitWithUnreadableReply_SuggestsRefreshingSessionAndLogsNothing(
        string problem, RecordingAocHandler aoc)
    {
        // Arrange
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        var sessionPath = harness.WriteSession("expired");

        // Act
        var result = await harness.Run("2099", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => aoc.Requests.ShouldHaveSingleItem(),
            () => result.Output.ShouldContain(problem),
            () => result.Output.ShouldContain($"Refresh your session cookie in {sessionPath}"),
            () => File.Exists(Path.Combine(harness.DayFolder(2099, 1), "answers.txt")).ShouldBeFalse());
    }

    [Fact]
    public async Task Run_SubmitWithoutPart_TargetsFirstPartWithoutAcceptedAnswer()
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteSession("cookie123");
        var logPath = harness.WriteDayFile(2099, 1, "answers.txt", "1: 6 accepted\n");

        // Act
        var result = await harness.Run("--submit", "2099", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldNotContain("Part 1:"),
            () => aoc.Requests.ShouldHaveSingleItem().Body.ShouldBe("level=2&answer=2"),
            () => ReadLog(logPath).ShouldBe("1: 6 accepted\n2: 2 accepted\n"));
    }

    [Fact]
    public async Task Run_SubmitWhenBothPartsAccepted_SaysSoAndSendsNothing()
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        harness.WriteSession("cookie123");
        harness.WriteDayFile(2099, 1, "answers.txt", "1: 6 accepted\n2: 2 accepted\n");

        // Act
        var result = await harness.Run("2099", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Both parts are already accepted, nothing to submit"),
            () => aoc.Requests.ShouldBeEmpty());
    }

    [Theory]
    [InlineData(2091, 1, 2, true, "1: 1 wrong\n", "its examples didn't pass", 1)]
    [InlineData(2099, 1, 1, false, "", "there's no input", 0)]
    [InlineData(2095, 3, 1, true, "", "it's not implemented", 0)]
    [InlineData(2095, 1, 1, true, "", "it threw an exception", 1)]
    [InlineData(2099, 1, 1, true, "1: 7 accepted\n", "it already has an accepted answer: 7", 1)]
    [InlineData(2099, 1, 1, true, "1: 6 too high\n", "6 was already submitted and was too high", 0)]
    [InlineData(2099, 1, 2, true, "2: 2 wrong\n", "2 was already submitted and was wrong", 0)]
    public async Task Run_SubmitRefused_SaysWhyAndSendsNothing(
        int year, int day, int part, bool withExampleAndInput, string log, string reason, int exitCode)
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteSession("cookie123");
        if (withExampleAndInput)
        {
            harness.WriteDayFile(year, day, "example.txt", "1\n2\n3");
            harness.WriteInput(year, day, "1\n2\n3");
        }

        var logPath = harness.WriteDayFile(year, day, "answers.txt", log);

        // Act
        var result = await harness.Run($"{year}", $"{day}", $"{part}", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(exitCode),
            () => result.Output.ShouldContain($"Nothing submitted for part {part}: {reason}"),
            () => aoc.Requests.ShouldBeEmpty(),
            () => ReadLog(logPath).ShouldBe(log));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Run_SubmitAnswerSpanningLines_SaysWhyAndSendsNothing(int part)
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteSession("cookie123");
        harness.WriteInput(2090, 1, "AB\nCD");

        // Act
        var result = await harness.Run("2090", "1", $"{part}", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain(
                $"Nothing submitted for part {part}: its answer spans more than one line, which answers.txt can't hold"),
            () => aoc.Requests.ShouldBeEmpty(),
            () => File.Exists(Path.Combine(harness.DayFolder(2090, 1), "answers.txt")).ShouldBeFalse());
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \r\n")]
    public async Task Run_SubmitWithEmptySession_SaysWhereToPasteItAndSendsNothing(string session)
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");
        var sessionPath = harness.WriteSession(session);

        // Act
        var result = await harness.Run("2099", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain(
                $"Nothing submitted for part 1: .aoc-session is empty, paste your adventofcode.com session cookie into {sessionPath}"),
            () => aoc.Requests.ShouldBeEmpty(),
            () => File.Exists(Path.Combine(harness.DayFolder(2099, 1), "answers.txt")).ShouldBeFalse());
    }

    [Fact]
    public async Task Run_SubmitWithoutSessionFile_CreatesItAndSendsNothing()
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteInput(2099, 1, "1\n2\n3");

        // Act
        var result = await harness.Run("2099", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.Output.ShouldContain("Nothing submitted for part 1: .aoc-session is empty"),
            () => aoc.Requests.ShouldBeEmpty());
    }

    [Theory]
    [InlineData("--submit needs a single day", "--submit", "--all")]
    [InlineData("--submit needs a single day", "2099", "--submit")]
    [InlineData("--accept and --submit can't be combined", "2099", "1", "--accept", "--submit")]
    public async Task Run_SubmitWithInvalidCombination_PrintsUsageAndSendsNothing(string error, params string[] args)
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteSession("cookie123");

        // Act
        var result = await harness.Run(args);

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain(error),
            () => result.Output.ShouldContain("Usage: AdventOfCode.Runner"),
            () => result.Output.ShouldNotContain("--- "),
            () => aoc.Requests.ShouldBeEmpty());
    }

    [Fact]
    public async Task Run_SubmitOnLegacyDay_RefusesWithUsageCodeAndSendsNothing()
    {
        // Arrange
        var aoc = RecordingAocHandler.Page(AocPages.Reply(AocPages.RightAnswerSentence));
        using var harness = new RunnerHarness(FixtureSets.Main, aoc);
        harness.WriteSession("cookie123");

        // Act
        var result = await harness.Run("2097", "1", "--submit");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("--submit doesn't work on 2097 Day 1: legacy days only support plain runs"),
            () => aoc.Requests.ShouldBeEmpty());
    }

    private static string ReadLog(string path) => File.ReadAllText(path).ReplaceLineEndings("\n");
}
