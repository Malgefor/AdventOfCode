using System.Reflection;

namespace AdventOfCode.Runner.Tests.Harness;

public static class FixtureSets
{
    // Only well-formed, unique fixture days may live in this assembly; broken sets get their own assembly.
    public static IReadOnlyList<Assembly> Main { get; } = [typeof(FixtureSets).Assembly];

    public static IReadOnlyList<Assembly> LegacyLatest { get; } =
        [typeof(AdventOfCode2096.Day2.LegacyLatestDay).Assembly];

    public static IReadOnlyList<Assembly> LegacyFailures { get; } =
        [typeof(AdventOfCode2094.Day1.CrashingLegacyDay).Assembly];

    public static IReadOnlyList<Assembly> Misnamespaced { get; } =
        [typeof(AdventOfCode2093.Days.Day2.TypoDay).Assembly];

    public static IReadOnlyList<Assembly> Duplicates { get; } =
        [typeof(AdventOfCode2092.Day1.LegacyDay1).Assembly];
}
