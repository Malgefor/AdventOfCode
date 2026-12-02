using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public sealed record AocSession(string Path)
{
    public const string FileName = ".aoc-session";

    public static AocSession At(DirectoryInfo repoRoot) => new(System.IO.Path.Combine(repoRoot.FullName, FileName));

    public async Task EnsureExists()
    {
        if (!File.Exists(this.Path))
        {
            await File.WriteAllTextAsync(this.Path, string.Empty);
        }
    }

    public async Task<Option<string>> Cookie() =>
        File.Exists(this.Path)
            ? Some((await File.ReadAllTextAsync(this.Path)).Trim()).Filter(cookie => cookie.Length > 0)
            : None;
}
