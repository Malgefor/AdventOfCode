using AdventOfCode.Generic;

namespace AdventOfCode2097.Day1;

public sealed class LegacyDayOne : IPuzzleDay
{
    public IEnumerable<PuzzleResult> PuzzleResults()
    {
        var numbers = FileProvider.GetAllLines().Head.Split(' ').Select(int.Parse).ToList();

        yield return new PuzzleResult(numbers.Sum());

        yield return new PuzzleResult(numbers.Aggregate((left, right) => left * right));
    }
}
