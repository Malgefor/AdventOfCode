using System.Reflection;
using System.Text.RegularExpressions;

using AdventOfCode.Generic;

using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public sealed record DiscoveredDay(int Year, int Day, Type Type);

public static partial class DayDiscovery
{
    public static Seq<DiscoveredDay> Discover(IEnumerable<Assembly> dayAssemblies) =>
        dayAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(IsRunnableDay)
            .Select(type => Optional(type.Namespace)
                .Bind(ParseNamespace)
                .Map(yearDay => new DiscoveredDay(yearDay.Year, yearDay.Day, type)))
            .Somes()
            .OrderBy(day => day.Year)
            .ThenBy(day => day.Day)
            .ToSeq();

    private static bool IsRunnableDay(Type type) =>
        !type.IsAbstract
        && (typeof(IDay).IsAssignableFrom(type) || typeof(IPuzzleDay).IsAssignableFrom(type))
        && type.GetConstructor(Type.EmptyTypes) is not null;

    private static Option<(int Year, int Day)> ParseNamespace(string ns) =>
        DayNamespace().Match(ns) is { Success: true } match
            ? Some((int.Parse(match.Groups["year"].Value), int.Parse(match.Groups["day"].Value)))
            : None;

    [GeneratedRegex(@"^AdventOfCode(?<year>\d{4})\.Day(?<day>\d{1,2})$")]
    private static partial Regex DayNamespace();
}
