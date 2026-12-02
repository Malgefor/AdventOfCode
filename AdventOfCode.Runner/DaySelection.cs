using AdventOfCode.Generic;

using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public sealed record DaySelection(Seq<DiscoveredDay> Days, Option<int> Part)
{
    public static Either<string, DaySelection> Select(Seq<DiscoveredDay> discovered, Target target) =>
        target switch
        {
            AllDaysTarget => NonEmpty(discovered, None, "No days found"),
            LatestDayTarget => NonEmpty(discovered.LastOrNone().ToSeq(), None, "No days found"),
            YearTarget(var year) => NonEmpty(
                discovered.Filter(day => day.Year == year),
                None,
                $"No days found for {year}"),
            DayTarget(var year, var day, var part) => NonEmpty(
                discovered.Filter(found => found.Year == year && found.Day == day),
                part,
                $"No day found for {year} day {day}"),
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Unknown target"),
        };

    public Either<string, DaySelection> Supports(RunMode mode) =>
        mode == RunMode.Run
            ? this
            : this.Days.Find(day => !typeof(IDay).IsAssignableFrom(day.Type)).Match(
                legacy => Left<string, DaySelection>(
                    $"{CommandLine.FlagOf(mode)} doesn't work on {legacy.Year} Day {legacy.Day}: legacy days only support plain runs"),
                () => this);

    private static Either<string, DaySelection> NonEmpty(Seq<DiscoveredDay> days, Option<int> part, string whenEmpty) =>
        days.IsEmpty
            ? Left(whenEmpty)
            : Right(new DaySelection(days, part));
}
