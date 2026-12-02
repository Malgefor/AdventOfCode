using AdventOfCode.Generic;

namespace AdventOfCode2094.Day2;

public sealed class EagerlyCrashingLegacyDay : IPuzzleDay
{
    public IEnumerable<PuzzleResult> PuzzleResults() => throw new InvalidOperationException("eager legacy crash");
}
