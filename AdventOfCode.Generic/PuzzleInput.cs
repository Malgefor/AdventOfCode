using LanguageExt;

namespace AdventOfCode.Generic;

public sealed record PuzzleInput(string Text, Seq<string> Lines, bool IsExample)
{
    public static PuzzleInput FromFileContent(string content, bool isExample) =>
        FromText(StripFinalLineEnding(content.Replace("\r\n", "\n")), isExample);

    private static PuzzleInput FromText(string text, bool isExample) =>
        new(text, text.Split('\n').ToSeq(), isExample);

    private static string StripFinalLineEnding(string text) =>
        text.EndsWith('\n') ? text[..^1] : text;
}
