using AdventOfCode.Runner.Tests.Harness;

namespace AdventOfCode.Runner.Tests;

public sealed class ScaffoldTests
{
    [Theory]
    [InlineData("new")]
    [InlineData("new", "2089")]
    [InlineData("new", "2014", "1")]
    [InlineData("new", "2089", "0")]
    [InlineData("new", "2089", "26")]
    [InlineData("new", "2089", "x")]
    [InlineData("new", "2089", "1", "1")]
    [InlineData("new", "2089", "1", "--all")]
    [InlineData("new", "2089", "1", "--accept")]
    public async Task Run_NewWithInvalidArguments_PrintsUsageAndCreatesNothing(params string[] args)
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run(args);

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("Usage: AdventOfCode.Runner"),
            () => result.Output.ShouldContain("new year day"),
            () => Directory.Exists(harness.YearFolder(2089)).ShouldBeFalse(),
            () => File.ReadAllText(harness.SolutionPath).ShouldBe("<Solution />\n"));
    }

    [Theory]
    [InlineData(2021)]
    [InlineData(2023)]
    public async Task Run_NewDayInYearExcludedFromRunner_PrintsUsageAndCreatesNothing(int year)
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("new", year.ToString(), "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain($"{year} is excluded from the runner"),
            () => result.Output.ShouldContain("Usage: AdventOfCode.Runner"),
            () => Directory.Exists(harness.YearFolder(year)).ShouldBeFalse(),
            () => File.ReadAllText(harness.SolutionPath).ShouldBe("<Solution />\n"));
    }

    [Fact]
    public async Task Run_NewDay_CreatesDayClassAndEmptyInputAndExampleFiles()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var dayFolder = harness.DayFolder(2089, 3);

        // Act
        var result = await harness.Run("new", "2089", "3");

        // Assert
        var dayClass = File.ReadAllText(Path.Combine(dayFolder, "Day3.cs"));
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => dayClass.ShouldContain("namespace AdventOfCode2089.Day3;"),
            () => dayClass.ShouldContain("public sealed class Day3 : IDay"),
            () => dayClass.ShouldContain("public object Part1(PuzzleInput input) => throw new NotImplementedException();"),
            () => dayClass.ShouldContain("public object Part2(PuzzleInput input) => throw new NotImplementedException();"),
            () => File.ReadAllText(Path.Combine(dayFolder, "input.txt")).ShouldBeEmpty(),
            () => File.ReadAllText(Path.Combine(dayFolder, "example.txt")).ShouldBeEmpty(),
            () => result.Output.ShouldContain($"Created {Path.Combine(dayFolder, "Day3.cs")}"),
            () => result.Output.ShouldContain($"Created {Path.Combine(dayFolder, "input.txt")}"),
            () => result.Output.ShouldContain($"Created {Path.Combine(dayFolder, "example.txt")}"),
            () => result.Output.ShouldContain("The next dotnet run rebuilds"));
    }

    [Fact]
    public async Task Run_NewDayForMissingYear_CreatesYearProjectAndAddsItToSolution()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var projectPath = Path.Combine(harness.YearFolder(2089), "AdventOfCode2089.csproj");

        // Act
        var result = await harness.Run("new", "2089", "3");

        // Assert
        var project = File.ReadAllText(projectPath);
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => project.ShouldContain("<Project Sdk=\"Microsoft.NET.Sdk\">"),
            () => project.ShouldContain("<PackageReference Include=\"LanguageExt.Core\" Version=\"4.4.9\" />"),
            () => project.ShouldContain(
                "<ProjectReference Include=\"..\\AdventOfCode.Generic\\AdventOfCode.Generic.csproj\" />"),
            () => project.ShouldNotContain("TargetFramework"),
            () => File.ReadAllText(harness.SolutionPath).ShouldBe(
                "<Solution>\n  <Project Path=\"AdventOfCode2089/AdventOfCode2089.csproj\" />\n</Solution>\n"),
            () => result.Output.ShouldContain($"Created {projectPath}"),
            () => result.Output.ShouldContain($"Added AdventOfCode2089/AdventOfCode2089.csproj to {harness.SolutionPath}"));
    }

    [Fact]
    public async Task Run_NewDayForMissingYear_AddsProjectAfterTheLastProjectKeepingTheRestOfTheSolution()
    {
        // Arrange
        using var harness = new RunnerHarness();
        File.WriteAllText(
            harness.SolutionPath,
            "<Solution>\r\n"
            + "  <Folder Name=\"/Solution Items/\">\r\n"
            + "    <File Path=\"Directory.Build.props\" />\r\n"
            + "  </Folder>\r\n"
            + "  <Project Path=\"AdventOfCode.Generic/AdventOfCode.Generic.csproj\" />\r\n"
            + "  <Project Path=\"AdventOfCode2088/AdventOfCode2088.csproj\" />\r\n"
            + "</Solution>\r\n");

        // Act
        await harness.Run("new", "2089", "1");

        // Assert
        File.ReadAllText(harness.SolutionPath).ShouldBe(
            "<Solution>\r\n"
            + "  <Folder Name=\"/Solution Items/\">\r\n"
            + "    <File Path=\"Directory.Build.props\" />\r\n"
            + "  </Folder>\r\n"
            + "  <Project Path=\"AdventOfCode.Generic/AdventOfCode.Generic.csproj\" />\r\n"
            + "  <Project Path=\"AdventOfCode2088/AdventOfCode2088.csproj\" />\r\n"
            + "  <Project Path=\"AdventOfCode2089/AdventOfCode2089.csproj\" />\r\n"
            + "</Solution>\r\n");
    }

    [Fact]
    public async Task Run_NewDayForExistingYear_LeavesProjectAndSolutionUnchanged()
    {
        // Arrange
        using var harness = new RunnerHarness();
        const string Solution = "<Solution>\n  <Project Path=\"AdventOfCode2089/AdventOfCode2089.csproj\" />\n</Solution>\n";
        File.WriteAllText(harness.SolutionPath, Solution);
        var projectPath = Path.Combine(Directory.CreateDirectory(harness.YearFolder(2089)).FullName, "AdventOfCode2089.csproj");
        File.WriteAllText(projectPath, "<Project Sdk=\"Microsoft.NET.Sdk\" />\n");

        // Act
        var result = await harness.Run("new", "2089", "2");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(0),
            () => File.Exists(Path.Combine(harness.DayFolder(2089, 2), "Day2.cs")).ShouldBeTrue(),
            () => File.ReadAllText(projectPath).ShouldBe("<Project Sdk=\"Microsoft.NET.Sdk\" />\n"),
            () => File.ReadAllText(harness.SolutionPath).ShouldBe(Solution),
            () => result.Output.ShouldNotContain("Added"));
    }

    [Fact]
    public async Task Run_NewDayWhoseFolderExists_RefusesAndChangesNothing()
    {
        // Arrange
        using var harness = new RunnerHarness();
        var inputPath = harness.WriteInput(2089, 4, "my input");

        // Act
        var result = await harness.Run("new", "2089", "4");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain($"{harness.DayFolder(2089, 4)} already exists"),
            () => Directory.GetFiles(harness.DayFolder(2089, 4)).ShouldBe([inputPath]),
            () => File.ReadAllText(inputPath).ShouldBe("my input"),
            () => Directory.GetFiles(harness.YearFolder(2089)).ShouldBeEmpty(),
            () => File.ReadAllText(harness.SolutionPath).ShouldBe("<Solution />\n"));
    }

    [Fact]
    public async Task Run_NewDayWhoseClassExists_RefusesAndChangesNothing()
    {
        // Arrange
        using var harness = new RunnerHarness();

        // Act
        var result = await harness.Run("new", "2099", "1");

        // Assert
        result.ShouldSatisfyAllConditions(
            () => result.ExitCode.ShouldBe(2),
            () => result.Output.ShouldContain("2099 Day 1 already exists as AdventOfCode2099.Day1.Day1"),
            () => Directory.Exists(harness.YearFolder(2099)).ShouldBeFalse(),
            () => File.ReadAllText(harness.SolutionPath).ShouldBe("<Solution />\n"));
    }
}
