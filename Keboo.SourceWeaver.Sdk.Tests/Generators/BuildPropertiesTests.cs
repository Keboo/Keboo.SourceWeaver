using Keboo.SourceWeaver.Sdk.Generators;
using Keboo.SourceWeaver.Sdk.Output;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using ConfigOptions = Keboo.SourceWeaver.Sdk.Tests.Generators.CSharpSourceGeneratorVerifier<
    Keboo.SourceWeaver.Sdk.Tests.Generators.ClassAttributeGeneratorTests.ClassTestGenerator>.TestAnalyzerConfigOptionsProvider;

namespace Keboo.SourceWeaver.Sdk.Tests.Generators;

public class BuildPropertiesTests : UnitTestBase
{
    [Test]
    public async Task BuiltInGeneratorContextsReadUpdatedAndRemovedProperties()
    {
        var compilation = CSharpCompilation.Create("Consumer", [
            CSharpSyntaxTree.ParseText("""
                namespace Keboo.SourceWeaver.Sdk.Tests.Generators;
                public sealed class BuildSettingsAttribute : System.Attribute { }

                [BuildSettings]
                public class Target
                {
                    [BuildSettings]
                    public int Value { get; set; }
                }
                """)
        ], [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        IIncrementalGenerator[] generators = [
            new ClassGenerator(), new PropertyGenerator(), new AssemblyGenerator(),
            new FileGenerator(), new JsonGenerator(), new JsonLinesGenerator()
        ];
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators.Select(generator => generator.AsSourceGenerator()),
            [
                new TextAdditionalFile("/file.txt", ""),
                new TextAdditionalFile("/file.json", "{}"),
                new TextAdditionalFile("/file.jsonl", "{}")
            ],
            optionsProvider: Options("First"));

        driver = driver.RunGenerators(compilation, CT);
        await AssertGenerated(driver, "First");

        driver = driver.WithUpdatedAnalyzerConfigOptions(Options("Second")).RunGenerators(compilation, CT);
        await AssertGenerated(driver, "Second");

        driver = driver.WithUpdatedAnalyzerConfigOptions(new ConfigOptions([])).RunGenerators(compilation, CT);
        await AssertGenerated(driver, "");
    }

    private static async Task AssertGenerated(GeneratorDriver driver, string value)
    {
        var result = driver.GetRunResult();
        await Assert.That(result.Diagnostics).IsEmpty();
        await Assert.That(result.GeneratedTrees.Select(tree => tree.GetText().ToString().Trim()).ToArray()).IsEquivalentTo(
            new[] { "Class", "Property", "Assembly", "File", "Json", "JsonLines" }
                .Select(kind => $"internal class {kind}{value} {{ }}").ToArray());
    }

    private static ConfigOptions Options(string suffix) => new(new() { ["build_property.ClassSuffix"] = suffix });

    private static GenerationResult Emit(GenerationOutput output, string prefix, string? suffix)
    {
        output.AddNamespaceMember($"internal class {prefix}{suffix} {{ }}");
        return GenerationResult.Success;
    }

    private sealed class ClassGenerator : ClassAttributeGenerator<BuildSettingsAttribute>
    {
        public override GenerationResult Generate(GenerationTypeContext context) =>
            Emit(context.NewOutput(new()), "Class", context.GetBuildProperty("ClassSuffix"));
    }

    private sealed class PropertyGenerator : PropertyAttributeGenerator<BuildSettingsAttribute>
    {
        public override GenerationResult Generate(GenerationPropertyContext context) =>
            Emit(context.NewOutput(new()), "Property", context.GetBuildProperty("ClassSuffix"));
    }

    private sealed class AssemblyGenerator : AssemblyTypeGenerator
    {
        public override GenerationResult Generate(AssemblyTypeContext context) =>
            Emit(context.Output, "Assembly", context.GetBuildProperty("ClassSuffix"));
    }

    private sealed class FileGenerator : AdditionalFilesSourceGenerator
    {
        protected override Func<AdditionalText, bool> AdditionalFileSelector { get; } = file => file.Path == "/file.txt";
        protected override GenerationResult Generate(GenerationFileContext context) =>
            Emit(context.Output, "File", context.GetBuildProperty("ClassSuffix"));
    }

    private sealed class JsonGenerator : JsonFileSourceGenerator<Record>
    {
        protected override GenerationResult Generate(GenerationContext<Record> context) =>
            Emit(context.Output, "Json", context.GetBuildProperty("ClassSuffix"));
    }

    private sealed class JsonLinesGenerator : JsonLinesFileSourceGenerator<Record>
    {
        protected override GenerationResult Generate(GenerationContext<Record> context) =>
            Emit(context.Output, "JsonLines", context.GetBuildProperty("ClassSuffix"));
    }

    public sealed class Record { }
}

public sealed class BuildSettingsAttribute : Attribute { }
