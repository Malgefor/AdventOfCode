using AdventOfCode.Generic;

namespace AdventOfCode2094.Day1;

public sealed class CrashingLegacyDay : IPuzzleDay
{
    public IEnumerable<PuzzleResult> PuzzleResults()
    {
        yield return new PuzzleResult("before the crash");

        throw new InvalidOperationException("legacy crash");
    }
}
