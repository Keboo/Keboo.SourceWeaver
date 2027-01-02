using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Keboo.SourceWeaver.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class JsonGeneratorSupportSourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hasRequiredTypes = context.CompilationProvider.Select(static (compilation, _) =>
            compilation.GetTypeByMetadataName("Keboo.SourceWeaver.Sdk.Generators.AdditionalFilesSourceGenerator") is not null &&
            compilation.GetTypeByMetadataName("Microsoft.CodeAnalysis.SourceProductionContext") is not null &&
            compilation.GetTypeByMetadataName("System.Text.Json.JsonSerializer") is not null &&
            compilation.GetTypeByMetadataName("System.Text.Json.JsonDocument") is not null);

        context.RegisterSourceOutput(hasRequiredTypes, static (context, enabled) =>
        {
            if (enabled)
            {
                AddTemplate(context, "JsonRecordSourceGenerator");
                AddTemplate(context, "JsonFileSourceGenerator");
                AddTemplate(context, "JsonLinesFileSourceGenerator");
            }
        });
    }

    private static void AddTemplate(SourceProductionContext context, string name)
    {
        string resourceName = $"Keboo.SourceWeaver.Generators.Templates.{name}.cs";
        using var stream = typeof(JsonGeneratorSupportSourceGenerator).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing generator template '{resourceName}'.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        context.AddSource($"{name}.g.cs", SourceText.From(reader.ReadToEnd(), Encoding.UTF8));
    }
}
