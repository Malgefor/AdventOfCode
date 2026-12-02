using System.Diagnostics;
using System.Globalization;
using System.Reflection;

using AdventOfCode.Generic;

using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public sealed class AocRunner(
    TextWriter output,
    DirectoryInfo repoRoot,
    IReadOnlyList<Assembly> dayAssemblies,
    HttpMessageHandler aocHandler)
{
    private const int SuccessExitCode = 0;
    private const int UsageExitCode = 2;
    private const string InputFileName = "input.txt";

    private static readonly Seq<int> Parts = Seq(1, 2);

    public async Task<int> Run(IReadOnlyList<string> args)
    {
        var selection = CommandLine.Parse(args)
            .MapLeft(error => $"{error}{Environment.NewLine}{Environment.NewLine}{CommandLine.Usage}")
            .Bind(target => DaySelection.Select(DayDiscovery.Discover(dayAssemblies), target));

        return await selection.Match(RunSelection, ReportUsageError);
    }

    private async Task<int> RunSelection(DaySelection selection)
    {
        foreach (var day in selection.Days)
        {
            await RunDay(day, selection.Part);
        }

        return SuccessExitCode;
    }

    private async Task<int> ReportUsageError(string error)
    {
        await output.WriteLineAsync(error);
        return UsageExitCode;
    }

    private async Task RunDay(DiscoveredDay day, Option<int> partFilter)
    {
        await output.WriteLineAsync($"--- {day.Year} Day {day.Day} ---");

        switch (Activator.CreateInstance(day.Type))
        {
            case IDay instance:
                await RunDay(day, instance, partFilter);
                break;
            case IPuzzleDay legacy:
                await RunLegacyDay(legacy);
                break;
        }

        await output.WriteLineAsync();
    }

    private async Task RunDay(DiscoveredDay day, IDay instance, Option<int> partFilter)
    {
        var inputPath = Path.Combine(DayFolder(day), InputFileName);
        var input = (await ReadNonEmpty(inputPath)).Map(content => PuzzleInput.FromFileContent(content, isExample: false));

        foreach (var part in Parts.Filter(part => partFilter.ForAll(wanted => wanted == part)))
        {
            await input.Match(
                found => RunPart(instance, part, found),
                () => output.WriteLineAsync($"Part {part}: ⚠ No input, paste it into {inputPath}"));
        }
    }

    // Each part's time is the gap between yields; days that compute eagerly before returning charge it all to part 1.
    private async Task RunLegacyDay(IPuzzleDay legacy)
    {
        var stopwatch = Stopwatch.StartNew();
        using var results = legacy.PuzzleResults().GetEnumerator();
        var part = 1;

        while (results.MoveNext())
        {
            stopwatch.Stop();
            await output.WriteLineAsync(
                $"Part {part}: {results.Current.PuzzleAnswer} ({FormatElapsed(stopwatch.Elapsed)})");
            part++;
            stopwatch.Restart();
        }
    }

    private async Task RunPart(IDay instance, int part, PuzzleInput input)
    {
        Func<PuzzleInput, object> solve = part == 1 ? instance.Part1 : instance.Part2;

        var stopwatch = Stopwatch.StartNew();
        var answer = solve(input);
        stopwatch.Stop();

        await output.WriteLineAsync($"Part {part}: {Render(answer)} ({FormatElapsed(stopwatch.Elapsed)})");
    }

    private string DayFolder(DiscoveredDay day) =>
        Path.Combine(repoRoot.FullName, $"AdventOfCode{day.Year}", $"Day{day.Day}");

    private static async Task<Option<string>> ReadNonEmpty(string path) =>
        File.Exists(path)
            ? Some(await File.ReadAllTextAsync(path)).Filter(content => !string.IsNullOrWhiteSpace(content))
            : None;

    private static string Render(object answer) =>
        answer is IFormattable formattable
            ? formattable.ToString(null, CultureInfo.InvariantCulture)
            : answer.ToString();

    private static string FormatElapsed(TimeSpan elapsed) =>
        $"{elapsed.TotalMilliseconds.ToString("0.###", CultureInfo.InvariantCulture)} ms";
}
