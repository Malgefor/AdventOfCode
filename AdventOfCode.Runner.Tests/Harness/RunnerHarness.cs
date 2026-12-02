using System.Reflection;

namespace AdventOfCode.Runner.Tests.Harness;

public sealed class RunnerHarness : IDisposable
{
    private readonly IReadOnlyList<Assembly> dayAssemblies;
    private readonly HttpMessageHandler aocHandler;

    public RunnerHarness()
        : this(FixtureSets.Main, new NoNetworkHandler())
    {
    }

    public RunnerHarness(IReadOnlyList<Assembly> dayAssemblies, HttpMessageHandler aocHandler)
    {
        this.dayAssemblies = dayAssemblies;
        this.aocHandler = aocHandler;
        this.RepoRoot = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), "aoc-runner-tests", Guid.NewGuid().ToString("N")));
        this.SolutionPath = Path.Combine(this.RepoRoot.FullName, "AdventOfCode.slnx");
        File.WriteAllText(this.SolutionPath, "<Solution />\n");
    }

    public DirectoryInfo RepoRoot { get; }

    public string SolutionPath { get; }

    public string YearFolder(int year) => Path.Combine(this.RepoRoot.FullName, $"AdventOfCode{year}");

    public string DayFolder(int year, int day) =>
        Path.Combine(this.RepoRoot.FullName, $"AdventOfCode{year}", $"Day{day}");

    public string WriteInput(int year, int day, string content) =>
        WriteDayFile(year, day, "input.txt", content);

    public string WriteDayFile(int year, int day, string fileName, string content)
    {
        var path = Path.Combine(DayFolder(year, day), fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    public string WriteSession(string content)
    {
        var path = Path.Combine(this.RepoRoot.FullName, ".aoc-session");
        File.WriteAllText(path, content);
        return path;
    }

    public async Task<RunResult> Run(params string[] args)
    {
        using var output = new StringWriter();
        var runner = new AocRunner(output, this.RepoRoot, this.dayAssemblies, this.aocHandler);

        var exitCode = await runner.Run(args);

        return new RunResult(exitCode, output.ToString());
    }

    public void Dispose()
    {
        this.aocHandler.Dispose();
        this.RepoRoot.Delete(recursive: true);
    }
}

public sealed record RunResult(int ExitCode, string Output);
