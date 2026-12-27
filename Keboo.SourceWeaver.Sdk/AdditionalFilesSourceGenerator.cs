using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Keboo.SourceWeaver.Sdk;

public abstract class AdditionalFilesSourceGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor UnreadableFile = new(
        "SW0001", "Cannot read additional file", "Cannot read additional file '{0}'",
        "SourceWeaver", DiagnosticSeverity.Error, isEnabledByDefault: true);

    protected virtual Func<AdditionalText, bool> AdditionalFileSelector { get; } = static _ => true;

    protected abstract void Generate(SourceProductionContext context, string path, SourceText text);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var files = context.AdditionalTextsProvider.Where(AdditionalFileSelector);
        context.RegisterSourceOutput(files, (productionContext, file) =>
        {
            var text = file.GetText(productionContext.CancellationToken);
            if (text is null)
            {
                var position = new LinePosition(0, 0);
                var location = Location.Create(file.Path, default, new LinePositionSpan(position, position));
                productionContext.ReportDiagnostic(Diagnostic.Create(UnreadableFile, location, file.Path));
                return;
            }

            Generate(productionContext, file.Path, text);
        });
    }
}
