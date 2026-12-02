using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public abstract record Target;

public sealed record LatestDayTarget : Target;

public sealed record AllDaysTarget : Target;

public sealed record YearTarget(int Year) : Target;

public sealed record DayTarget(int Year, int Day, Option<int> Part) : Target;

public static class CommandLine
{
    public const string Usage =
        """
        Usage: AdventOfCode.Runner [year [day [part]]] [--all]
          (no target)      run the latest day
          year             run every day of that year
          year day         run one day
          year day part    run one part (1 or 2)
          --all            run every day of every year
        """;

    private const string AllFlag = "--all";

    public static Either<string, Target> Parse(IReadOnlyList<string> args) =>
        args.Where(arg => arg.StartsWith('-')).ToSeq() switch
        {
            var flags when flags.IsEmpty => ParsePositional(args),
            [AllFlag] when args.Count == 1 => new AllDaysTarget(),
            [AllFlag] => Left("--all can't be combined with a year, day or part"),
            var flags => Left($"Unknown option: {string.Join(' ', flags)}"),
        };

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
