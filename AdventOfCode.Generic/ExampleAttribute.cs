namespace AdventOfCode.Generic;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ExampleAttribute(string expected) : Attribute
{
    public string Expected { get; } = expected;

    public string File { get; init; } = "example.txt";
}
