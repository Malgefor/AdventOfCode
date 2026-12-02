using AdventOfCode.Generic;

namespace AdventOfCode2091.Day2;

public sealed class Day2 : IDay
{
    [Example("10")]
    public object Part1(PuzzleInput input) => input.Lines.Count * (input.IsExample ? 10 : 1000);

    public object Part2(PuzzleInput input) => $"no examples, example run: {input.IsExample}";
}
