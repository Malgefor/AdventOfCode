using System.Reflection;
using System.Text;

using AdventOfCode.Runner;

using LanguageExt;

using static LanguageExt.Prelude;

const string SolutionFileName = "AdventOfCode.slnx";

Console.OutputEncoding = Encoding.UTF8;

return await FindRepoRoot(new DirectoryInfo(AppContext.BaseDirectory)).Match(
    async repoRoot =>
    {
        using var aocHandler = new HttpClientHandler();
        var runner = new AocRunner(Console.Out, repoRoot, YearAssemblies(), aocHandler);
        return await runner.Run(args);
    },
    () =>
    {
        Console.Out.WriteLine($"Could not find {SolutionFileName} above {AppContext.BaseDirectory}");
        return Task.FromResult(2);
    });

static Option<DirectoryInfo> FindRepoRoot(DirectoryInfo directory) =>
    File.Exists(Path.Combine(directory.FullName, SolutionFileName))
        ? directory
        : Optional(directory.Parent).Bind(FindRepoRoot);

static IReadOnlyList<Assembly> YearAssemblies() =>
    Directory.GetFiles(AppContext.BaseDirectory, "AdventOfCode20*.dll")
        .Select(Assembly.LoadFrom)
        .ToList();
