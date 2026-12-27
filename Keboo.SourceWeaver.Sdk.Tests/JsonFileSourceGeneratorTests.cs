using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

using static Keboo.SourceWeaver.Sdk.Tests.JsonFileSourceGeneratorTests;

namespace Keboo.SourceWeaver.Sdk.Tests;

internal class JsonFileSourceGeneratorTests : SourceGeneratorTestBase<ClassGenerator>
{
    public record ClassDefinition(string Name);

    public class ClassGenerator : JsonFileSourceGenerator<ClassDefinition>
    {
        protected override void Generate(SourceProductionContext context, ClassDefinition record, Location location) =>
            context.AddSource($"{record.Name}.g.cs", $"internal class {record.Name} {{ }}");
    }

    [Test]
    public async Task GeneratesClassesFromJsonObjectsAndArraysOnly()
    {
        var test = new CSharpSourceGeneratorVerifier<ClassGenerator>.Test
        {
            TestCode = """
                internal class UseGenerated
                {
                    (FromObject, FromArray1, FromArray2) Create() => (new(), new(), new());
                }
                """,
            TestState =
            {
                AdditionalFiles =
                {
                    ("/object.JSON", """{"Name":"FromObject"}"""),
                    ("/array.json", """
                        [
                          { "Name": "FromArray1" },
                          { "Name": "FromArray2" }
                        ]
                        """),
                    ("/ignored.jsonl", """{"Name":"FromLine"}"""),
                    ("/ignored.txt", "not JSON")
                },
                GeneratedSources =
                {
                    GeneratedClass("FromObject"),
                    GeneratedClass("FromArray1"),
                    GeneratedClass("FromArray2")
                }
            }
        };

        await test.RunAsync(CT);
    }

    [Test]
    public async Task ReportsBadJsonDocumentsAndArrayRecordsWithoutSkippingValidRecords()
    {
        var test = new CSharpSourceGeneratorVerifier<ClassGenerator>.Test
        {
            TestState =
            {
                AdditionalFiles =
                {
                    ("/array.json", """[{"Name":42},{"Name":"FromArray"}]"""),
                    ("/broken.json", "[\n  !\n]")
                },
                GeneratedSources =
                {
                    GeneratedClass("FromArray")
                },
                ExpectedDiagnostics =
                {
                    new DiagnosticResult("SW0002", DiagnosticSeverity.Error).WithSpan("/array.json", 1, 1, 1, 1),
                    new DiagnosticResult("SW0002", DiagnosticSeverity.Error).WithSpan("/broken.json", 2, 1, 2, 4)
                }
            }
        };

        await test.RunAsync(CT);
    }

    [Test]
    public async Task ReportsUnreadableAdditionalFileAtItsPath()
    {
        var result = CSharpGeneratorDriver
            .Create([new ClassGenerator().AsSourceGenerator()], [new UnreadableAdditionalFile()])
            .RunGenerators(CSharpCompilation.Create("Test"), CT)
            .GetRunResult();

        var diagnostic = result.Diagnostics.Single();
        await Assert.That(diagnostic.Id).IsEqualTo("SW0001");
        await Assert.That(diagnostic.Location.GetLineSpan().Path).IsEqualTo("/unreadable.json");
        await Assert.That(result.GeneratedTrees).IsEmpty();
    }

    private (string FileName, SourceText SourceText) GeneratedClass(string name) =>
        GetSourceFile($"internal class {name} {{ }}", $"{name}.g.cs");

    private sealed class UnreadableAdditionalFile : AdditionalText
    {
        public override string Path => "/unreadable.json";

        public override SourceText? GetText(CancellationToken cancellationToken = default) => null;
    }
}
