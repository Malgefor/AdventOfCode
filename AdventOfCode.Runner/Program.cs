using System.Reflection;
using System.Text;

using AdventOfCode.Runner;

using LanguageExt;

using static LanguageExt.Prelude;

Console.OutputEncoding = Encoding.UTF8;

return await FindRepoRoot(new DirectoryInfo(AppContext.BaseDirectory)).Match(
    async repoRoot =>
    {
        // A login redirect must surface as an expired cookie, and the session cookie goes in as a plain header.
        using var aocHandler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
        var runner = new AocRunner(Console.Out, repoRoot, YearAssemblies(), aocHandler);
        return await runner.Run(args);
    },
    () =>
    {
        Console.Out.WriteLine($"Could not find {RepoLayout.SolutionFileName} above {AppContext.BaseDirectory}");
        return Task.FromResult(AocRunner.UsageExitCode);
    });

static Option<DirectoryInfo> FindRepoRoot(DirectoryInfo directory) =>
    File.Exists(RepoLayout.SolutionPath(directory))
        ? directory
        : Optional(directory.Parent).Bind(FindRepoRoot);

static IReadOnlyList<Assembly> YearAssemblies() =>
    Directory.GetFiles(AppContext.BaseDirectory, "AdventOfCode20*.dll")
        .Select(Assembly.LoadFrom)
        .ToList();
