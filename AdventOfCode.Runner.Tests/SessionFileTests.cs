using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class SessionFileTests
{
    [Fact]
    public async Task Run_WithoutSessionFile_CreatesItEmptyAtRepoRoot()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var sessionPath = Path.Combine(harness.RepoRoot.FullName, ".aoc-session");

        // Act
        await harness.Run("2099", "1");

        // Assert
        File.ReadAllText(sessionPath).ShouldBeEmpty();
    }

    [Fact]
    public async Task Run_OnUsageError_StillCreatesSessionFile()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var sessionPath = Path.Combine(harness.RepoRoot.FullName, ".aoc-session");

        // Act
        var result = await harness.Run("--bogus");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => File.Exists(sessionPath).ShouldBeTrue());
    }

    [Fact]
    public async Task Run_WithExistingSessionFile_LeavesItUnchanged()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var sessionPath = harness.WriteSession("  abc123  \n");

        // Act
        await harness.Run("2099", "1");

        // Assert
        File.ReadAllText(sessionPath).ShouldBe("  abc123  \n");
    }
}
