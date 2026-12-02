using AdventOfCode.Generic;

namespace AdventOfCode2090.Day1;

public sealed class Day1 : IDay
{
    public object Part1(PuzzleInput input) => input.Text;

    public object Part2(PuzzleInput input) => input.Text.Replace('\n', '\r');
}
