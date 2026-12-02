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
    private const int FailureExitCode = 1;
    private const int UsageExitCode = 2;
    private const string InputFileName = "input.txt";

    private static readonly Seq<int> Parts = Seq(1, 2);

    public async Task<int> Run(IReadOnlyList<string> args)
    {
        var plan = CommandLine.Parse(args)
            .MapLeft(error => $"{error}{Environment.NewLine}{Environment.NewLine}{CommandLine.Usage}")
            .Bind(target => DayDiscovery.Discover(dayAssemblies).Map(discovery => (target, discovery)));

        return await plan.Match(planned => RunDiscovered(planned.target, planned.discovery), ReportUsageError);
    }

    private async Task<int> RunDiscovered(Target target, Discovery discovery)
    {
        foreach (var type in discovery.Misnamespaced)
        {
            await output.WriteLineAsync(
                $"⚠ Ignored {type.FullName}: its namespace doesn't match AdventOfCode{{Year}}.Day{{N}}");
        }

        return await DaySelection.Select(discovery.Days, target).Match(RunSelection, ReportUsageError);
    }

    private async Task<int> RunSelection(DaySelection selection)
    {
        var passed = true;
        foreach (var day in selection.Days)
        {
            passed &= await RunDay(day, selection.Part);
        }

        return passed ? SuccessExitCode : FailureExitCode;
    }

    private async Task<int> ReportUsageError(string error)
    {
        await output.WriteLineAsync(error);
        return UsageExitCode;
    }

    private async Task<bool> RunDay(DiscoveredDay day, Option<int> partFilter)
    {
        await output.WriteLineAsync($"--- {day.Year} Day {day.Day} ---");

        var passed = Activator.CreateInstance(day.Type) switch
        {
            IDay instance => await RunDay(day, instance, partFilter),
            IPuzzleDay legacy => await RunLegacyDay(legacy),
            _ => true,
        };

        await output.WriteLineAsync();
        return passed;
    }

    private async Task<bool> RunDay(DiscoveredDay day, IDay instance, Option<int> partFilter)
    {
        var inputPath = Path.Combine(DayFolder(day), InputFileName);
        var input = (await ReadNonEmpty(inputPath)).Map(content => PuzzleInput.FromFileContent(content, isExample: false));

        var passed = true;
        foreach (var part in Parts.Filter(part => partFilter.ForAll(wanted => wanted == part)))
        {
            passed &= await input.Match(
                found => RunPart(instance, part, found),
                async () =>
                {
                    await output.WriteLineAsync($"Part {part}: ⚠ No input, paste it into {inputPath}");
                    return true;
                });
        }

        return passed;
    }

    // Each part's time is the gap between yields; days that compute eagerly before returning charge it all to part 1.
    private async Task<bool> RunLegacyDay(IPuzzleDay legacy)
    {
        var stopwatch = Stopwatch.StartNew();
        var passed = true;
        var part = 1;

        try
        {
            using var results = legacy.PuzzleResults().GetEnumerator();
            while (results.MoveNext())
            {
                stopwatch.Stop();
                var answer = Optional(results.Current).Bind(result => Optional(result.PuzzleAnswer));
                passed &= await ReportAnswer(part, answer, stopwatch.Elapsed);
                part++;
                stopwatch.Restart();
            }

            return passed;
        }
        catch (Exception exception)
        {
            // A legacy enumerator can't resume after throwing, so the exception ends the whole day.
            return passed & await ReportException(part, exception);
        }
    }

    private async Task<bool> RunPart(IDay instance, int part, PuzzleInput input)
    {
        Func<PuzzleInput, object> solve = part == 1 ? instance.Part1 : instance.Part2;

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var answer = Optional(solve(input));
            stopwatch.Stop();
            return await ReportAnswer(part, answer.Map(Render), stopwatch.Elapsed);
        }
        catch (Exception exception)
        {
            return await ReportException(part, exception);
        }
    }

    private async Task<bool> ReportException(int part, Exception exception)
    {
        var notImplemented = exception is NotImplementedException;
        await output.WriteLineAsync(notImplemented ? $"Part {part}: not implemented" : $"Part {part}: ❌ {exception}");
        return notImplemented;
    }

    private async Task<bool> ReportAnswer(int part, Option<string> answer, TimeSpan elapsed)
    {
        await output.WriteLineAsync(
            $"Part {part}: {answer.IfNone("❌ returned null")} ({FormatElapsed(elapsed)})");
        return answer.IsSome;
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
