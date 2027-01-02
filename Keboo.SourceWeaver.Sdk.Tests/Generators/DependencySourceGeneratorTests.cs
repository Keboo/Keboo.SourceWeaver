using Keboo.SourceWeaver.Sdk.Generators;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using ConfigOptionsProvider = Keboo.SourceWeaver.Sdk.Tests.Generators.CSharpSourceGeneratorVerifier<
    Keboo.SourceWeaver.Sdk.Tests.Generators.DependencySourceGeneratorTests.TestGenerator>.TestAnalyzerConfigOptionsProvider;

namespace Keboo.SourceWeaver.Sdk.Tests.Generators;

public class DependencySourceGeneratorTests : UnitTestBase
{
    [Test]
    [Arguments(null, "4.21.0.0", "true", false)]
    [Arguments("OptionalLibrary.Extras", "4.21.0.0", "true", false)]
    [Arguments("OptionalLibrary", "4.20.99.0", "true", false)]
    [Arguments("optionallibrary", "4.21.0.0", null, true)]
    [Arguments("OptionalLibrary", "4.99.0.0", "true", true)]
    [Arguments("OptionalLibrary", "5.0.0.0", "true", false)]
    [Arguments("OptionalLibrary", "4.21.0.0", "FaLsE", false)]
    public async Task GatesGenerationOnReferenceVersionAndToggle(
        string? assemblyName, string version, string? enabled, bool shouldGenerate)
    {
        var compilation = CreateCompilation(assemblyName, version);
        var generator = new TestGenerator();
        var result = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], optionsProvider: CreateOptions(enabled))
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, CT)
            .GetRunResult();
        var sources = result.Results.Single().GeneratedSources;

        await Assert.That(diagnostics).IsEmpty();
        await Assert.That(updated.GetDiagnostics(CT).Where(d => d.Severity == DiagnosticSeverity.Error)).IsEmpty();
        await Assert.That(generator.Invocations).IsEqualTo(shouldGenerate ? 1 : 0);
        await Assert.That(sources.Length).IsEqualTo(shouldGenerate ? 1 : 0);
        if (shouldGenerate)
        {
            await Assert.That(sources.Single().HintName).IsEqualTo("TestGenerator.g.cs");
            await Assert.That(sources.Single().SourceText.ToString().Contains($"First {version}")).IsTrue();
        }
    }

    [Test]
    public async Task UpdatesOutputWhenConsumerPropertiesOrReferencesChange()
    {
        var compilation = CreateCompilation("OptionalLibrary", "4.21.0.0");
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new TestGenerator().AsSourceGenerator()], optionsProvider: CreateOptions());
        driver = driver.RunGenerators(compilation, CT);

        driver = driver.WithUpdatedAnalyzerConfigOptions(CreateOptions(label: "Second")).RunGenerators(compilation, CT);
        var updated = driver.GetRunResult().Results.Single().GeneratedSources.Single();
        await Assert.That(updated.SourceText.ToString().Contains("Second 4.21.0.0")).IsTrue();

        driver = driver.WithUpdatedAnalyzerConfigOptions(CreateOptions("false")).RunGenerators(compilation, CT);
        await Assert.That(driver.GetRunResult().Results.Single().GeneratedSources).IsEmpty();

        driver = driver.WithUpdatedAnalyzerConfigOptions(CreateOptions("true")).RunGenerators(compilation, CT);
        await Assert.That(driver.GetRunResult().Results.Single().GeneratedSources.Length).IsEqualTo(1);

        driver = driver.RunGenerators(compilation.RemoveReferences(compilation.References.OfType<CompilationReference>()), CT);
        await Assert.That(driver.GetRunResult().Results.Single().GeneratedSources).IsEmpty();
    }

    [Test]
    [Arguments(null, null, "1.0.0.0", true)]
    [Arguments("4.21.0.0", null, "5.0.0.0", true)]
    [Arguments("4.21.0.0", null, "4.20.99.0", false)]
    [Arguments(null, "5.0.0.0", "1.0.0.0", true)]
    [Arguments(null, "5.0.0.0", "5.0.0.0", false)]
    public async Task AppliesEachOptionalVersionBoundIndependently(
        string? minimum, string? maximum, string version, bool shouldGenerate)
    {
        var generator = new TestGenerator(
            minimum is null ? null : Version.Parse(minimum),
            maximum is null ? null : Version.Parse(maximum));
        var result = CSharpGeneratorDriver.Create(generator.AsSourceGenerator())
            .RunGenerators(CreateCompilation("OptionalLibrary", version), CT)
            .GetRunResult();

        await Assert.That(result.Diagnostics).IsEmpty();
        await Assert.That(result.GeneratedTrees.Length).IsEqualTo(shouldGenerate ? 1 : 0);
    }

    private static CSharpCompilation CreateCompilation(string? dependencyName, string version)
    {
        var coreReference = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var consumer = CSharpCompilation.Create("Consumer", references: [coreReference], options: options);
        if (dependencyName is null)
        {
            return consumer;
        }

        var dependency = CSharpCompilation.Create(dependencyName,
            [CSharpSyntaxTree.ParseText($"""[assembly: System.Reflection.AssemblyVersion("{version}")]""")],
            [coreReference], options);
        return consumer.AddReferences(dependency.ToMetadataReference());
    }

    private static ConfigOptionsProvider CreateOptions(string? enabled = null, string label = "First")
    {
        var options = new Dictionary<string, string> { ["build_property.FactoryLabel"] = label };
        if (enabled is not null)
        {
            options.Add("build_property.EnableFactory", enabled);
        }

        return new ConfigOptionsProvider(options);
    }

    public sealed class TestGenerator(Version? minimum, Version? maximum, string? enabledProperty = null)
        : DependencySourceGenerator("OptionalLibrary", minimum, maximum, enabledProperty)
    {
        public TestGenerator() : this(new Version(4, 21, 0, 0), new Version(5, 0, 0, 0), "EnableFactory") { }

        public int Invocations { get; private set; }

        protected override GenerationResult Generate(DependencyGenerationContext context)
        {
            Invocations++;
            context.Output.AddNamespaceMember($$"""
                internal static class Factory
                {
                    public const string Label = "{{context.GetBuildProperty("FactoryLabel")}} {{context.Assembly.Version}}";
                }
                """);
            return GenerationResult.Success;
        }
    }
}
