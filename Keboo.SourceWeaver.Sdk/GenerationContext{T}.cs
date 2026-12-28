using System.Security.Cryptography;
using System.Text;

using Keboo.SourceWeaver.Sdk.Output;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Keboo.SourceWeaver.Sdk;

public class GenerationContext<TInput>
{
    private readonly int _ordinal;
    private GenerationOutput? _output;

    internal GenerationContext(SourceProductionContext context, TInput input, Location location, int ordinal)
    {
        ProductionContext = context;
        Input = input;
        Location = location;
        _ordinal = ordinal;
    }

    public TInput Input { get; }
    public Location Location { get; }
    public string Path => Location.GetLineSpan().Path;
    public CancellationToken CancellationToken => ProductionContext.CancellationToken;
    public SourceProductionContext ProductionContext { get; }

    public void ReportDiagnostic(Diagnostic diagnostic) => ProductionContext.ReportDiagnostic(diagnostic);

    public GenerationOutput Output => _output ??= new();

    internal void WriteOutput(GenerationResult result)
    {
        if (result.IsSuccess && _output is { HasContent: true })
        {
            IndentingStringBuilder builder = new();
            _output.WriteOutput(builder);
            ProductionContext.AddSource(_output.HintName ?? CreateHintName(), builder.ToString());
        }
    }

    private string CreateHintName()
    {
        using var sha256 = SHA256.Create();
        var hash = BitConverter.ToString(sha256.ComputeHash(Encoding.UTF8.GetBytes(Path))).Replace("-", "");
        return FormattableString.Invariant($"AdditionalFile_{hash}_{Location.SourceSpan.Start}_{_ordinal}.g.cs");
    }
}

public sealed class GenerationFileContext : GenerationContext<SourceText>
{
    internal GenerationFileContext(SourceProductionContext context, SourceText text, Location location)
        : base(context, text, location, ordinal: 0) { }

    public SourceText Text => Input;
}
