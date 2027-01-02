using Keboo.SourceWeaver.Sdk.Generators;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace SampleApp.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class TemplateGreetingGenerator() : DependencySourceGenerator(
    "Scriban",
    minimumVersion: new Version(7, 0, 0, 0),
    maximumVersionExclusive: new Version(8, 0, 0, 0))
{
    protected override GenerationResult Generate(DependencyGenerationContext context)
    {
        if (bool.TryParse(context.GetBuildProperty("EnableTemplateGreetingGenerator"), out bool enabled) && !enabled)
        {
            return GenerationResult.Skip;
        }

        string name = SymbolDisplay.FormatLiteral(context.GetBuildProperty("TemplateGreetingName") ?? "SourceWeaver", quote: true);
        context.Output.AddNamespaceMember($$$"""
            internal static partial class TemplateGreeting
            {
                static partial void WriteGreeting()
                {
                    var template = global::Scriban.Template.Parse("Hello, {{ name }}!");
                    global::System.Console.WriteLine(template.Render(new { name = {{{name}}} }));
                }
            }
            """);
        return GenerationResult.Success;
    }
}
