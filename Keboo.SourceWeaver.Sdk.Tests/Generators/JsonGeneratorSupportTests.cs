using System.Text.Json;

using Keboo.SourceWeaver.Generators;
using Keboo.SourceWeaver.Sdk.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Keboo.SourceWeaver.Sdk.Tests.Generators;

public class JsonGeneratorSupportTests : UnitTestBase
{
    [Test]
    public async Task OnlyEmitsJsonHelpersWhenTheCompilationReferencesSystemTextJson()
    {
        var compilation = CSharpCompilation.Create("Consumer", references:
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(SourceProductionContext).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(AdditionalFilesSourceGenerator).Assembly.Location)
        ]);
        var jsonReference = MetadataReference.CreateFromFile(typeof(JsonSerializer).Assembly.Location);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new JsonGeneratorSupportSourceGenerator().AsSourceGenerator());

        driver = driver.RunGenerators(compilation, CT);
        await Assert.That(driver.GetRunResult().GeneratedTrees).IsEmpty();
        await Assert.That(driver.GetRunResult().Diagnostics).IsEmpty();

        driver = driver.RunGenerators(compilation.AddReferences(jsonReference), CT);
        await Assert.That(driver.GetRunResult().GeneratedTrees.Length).IsEqualTo(3);
        await Assert.That(driver.GetRunResult().Diagnostics).IsEmpty();

        driver = driver.RunGenerators(compilation, CT);
        await Assert.That(driver.GetRunResult().GeneratedTrees).IsEmpty();
        await Assert.That(driver.GetRunResult().Diagnostics).IsEmpty();
    }

    [Test]
    public async Task DoesNotEmitJsonHelpersInProjectsWithoutRoslyn()
    {
        var compilation = CSharpCompilation.Create("Consumer", references:
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(AdditionalFilesSourceGenerator).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(JsonSerializer).Assembly.Location)
        ]);

        var result = CSharpGeneratorDriver.Create(new JsonGeneratorSupportSourceGenerator().AsSourceGenerator())
            .RunGenerators(compilation, CT)
            .GetRunResult();

        await Assert.That(result.GeneratedTrees).IsEmpty();
        await Assert.That(result.Diagnostics).IsEmpty();
    }
}
