using Keboo.SourceWeaver.Sdk.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

using static Keboo.SourceWeaver.Sdk.Tests.Generators.JsonLinesFileSourceGeneratorTests;

namespace Keboo.SourceWeaver.Sdk.Tests.Generators;

internal class JsonLinesFileSourceGeneratorTests : SourceGeneratorTestBase<ClassGenerator>
{
    public record ClassDefinition(string Name);

    public class ClassGenerator : JsonLinesFileSourceGenerator<ClassDefinition>
    {
        protected override void Generate(SourceProductionContext context, ClassDefinition record, Location location) =>
            context.AddSource($"{record.Name}.g.cs", $"internal class {record.Name} {{ }}");
    }

    [Test]
    public async Task GeneratesClassesFromNonblankJsonLinesOnly()
    {
        var test = new CSharpSourceGeneratorVerifier<ClassGenerator>.Test
        {
            TestCode = """
                internal class UseGenerated
                {
                    (FromLine1, FromLine2) Create() => (new(), new());
                }
                """,
            TestState =
            {
                AdditionalFiles =
                {
                    ("/records.JSONL", "{\"Name\":\"FromLine1\"}\r\n  \r\n{\"Name\":\"FromLine2\"}\r\n"),
                    ("/ignored.json", """{"Name":"FromObject"}""")
                },
                GeneratedSources =
                {
                    GeneratedClass("FromLine1"),
                    GeneratedClass("FromLine2")
                }
            }
        };

        await test.RunAsync(CT);
    }

    [Test]
    public async Task ReportsBadJsonLinesWithoutSkippingValidLines()
    {
        var test = new CSharpSourceGeneratorVerifier<ClassGenerator>.Test
        {
            TestState =
            {
                AdditionalFiles =
                {
                    ("/records.jsonl", """
                        {"Name":"Before"}
                        {
                        null
                        {"Name":"After"}
                        """)
                },
                GeneratedSources =
                {
                    GeneratedClass("Before"),
                    GeneratedClass("After")
                },
                ExpectedDiagnostics =
                {
                    new DiagnosticResult("SW0002", DiagnosticSeverity.Error).WithSpan("/records.jsonl", 2, 1, 2, 2),
                    new DiagnosticResult("SW0002", DiagnosticSeverity.Error).WithSpan("/records.jsonl", 3, 1, 3, 5)
                }
            }
        };

        await test.RunAsync(CT);
    }

    private (string FileName, SourceText SourceText) GeneratedClass(string name) =>
        GetSourceFile($"internal class {name} {{ }}", $"{name}.g.cs");
}
