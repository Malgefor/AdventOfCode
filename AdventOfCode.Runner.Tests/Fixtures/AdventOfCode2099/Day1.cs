using AdventOfCode.Generic;

namespace AdventOfCode2099.Day1;

public sealed class Day1 : IDay
{
    public object Part1(PuzzleInput input) => input.Lines.Sum(int.Parse);

    public object Part2(PuzzleInput input) => input.Lines.Average(int.Parse);
}

public abstract class AbstractDay : IDay
{
    public object Part1(PuzzleInput input) => "abstract part 1";

    public object Part2(PuzzleInput input) => "abstract part 2";
}

public sealed class DayWithoutParameterlessConstructor(string answer) : IDay
{
    public object Part1(PuzzleInput input) => answer;

    public object Part2(PuzzleInput input) => answer;
}
