using AdventOfCode.Generic;

namespace AdventOfCode2091.Day1;

public sealed class Day1 : IDay
{
    [Example("6")]
    [Example("15", File = "example2.txt")]
    public object Part1(PuzzleInput input) => input.Lines.Sum(int.Parse);

    [Example("99")]
    public object Part2(PuzzleInput input) => input.Lines.Count;
}
