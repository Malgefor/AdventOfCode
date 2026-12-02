using System.Globalization;

using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class InputTests
{
    [Fact]
    public async Task Run_MissingInputFile_WarnsWithFullPathPerPartAndSucceeds()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var expectedPath = Path.Combine(harness.DayFolder(2099, 1), "input.txt");

        // Act
        var result = await harness.Run("2099", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain($"Part 1: ⚠ No input, paste it into {expectedPath}"),
            () => result.Output.ShouldContain($"Part 2: ⚠ No input, paste it into {expectedPath}"));
    }

    [Fact]
    public async Task Run_AnswerSpanningLines_PrintsItAndSucceeds()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2090, 1, "AB\nCD");

        // Act
        var result = await harness.Run("2090", "1", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain("Part 1: AB\nCD ("));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\r\n")]
    public async Task Run_EmptyInputFile_WarnsWithFullPathAndSucceeds(string content)
    {
        // Arrange
        using var harness = new RunnerHarness();
        var inputPath = harness.WriteInput(2099, 1, content);

        // Act
        var result = await harness.Run("2099", "1", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => result.Output.ShouldContain($"Part 1: ⚠ No input, paste it into {inputPath}"));
    }

    [Fact]
    public async Task Run_CrlfInputWithBlankLineAndTrailingNewline_PassesNormalisedTextAndLines()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 2, "  a\r\n\r\nb  \r\n");

        // Act
        var result = await harness.Run("2099", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.Output.ShouldContain("Part 1:   a||b   ("),
            () => result.Output.ShouldContain(@"Part 2:   a\n\nb   ("));
    }

    [Fact]
    public async Task Run_FormattableAnswerUnderCommaDecimalCulture_RendersInvariantly()
    {
        // Arrange
        using var harness = new RunnerHarness();
        harness.WriteInput(2099, 1, "1\n2\n");
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-NL");

        try
        {
            // Act
            var result = await harness.Run("2099", "1", "2");

            // Assert
            result.Output.ShouldContain("Part 2: 1.5 (");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
