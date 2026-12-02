using System.Reflection;

namespace AdventOfCode.Runner.Tests.Harness;

public static class FixtureSets
{
    // Only well-formed, unique fixture days may live in this assembly; broken sets get their own assembly.
    public static IReadOnlyList<Assembly> Main { get; } = [typeof(FixtureSets).Assembly];
}
