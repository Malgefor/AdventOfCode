using AdventOfCode.Generic;

namespace AdventOfCode2099.Day2;

public sealed class Day2 : IDay
{
    public object Part1(PuzzleInput input) => string.Join("|", input.Lines);

    public object Part2(PuzzleInput input) => input.Text.Replace("\n", "\\n");
}
