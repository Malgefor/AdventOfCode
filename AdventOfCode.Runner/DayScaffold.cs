using System.Xml;
using System.Xml.Linq;

using LanguageExt;

using static LanguageExt.Prelude;

namespace AdventOfCode.Runner;

public sealed record ScaffoldedDay(Seq<string> Created, Option<string> AddedToSolution);

public static class DayScaffold
{
    private const string SolutionFileName = "AdventOfCode.slnx";

    private const string YearProject =
        """
        <Project Sdk="Microsoft.NET.Sdk">

            <ItemGroup>
                <PackageReference Include="LanguageExt.Core" Version="4.4.9" />
            </ItemGroup>

            <ItemGroup>
                <ProjectReference Include="..\AdventOfCode.Generic\AdventOfCode.Generic.csproj" />
            </ItemGroup>

        </Project>

        """;

    public static Either<string, ScaffoldedDay> Create(
        DirectoryInfo repoRoot, Seq<DiscoveredDay> discovered, NewDayTarget target)
    {
        var yearFolder = Path.Combine(repoRoot.FullName, $"AdventOfCode{target.Year}");
        var dayFolder = Path.Combine(yearFolder, $"Day{target.Day}");
        var existingClass = discovered.Find(day => day.Year == target.Year && day.Day == target.Day);

        return (Directory.Exists(dayFolder), existingClass.Case) switch
        {
            (true, _) => Left($"{dayFolder} already exists, nothing created"),
            (_, DiscoveredDay day) =>
                Left($"{target.Year} Day {target.Day} already exists as {day.Type.FullName}, nothing created"),
            _ => Right(Scaffold(repoRoot, yearFolder, dayFolder, target)),
        };
    }

    private static ScaffoldedDay Scaffold(DirectoryInfo repoRoot, string yearFolder, string dayFolder, NewDayTarget target)
    {
        var projectName = $"AdventOfCode{target.Year}";
        var projectPath = Path.Combine(yearFolder, $"{projectName}.csproj");
        var yearProject = File.Exists(projectPath)
            ? Seq<NewFile>()
            : Seq1(new NewFile(projectPath, YearProject));
        var dayFiles = Seq(
            new NewFile(Path.Combine(dayFolder, $"Day{target.Day}.cs"), DayClass(target)),
            new NewFile(Path.Combine(dayFolder, "input.txt"), string.Empty),
            new NewFile(Path.Combine(dayFolder, "example.txt"), string.Empty));

        Directory.CreateDirectory(dayFolder);
        var created = yearProject.Concat(dayFiles).Map(file =>
        {
            File.WriteAllText(file.Path, file.Content);
            return file.Path;
        }).Strict();

        var addedToSolution = yearProject.IsEmpty
            ? None
            : AddToSolution(Path.Combine(repoRoot.FullName, SolutionFileName), $"{projectName}/{projectName}.csproj");

        return new ScaffoldedDay(created, addedToSolution);
    }

    // Rewrites the solution in its own line-ending style, so adding a year shows up as a one-line diff.
    private static Option<string> AddToSolution(string solutionPath, string projectPath)
    {
        var original = File.ReadAllText(solutionPath);
        var solution = XDocument.Parse(original);
        var root = solution.Root;
        if (root.Elements("Project").Any(project => (string)project.Attribute("Path") == projectPath))
        {
            return None;
        }

        var entry = new XElement("Project", new XAttribute("Path", projectPath));
        root.Elements("Project").LastOrNone().Match(last => last.AddAfterSelf(entry), () => root.Add(entry));

        var newLine = original.Contains("\r\n") ? "\r\n" : "\n";
        var settings = new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            Indent = true,
            IndentChars = "  ",
            NewLineChars = newLine,
            NewLineHandling = NewLineHandling.Replace,
        };
        using var text = new StringWriter();
        using (var writer = XmlWriter.Create(text, settings))
        {
            solution.Save(writer);
        }

        File.WriteAllText(solutionPath, text + (original.EndsWith('\n') ? newLine : string.Empty));
        return projectPath;
    }

    private static string DayClass(NewDayTarget target) =>
        $$"""
        using AdventOfCode.Generic;

        namespace AdventOfCode{{target.Year}}.Day{{target.Day}};

        public sealed class Day{{target.Day}} : IDay
        {
            public object Part1(PuzzleInput input) => throw new NotImplementedException();

            public object Part2(PuzzleInput input) => throw new NotImplementedException();
        }

        """;

    private sealed record NewFile(string Path, string Content);
}
