using System.Reflection;
using System.Text.RegularExpressions;

using AdventOfCode.Generic;

using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public sealed record DiscoveredDay(int Year, int Day, Type Type);

public sealed record Discovery(Seq<DiscoveredDay> Days, Seq<Type> Misnamespaced);

public static partial class DayDiscovery
{
    public static Either<string, Discovery> Discover(IEnumerable<Assembly> dayAssemblies)
    {
        var candidates = dayAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(IsRunnableDay)
            .Select(type => (Type: type, YearDay: Optional(type.Namespace).Bind(ParseNamespace)))
            .ToSeq();

        var days = candidates
            .Choose(candidate => candidate.YearDay.Map(yearDay => new DiscoveredDay(yearDay.Year, yearDay.Day, candidate.Type)))
            .OrderBy(day => day.Year)
            .ThenBy(day => day.Day)
            .ToSeq();

        var misnamespaced = candidates
            .Filter(candidate => candidate.YearDay.IsNone)
            .Map(candidate => candidate.Type)
            .OrderBy(type => type.FullName)
            .ToSeq();

        var duplicates = days
            .GroupBy(day => (day.Year, day.Day))
            .Where(claims => claims.Count() > 1)
            .Select(claims =>
                $"{claims.Key.Year} Day {claims.Key.Day} is claimed by more than one type: "
                + string.Join(", ", claims.Select(claim => claim.Type.FullName).Order()))
            .ToSeq();

        return duplicates.IsEmpty
            ? Right(new Discovery(days, misnamespaced))
            : Left(string.Join(Environment.NewLine, duplicates));
    }

    private static bool IsRunnableDay(Type type) =>
        !type.IsAbstract
        && (typeof(IDay).IsAssignableFrom(type) || typeof(IPuzzleDay).IsAssignableFrom(type))
        && type.GetConstructor(Type.EmptyTypes) is not null;

    private static Option<(int Year, int Day)> ParseNamespace(string ns) =>
        DayNamespace().Match(ns) is { Success: true } match
            ? Some((int.Parse(match.Groups["year"].Value), int.Parse(match.Groups["day"].Value)))
            : None;

    [GeneratedRegex(@"^AdventOfCode(?<year>\d{4})\.Day(?<day>[1-9]\d?)$")]
    private static partial Regex DayNamespace();
}
