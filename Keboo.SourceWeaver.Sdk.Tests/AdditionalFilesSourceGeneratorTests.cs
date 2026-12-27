using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Keboo.SourceWeaver.Sdk.Tests;

public class AdditionalFilesSourceGeneratorTests : UnitTestBase
{
    [Test]
    public async Task GeneratesFromFilesWithTheSameNameAndOmitsSkippedOutput()
    {
        var result = CSharpGeneratorDriver.Create(
                [new FileGenerator().AsSourceGenerator()],
                [
                    new TextAdditionalFile("/first/model.txt", "First"),
                    new TextAdditionalFile("/second/model.txt", "Second"),
                    new TextAdditionalFile("/skip/model.txt", "Skipped")
                ])
            .RunGenerators(CSharpCompilation.Create("Test"), CT)
            .GetRunResult();

        var sources = result.Results.Single().GeneratedSources;
        await Assert.That(result.Diagnostics).IsEmpty();
        await Assert.That(sources.Select(source => source.HintName).Distinct().Count()).IsEqualTo(2);
        await Assert.That(sources.Select(source => source.SourceText.ToString().Trim()).ToArray())
            .IsEquivalentTo(["internal class First { }", "internal class Second { }"]);
    }

    private sealed class FileGenerator : AdditionalFilesSourceGenerator
    {
        protected override GenerationResult Generate(GenerationFileContext context)
        {
            context.Output.AddNamespaceMember($"internal class {context.Text} {{ }}");
            return context.Path == "/skip/model.txt" ? GenerationResult.Skip : GenerationResult.Success;
        }
    }
}

internal sealed class TextAdditionalFile(string path, string text) : AdditionalText
{
    public override string Path => path;

    public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
}
