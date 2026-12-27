using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Keboo.SourceWeaver.Sdk;

public abstract class AdditionalFilesSourceGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor UnreadableFile = new(
        "SW0001", "Cannot read additional file", "Cannot read additional file '{0}'",
        "SourceWeaver", DiagnosticSeverity.Error, isEnabledByDefault: true);

    protected virtual Func<AdditionalText, bool> AdditionalFileSelector { get; } = static _ => true;

    protected virtual GenerationResult Generate(GenerationFileContext context)
    {
        Generate(context.ProductionContext, context.Path, context.Text);
        return GenerationResult.Success;
    }

    protected virtual void Generate(SourceProductionContext context, string path, SourceText text) =>
        throw new NotImplementedException("Override Generate(GenerationFileContext) to generate output.");

    protected static void GenerateInput<TInput>(
        SourceProductionContext context,
        TInput input,
        Location location,
        Func<GenerationContext<TInput>, GenerationResult> generate,
        int ordinal)
    {
        var generationContext = new GenerationContext<TInput>(context, input, location, ordinal);
        generationContext.WriteOutput(generate(generationContext));
    }

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var files = context.AdditionalTextsProvider.Where(AdditionalFileSelector);
        context.RegisterSourceOutput(files, (productionContext, file) =>
        {
            var text = file.GetText(productionContext.CancellationToken);
            var location = Location.Create(file.Path, default, new LinePositionSpan(default, default));
            if (text is null)
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(UnreadableFile, location, file.Path));
                return;
            }

            var generationContext = new GenerationFileContext(productionContext, text, location);
            generationContext.WriteOutput(Generate(generationContext));
        });
    }
}
