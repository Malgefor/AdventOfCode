using AdventOfCode.Generic;

namespace AdventOfCode2092.Day1;

public sealed class Day1 : IDay
{
    public object Part1(PuzzleInput input) => "first claim";

    public object Part2(PuzzleInput input) => "first claim";
}

public sealed class LegacyDay1 : IPuzzleDay
{
    public IEnumerable<PuzzleResult> PuzzleResults()
    {
        yield return new PuzzleResult("second claim");
    }
}
