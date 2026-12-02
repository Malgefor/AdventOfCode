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
    public const int UsageExitCode = 2;
    private const int SuccessExitCode = 0;
    private const int FailureExitCode = 1;

    private static readonly Seq<int> Parts = Seq(1, 2);

    private readonly AocSession session = AocSession.At(repoRoot);
    private readonly AocClient aoc = new(aocHandler);

    public async Task<int> Run(IReadOnlyList<string> args)
    {
        await this.session.EnsureExists();
        var plan = CommandLine.Parse(args)
            .MapLeft(error => $"{error}{Environment.NewLine}{Environment.NewLine}{CommandLine.Usage}")
            .Bind(command => DayDiscovery.Discover(dayAssemblies).Map(discovery => (command, discovery)));

        return await plan.Match(planned => RunDiscovered(planned.command, planned.discovery), ReportUsageError);
    }

    private async Task<int> RunDiscovered(Command command, Discovery discovery)
    {
        foreach (var type in discovery.Misnamespaced)
        {
            await output.WriteLineAsync(
                $"⚠ Ignored {type.FullName}: its namespace doesn't match AdventOfCode{{Year}}.Day{{N}}");
        }

        return command.Target is NewDayTarget newDay
            ? await DayScaffold.Create(repoRoot, discovery.Days, newDay).Match(ReportScaffolded, ReportUsageError)
            : await DaySelection.Select(discovery.Days, command.Target)
                .Bind(selection => selection.Supports(command.Mode))
                .Match(selection => RunSelection(selection, command.Mode), ReportUsageError);
    }

    private async Task<int> ReportScaffolded(ScaffoldedDay scaffolded)
    {
        foreach (var path in scaffolded.Created)
        {
            await output.WriteLineAsync($"Created {path}");
        }

        await scaffolded.AddedToSolution.Match(
            project => output.WriteLineAsync($"Added {project} to {RepoLayout.SolutionPath(repoRoot)}"),
            () => Task.CompletedTask);
        await output.WriteLineAsync("The next dotnet run rebuilds the runner and picks up the new day.");
        return SuccessExitCode;
    }

    private async Task<int> RunSelection(DaySelection selection, RunMode mode)
    {
        var passed = true;
        foreach (var day in selection.Days)
        {
            passed &= await RunDay(day, selection.Part, mode);
        }

        return passed ? SuccessExitCode : FailureExitCode;
    }

    private async Task<int> ReportUsageError(string error)
    {
        await output.WriteLineAsync(error);
        return UsageExitCode;
    }

    private async Task<bool> RunDay(DiscoveredDay day, Option<int> partFilter, RunMode mode)
    {
        await output.WriteLineAsync($"--- {day.Year} Day {day.Day} ---");
        var log = await AnswerLog.Read(DayFolder(day));
        foreach (var warning in log.Warnings)
        {
            await output.WriteLineAsync(warning);
        }

        var passed = Activator.CreateInstance(day.Type) switch
        {
            IDay instance => mode switch
            {
                RunMode.Accept => await AcceptPart(new DayRun(day, instance, log), partFilter),
                RunMode.Submit => await SubmitPart(new DayRun(day, instance, log), partFilter),
                _ => await RunParts(new DayRun(day, instance, log), partFilter),
            },
            IPuzzleDay legacy => await RunLegacyDay(legacy, log),
            _ => true,
        };

        await output.WriteLineAsync();
        return passed;
    }

    private async Task<bool> RunParts(DayRun run, Option<int> partFilter)
    {
        var passed = true;
        foreach (var part in Parts.Filter(part => partFilter.ForAll(wanted => wanted == part)))
        {
            passed &= (await RunPart(run, part)).Passed;
        }

        return passed;
    }

    private async Task<bool> AcceptPart(DayRun run, Option<int> partFilter) =>
        await TargetPart(partFilter, run.Log).Match(
            async part =>
            {
                var result = await RunPart(run, part);
                await result.Answer
                    .Bind(SingleLine)
                    .Bind(answer => NotYetAccepted(run.Log, part, answer))
                    .Match(
                        async answer =>
                        {
                            await run.Log.Append(new AnswerEntry(part, answer, Verdict.Accepted));
                            await output.WriteLineAsync($"Recorded part {part}: {answer} accepted in {run.Log.Path}");
                        },
                        reason => output.WriteLineAsync($"Nothing recorded for part {part}: {reason}"));
                return result.Passed;
            },
            async () =>
            {
                await output.WriteLineAsync("Both parts are already accepted, nothing to record");
                return true;
            });

    private async Task<bool> SubmitPart(DayRun run, Option<int> partFilter) =>
        await TargetPart(partFilter, run.Log).Match(
            async part =>
            {
                var result = await RunPart(run, part);
                var cookie = await this.session.Cookie();
                return await result.Answer
                    .Bind(SingleLine)
                    .Bind(answer => Unsubmitted(run.Log, part, answer))
                    .Bind(answer => cookie
                        .Map(value => (answer, cookie: value))
                        .ToEither($".aoc-session is empty, paste your adventofcode.com session cookie into {this.session.Path}"))
                    .Match(
                        async submission => result.Passed & await Submit(run, part, submission.answer, submission.cookie),
                        async reason =>
                        {
                            await output.WriteLineAsync($"Nothing submitted for part {part}: {reason}");
                            return result.Passed;
                        });
            },
            async () =>
            {
                await output.WriteLineAsync("Both parts are already accepted, nothing to submit");
                return true;
            });

    private static Either<string, string> Unsubmitted(AnswerLog log, int part, string answer) =>
        NotYetAccepted(log, part, answer).Bind(_ => log.VerdictFor(part, answer).Match(
            verdict => Left<string, string>($"{answer} was already submitted and was {AnswerLog.Describe(verdict)}"),
            () => Right<string, string>(answer)));

    private static Either<string, string> NotYetAccepted(AnswerLog log, int part, string answer) =>
        log.Accepted(part).Match(
            accepted => Left<string, string>($"it already has an accepted answer: {accepted}"),
            () => Right<string, string>(answer));

    private static Either<string, string> SingleLine(string answer) =>
        answer.IndexOfAny(['\r', '\n']) >= 0
            ? Left<string, string>($"its answer spans more than one line, which {AnswerLog.FileName} can't hold")
            : Right<string, string>(answer);

    // Only a real verdict is logged; any other reply leaves answers.txt untouched.
    private async Task<bool> Submit(DayRun run, int part, string answer, string cookie)
    {
        var reply = await this.aoc.Submit(run.Day.Year, run.Day.Day, part, answer, cookie);
        switch (reply)
        {
            case VerdictReply(var verdict, var sentence):
                await output.WriteLineAsync($"AoC: {sentence}");
                await run.Log.Append(new AnswerEntry(part, answer, verdict));
                await output.WriteLineAsync(
                    $"Recorded part {part}: {answer} {AnswerLog.Describe(verdict)} in {run.Log.Path}");
                return verdict == Verdict.Accepted;
            case TooRecentlyReply(var sentence):
                await output.WriteLineAsync($"AoC: {sentence}");
                return true;
            case WrongLevelReply(var sentence):
                await output.WriteLineAsync($"AoC: {sentence}");
                await output.WriteLineAsync($"Part {part} is already solved or locked, nothing recorded");
                return true;
            case UnreadableReply(var problem, var sentence):
                await sentence.Match(text => output.WriteLineAsync($"AoC: {text}"), () => Task.CompletedTask);
                await output.WriteLineAsync(
                    $"Nothing recorded for part {part}: {problem}. Refresh your session cookie in {this.session.Path} and try again");
                return true;
            default:
                throw new ArgumentOutOfRangeException(nameof(reply), reply, "Unknown reply");
        }
    }

    private static Option<int> TargetPart(Option<int> partFilter, AnswerLog log) =>
        partFilter.Match(part => Some(part), () => Parts.Find(part => log.Accepted(part).IsNone));

    private async Task<PartResult> RunPart(DayRun run, int part)
    {
        var solve = PartSolver(run.Instance, part);
        var outcomes = new List<RunOutcome>();
        foreach (var example in ExamplesOf(run.Instance, part))
        {
            var outcome = await RunExample(solve, part, example, Path.Combine(DayFolder(run.Day), example.File));
            outcomes.Add(outcome);
            if (outcome is RunOutcome.Crashed or RunOutcome.NotImplemented)
            {
                break;
            }
        }

        return outcomes.TrueForAll(outcome => outcome == RunOutcome.Passed)
            ? await RunRealInput(
                solve, part, Path.Combine(DayFolder(run.Day), RepoLayout.InputFileName), run.Log.Accepted(part))
            : PartResult.Unanswered(!outcomes.Exists(Fails), "its examples didn't pass");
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

    private async Task<PartResult> RunRealInput(
        Func<PuzzleInput, object> solve, int part, string inputPath, Option<string> accepted) =>
        await (await ReadNonEmpty(inputPath)).Match(
            async content =>
            {
                var (answer, elapsed) = Solve(solve, PuzzleInput.FromFileContent(content, isExample: false));
                return await answer.Match(
                    async rendered => new PartResult(
                        !Fails(await ReportAnswer(part, rendered, elapsed, accepted)),
                        rendered.ToEither("it returned null")),
                    async exception =>
                    {
                        var outcome = await ReportException(part, exception);
                        return PartResult.Unanswered(
                            !Fails(outcome),
                            outcome == RunOutcome.NotImplemented ? "it's not implemented" : "it threw an exception");
                    });
            },
            async () =>
            {
                await output.WriteLineAsync($"Part {part}: ⚠ No input, paste it into {inputPath}");
                return PartResult.Unanswered(true, "there's no input");
            });

    // Each part's time is the gap between yields; days that compute eagerly before returning charge it all to part 1.
    private async Task<bool> RunLegacyDay(IPuzzleDay legacy, AnswerLog log)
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
                passed &= !Fails(await ReportAnswer(part, answer, stopwatch.Elapsed, log.Accepted(part)));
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

    private async Task<RunOutcome> ReportAnswer(
        int part, Option<string> answer, TimeSpan elapsed, Option<string> accepted)
    {
        var regression = answer
            .Bind(actual => accepted.Map(expected => actual == expected ? " ✅" : $" ❌ accepted answer is {expected}"))
            .IfNone(string.Empty);
        await output.WriteLineAsync(
            $"Part {part}: {answer.IfNone("❌ returned null")} ({FormatElapsed(elapsed)}){regression}");
        return answer.Exists(actual => accepted.ForAll(expected => actual == expected))
            ? RunOutcome.Passed
            : RunOutcome.Wrong;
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

    private string DayFolder(DiscoveredDay day) => RepoLayout.DayFolder(repoRoot, day.Year, day.Day);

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

    private sealed record DayRun(DiscoveredDay Day, IDay Instance, AnswerLog Log);

    private sealed record PartResult(bool Passed, Either<string, string> Answer)
    {
        public static PartResult Unanswered(bool passed, string reason) => new(passed, Left<string, string>(reason));
    }

    private enum RunOutcome
    {
        Passed,
        Wrong,
        Missing,
        Crashed,
        NotImplemented,
    }
}
