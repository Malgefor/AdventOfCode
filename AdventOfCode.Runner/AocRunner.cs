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
            passed &= await RunPart(day, instance, part, input, inputPath);
        }

        return passed;
    }

    private async Task<bool> RunPart(
        DiscoveredDay day, IDay instance, int part, Option<PuzzleInput> input, string inputPath)
    {
        var solve = PartSolver(instance, part);
        var outcomes = new List<RunOutcome>();
        foreach (var example in ExamplesOf(instance, part))
        {
            var outcome = await RunExample(solve, part, example, Path.Combine(DayFolder(day), example.File));
            outcomes.Add(outcome);
            if (outcome is RunOutcome.Crashed or RunOutcome.NotImplemented)
            {
                break;
            }
        }

        return outcomes.TrueForAll(outcome => outcome == RunOutcome.Passed)
            ? await RunRealInput(solve, part, input, inputPath)
            : !outcomes.Exists(Fails);
    }

    private async Task<RunOutcome> RunExample(
        Func<PuzzleInput, object> solve, int part, ExampleAttribute example, string examplePath)
    {
        var label = $"Part {part} example {example.File}";
        return await (await ReadNonEmpty(examplePath)).Match(
            async content =>
            {
                var (answer, elapsed) = Solve(solve, PuzzleInput.FromFileContent(content, isExample: true));
                return await answer.Match(
                    rendered => ReportExampleAnswer(label, example.Expected, rendered, elapsed),
                    exception => ReportException(part, exception));
            },
            async () =>
            {
                await output.WriteLineAsync($"{label}: ⚠ No example, paste it into {examplePath}");
                return RunOutcome.Missing;
            });
    }

    private async Task<RunOutcome> ReportExampleAnswer(
        string label, string expected, Option<string> answer, TimeSpan elapsed)
    {
        var verdict = answer.Match(
            actual => actual == expected ? $"✅ {actual}" : $"❌ expected {expected}, got {actual}",
            () => $"❌ expected {expected}, returned null");
        await output.WriteLineAsync($"{label}: {verdict} ({FormatElapsed(elapsed)})");
        return answer.Exists(actual => actual == expected) ? RunOutcome.Passed : RunOutcome.Wrong;
    }

    private async Task<bool> RunRealInput(
        Func<PuzzleInput, object> solve, int part, Option<PuzzleInput> input, string inputPath) =>
        await input.Match(
            async found =>
            {
                var (answer, elapsed) = Solve(solve, found);
                return !Fails(await answer.Match(
                    rendered => ReportAnswer(part, rendered, elapsed),
                    exception => ReportException(part, exception)));
            },
            async () =>
            {
                await output.WriteLineAsync($"Part {part}: ⚠ No input, paste it into {inputPath}");
                return true;
            });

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
                passed &= !Fails(await ReportAnswer(part, answer, stopwatch.Elapsed));
                part++;
                stopwatch.Restart();
            }

            return passed;
        }
        catch (Exception exception)
        {
            // A legacy enumerator can't resume after throwing, so the exception ends the whole day.
            return passed & !Fails(await ReportException(part, exception));
        }
    }

    private async Task<RunOutcome> ReportException(int part, Exception exception)
    {
        var notImplemented = exception is NotImplementedException;
        await output.WriteLineAsync(notImplemented ? $"Part {part}: not implemented" : $"Part {part}: ❌ {exception}");
        return notImplemented ? RunOutcome.NotImplemented : RunOutcome.Crashed;
    }

    private async Task<RunOutcome> ReportAnswer(int part, Option<string> answer, TimeSpan elapsed)
    {
        await output.WriteLineAsync(
            $"Part {part}: {answer.IfNone("❌ returned null")} ({FormatElapsed(elapsed)})");
        return answer.IsSome ? RunOutcome.Passed : RunOutcome.Wrong;
    }

    private static (Either<Exception, Option<string>> Answer, TimeSpan Elapsed) Solve(
        Func<PuzzleInput, object> solve, PuzzleInput input)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var answer = Optional(solve(input));
            stopwatch.Stop();
            return (Right(answer.Map(Render)), stopwatch.Elapsed);
        }
        catch (Exception exception)
        {
            return (Left(exception), stopwatch.Elapsed);
        }
    }

    private static Func<PuzzleInput, object> PartSolver(IDay instance, int part) =>
        part == 1 ? instance.Part1 : instance.Part2;

    // Reads the attributes off the implementing method, so explicit interface implementations are covered too.
    private static Seq<ExampleAttribute> ExamplesOf(IDay instance, int part)
    {
        var map = instance.GetType().GetInterfaceMap(typeof(IDay));
        var partName = part == 1 ? nameof(IDay.Part1) : nameof(IDay.Part2);
        return map.InterfaceMethods.Zip(map.TargetMethods, (declared, implemented) => (declared, implemented))
            .First(methods => methods.declared.Name == partName)
            .implemented.GetCustomAttributes<ExampleAttribute>(inherit: false)
            .ToSeq();
    }

    private static bool Fails(RunOutcome outcome) => outcome is RunOutcome.Wrong or RunOutcome.Crashed;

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

    private enum RunOutcome
    {
        Passed,
        Wrong,
        Missing,
        Crashed,
        NotImplemented,
    }
}
