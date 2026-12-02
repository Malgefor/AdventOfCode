using AdventOfCode.Generic;

namespace AdventOfCode2094.Day4;

public sealed class NullAnswerLegacyDay : IPuzzleDay
{
    public IEnumerable<PuzzleResult> PuzzleResults()
    {
        yield return new PuzzleResult((string)null);

        yield return new PuzzleResult("after the null");
    }
}
