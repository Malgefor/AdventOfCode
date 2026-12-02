namespace AdventOfCode.Runner.Tests.Harness;

// Shaped like adventofcode.com's answer replies: the verdict sits in the page's main article.
public static class AocPages
{
    public const string RightAnswerSentence =
        "That's the right answer!  You are one gold star closer to saving Christmas.";

    public const string TooHighSentence =
        "That's not the right answer; your answer is too high.  If you're stuck, make sure you're using the full input data.";

    public const string TooLowSentence =
        "That's not the right answer; your answer is too low.  If you're stuck, make sure you're using the full input data.";

    public const string WrongSentence =
        "That's not the right answer.  If you're stuck, make sure you're using the full input data.";

    public const string TooRecentlySentence =
        "You gave an answer too recently; you have to wait after submitting an answer before trying again.  You have 4m 21s left to wait.";

    public const string WrongLevelSentence =
        "You don't seem to be solving the right level.  Did you already complete it?";

    public static string Reply(string sentence) =>
        $"""
        <!DOCTYPE html>
        <html lang="en-us">
        <head><meta charset="utf-8"/><title>Day 1 - Advent of Code 2099</title></head>
        <body>
        <header><div><h1 class="title-global"><a href="/">Advent of Code</a></h1></div></header>
        <main>
        <article><p>{sentence} <a href="/2099/day/1">[Return to Day 1]</a></p></article>
        </main>
        </body>
        </html>
        """;

    public static string Unrecognised() =>
        """
        <!DOCTYPE html>
        <html lang="en-us">
        <head><title>Advent of Code 2099</title></head>
        <body><main><p>Something unexpected.</p></main></body>
        </html>
        """;
}
