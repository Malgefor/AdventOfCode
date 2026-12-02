using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public abstract record Target;

public sealed record LatestDayTarget : Target;

public sealed record AllDaysTarget : Target;

public sealed record YearTarget(int Year) : Target;

public sealed record DayTarget(int Year, int Day, Option<int> Part) : Target;

public sealed record NewDayTarget(int Year, int Day) : Target;

public enum RunMode
{
    Run,
    Accept,
    Submit,
}

public sealed record Command(Target Target, RunMode Mode);

public static class CommandLine
{
    public const string Usage =
        """
        Usage: AdventOfCode.Runner [year [day [part]]] [--all] [--accept | --submit]
               AdventOfCode.Runner new year day
          (no target)      run the latest day
          year             run every day of that year
          year day         run one day
          year day part    run one part (1 or 2)
          --all            run every day of every year
          --accept         record the computed answer in answers.txt as accepted; targets the given part,
                           or else the first part without an accepted answer (single day only)
          --submit         post the computed answer to adventofcode.com and log the verdict in answers.txt;
                           same target part as --accept, needs the session cookie in .aoc-session
          new year day     scaffold a day (and its year project if missing); never overwrites an existing day
        """;

    private const string NewCommand = "new";
    private const int FirstYear = 2015;
    private const int LastDay = 25;
    private const string AllFlag = "--all";
    private const string AcceptFlag = "--accept";
    private const string SubmitFlag = "--submit";

    private static readonly Seq<string> KnownFlags = Seq(AllFlag, AcceptFlag, SubmitFlag);

    // Mirrors the Exclude on the runner's year ProjectReference: a day scaffolded there would never run.
    private static readonly Seq<int> ExcludedYears = Seq(2021, 2023);

    public static Either<string, Command> Parse(IReadOnlyList<string> args)
    {
        var flags = args.Where(IsFlag).ToSeq();
        var positional = args.Where(arg => !IsFlag(arg)).ToList();
        var unknown = flags.Filter(flag => !KnownFlags.Contains(flag));

        return (unknown.IsEmpty, positional) switch
        {
            (false, _) => Left($"Unknown option: {string.Join(' ', unknown)}"),
            (true, [NewCommand, .. var rest]) => flags.IsEmpty
                ? ParseNewDay(rest)
                : Left($"{NewCommand} can't be combined with {string.Join(' ', flags)}"),
            _ => ParseRun(flags, positional),
        };
    }

    private static Either<string, Command> ParseNewDay(List<string> args) =>
        args.ToSeq().Map(ParsePositiveNumber).Sequence().Bind(numbers => numbers switch
        {
            [var year, _] when ExcludedYears.Contains(year) =>
                Left<string, Command>($"{year} is excluded from the runner, so {NewCommand} can't add a day to it"),
            [var year and >= FirstYear, var day and <= LastDay] =>
                Right<string, Command>(new Command(new NewDayTarget(year, day), RunMode.Run)),
            [_, _] => Left<string, Command>($"{NewCommand} needs a year from {FirstYear} and a day from 1 to {LastDay}"),
            _ => Left<string, Command>($"{NewCommand} needs a year and a day: {NewCommand} year day"),
        });

    private static Either<string, Command> ParseRun(Seq<string> flags, List<string> positional) =>
        ModeOf(flags).Bind(mode =>
            ParseTarget(positional, flags.Contains(AllFlag)).Bind(target => WithMode(target, mode)));

    public static string FlagOf(RunMode mode) =>
        mode switch
        {
            RunMode.Accept => AcceptFlag,
            RunMode.Submit => SubmitFlag,
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Plain runs have no flag"),
        };

    private static Either<string, RunMode> ModeOf(Seq<string> flags) =>
        (flags.Contains(AcceptFlag), flags.Contains(SubmitFlag)) switch
        {
            (true, true) => Left<string, RunMode>($"{AcceptFlag} and {SubmitFlag} can't be combined"),
            (true, false) => RunMode.Accept,
            (false, true) => RunMode.Submit,
            (false, false) => RunMode.Run,
        };

    private static bool IsFlag(string arg) => arg.StartsWith('-');

    private static Either<string, Target> ParseTarget(IReadOnlyList<string> positional, bool all) =>
        (all, positional.Count) switch
        {
            (false, _) => ParsePositional(positional),
            (true, 0) => new AllDaysTarget(),
            (true, _) => Left("--all can't be combined with a year, day or part"),
        };

    private static Either<string, Command> WithMode(Target target, RunMode mode) =>
        mode != RunMode.Run && target is AllDaysTarget or YearTarget
            ? Left($"{FlagOf(mode)} needs a single day: no target for the latest day, or year day [part]")
            : new Command(target, mode);

    private static Either<string, Target> ParsePositional(IReadOnlyList<string> args) =>
        args.ToSeq().Map(ParsePositiveNumber).Sequence().Bind(numbers => numbers switch
        {
            [] => Right<string, Target>(new LatestDayTarget()),
            [var year] => new YearTarget(year),
            [var year, var day] => new DayTarget(year, day, None),
            [var year, var day, var part and (1 or 2)] => new DayTarget(year, day, part),
            [_, _, var part] => Left<string, Target>($"Part must be 1 or 2, not {part}"),
            _ => Left<string, Target>("Too many arguments"),
        });

    private static Either<string, int> ParsePositiveNumber(string arg) =>
        int.TryParse(arg, out var number) && number > 0
            ? Right(number)
            : Left($"Not a valid number: {arg}");
}
