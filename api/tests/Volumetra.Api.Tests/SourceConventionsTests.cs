using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class SourceConventionsTests
{
    private static readonly CSharpParseOptions WithDocumentation =
        CSharpParseOptions.Default.WithDocumentationMode(DocumentationMode.Parse);

    [Fact]
    public void Code_explains_itself_without_comments()
    {
        var comments = HandwrittenFiles().SelectMany(CommentsIn);

        Assert.Empty(comments);
    }

    [Theory]
    [InlineData("var a = 1; // note", 1)]
    [InlineData("/* note */ var a = 1;", 1)]
    [InlineData("/// <summary>Note</summary>\nclass A;", 1)]
    [InlineData("var a = \"https://site.example/* \";", 0)]
    public void Comments_are_told_apart_from_text(string code, int expected) =>
        Assert.Equal(expected, CommentsIn("Sample.cs", code).Count());

    private static IEnumerable<string> HandwrittenFiles() => Directory
        .EnumerateFiles(ApiDirectory(), "*.cs", SearchOption.AllDirectories)
        .Where(path => !Path.GetRelativePath(ApiDirectory(), path)
            .Split(Path.DirectorySeparatorChar)
            .Any(folder => folder is "bin" or "obj" or "Migrations"));

    private static IEnumerable<string> CommentsIn(string path) =>
        CommentsIn(Path.GetRelativePath(ApiDirectory(), path), File.ReadAllText(path));

    private static IEnumerable<string> CommentsIn(string name, string code) => CSharpSyntaxTree
        .ParseText(code, WithDocumentation)
        .GetRoot()
        .DescendantTrivia()
        .Where(trivia => trivia.Kind()
            is SyntaxKind.SingleLineCommentTrivia
            or SyntaxKind.MultiLineCommentTrivia
            or SyntaxKind.SingleLineDocumentationCommentTrivia
            or SyntaxKind.MultiLineDocumentationCommentTrivia)
        .Select(trivia => $"{name}:{trivia.GetLocation().GetLineSpan().StartLinePosition.Line + 1}");

    private static string ApiDirectory([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath("../..", Path.GetDirectoryName(thisFile)!);
}
