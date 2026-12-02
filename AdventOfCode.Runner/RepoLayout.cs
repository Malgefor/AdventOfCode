namespace AdventOfCode.Runner;

public static class RepoLayout
{
    public const string SolutionFileName = "AdventOfCode.slnx";
    public const string InputFileName = "input.txt";
    public const string ExampleFileName = "example.txt";

    public static string ProjectName(int year) => $"AdventOfCode{year}";

    public static string DayName(int day) => $"Day{day}";

    public static string SolutionPath(DirectoryInfo repoRoot) => Path.Combine(repoRoot.FullName, SolutionFileName);

    public static string YearFolder(DirectoryInfo repoRoot, int year) => Path.Combine(repoRoot.FullName, ProjectName(year));

    public static string DayFolder(DirectoryInfo repoRoot, int year, int day) =>
        Path.Combine(YearFolder(repoRoot, year), DayName(day));
}
