using AdventOfCode.Generic;

namespace AdventOfCode2098.Day25;

public sealed class Day25 : IDay
{
    public object Part1(PuzzleInput input) => input.Lines.Count;

    public object Part2(PuzzleInput input) => input.Text.Length;
}
