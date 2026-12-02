using System.Text.RegularExpressions;

using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public enum Verdict
{
    Accepted,
    Wrong,
    TooHigh,
    TooLow,
}

public sealed record AnswerEntry(int Part, string Answer, Verdict Verdict);

public sealed partial record AnswerLog(string Path, Seq<AnswerEntry> Entries, Seq<string> Warnings)
{
    public const string FileName = "answers.txt";

    public static async Task<AnswerLog> Read(string dayFolder)
    {
        var path = System.IO.Path.Combine(dayFolder, FileName);
        var lines = File.Exists(path) ? await File.ReadAllLinesAsync(path) : [];
        var parsed = lines
            .Select((line, index) => (Number: index + 1, Line: line.Trim()))
            .Where(numbered => numbered.Line.Length > 0 && !numbered.Line.StartsWith('#'))
            .Select(numbered => (numbered.Number, numbered.Line, Entry: ParseLine(numbered.Line)))
            .ToSeq()
            .Strict();

        var entries = parsed.Choose(line => line.Entry);
        var unparseable = parsed
            .Filter(line => line.Entry.IsNone)
            .Map(line => $"⚠ Ignored line {line.Number} of {path}, it isn't '<part>: <answer> <verdict>': {line.Line}");
        var multipleAccepted = entries
            .Filter(entry => entry.Verdict == Verdict.Accepted)
            .GroupBy(entry => entry.Part)
            .Where(accepted => accepted.Count() > 1)
            .Select(accepted =>
                $"⚠ Part {accepted.Key} has more than one accepted answer in {path}, using the first: {accepted.First().Answer}")
            .ToSeq();

        return new AnswerLog(path, entries, unparseable + multipleAccepted);
    }

    public Option<string> Accepted(int part) =>
        this.Entries.Find(entry => entry.Part == part && entry.Verdict == Verdict.Accepted).Map(entry => entry.Answer);

    public Option<Verdict> VerdictFor(int part, string answer) =>
        this.Entries.Find(entry => entry.Part == part && entry.Answer == answer).Map(entry => entry.Verdict);

    // Starts on a fresh line, so a hand-edited file without a trailing newline doesn't merge two entries.
    public async Task Append(AnswerEntry entry)
    {
        var needsLineBreak = File.Exists(this.Path)
            && await File.ReadAllTextAsync(this.Path) is { Length: > 0 } existing
            && !existing.EndsWith('\n');
        await File.AppendAllTextAsync(
            this.Path,
            $"{(needsLineBreak ? Environment.NewLine : string.Empty)}{Format(entry)}{Environment.NewLine}");
    }

    public static string Describe(Verdict verdict) =>
        verdict switch
        {
            Verdict.Accepted => "accepted",
            Verdict.Wrong => "wrong",
            Verdict.TooHigh => "too high",
            Verdict.TooLow => "too low",
            _ => throw new ArgumentOutOfRangeException(nameof(verdict), verdict, "Unknown verdict"),
        };

    private static string Format(AnswerEntry entry) => $"{entry.Part}: {entry.Answer} {Describe(entry.Verdict)}";

    private static Option<AnswerEntry> ParseLine(string line) =>
        EntryLine().Match(line) is { Success: true } match
            ? Some(new AnswerEntry(
                int.Parse(match.Groups["part"].Value),
                match.Groups["answer"].Value,
                Enum.GetValues<Verdict>().First(verdict => Describe(verdict) == match.Groups["verdict"].Value)))
            : None;

    [GeneratedRegex(@"^(?<part>[12]): (?<answer>.+) (?<verdict>accepted|wrong|too high|too low)$")]
    private static partial Regex EntryLine();
}
