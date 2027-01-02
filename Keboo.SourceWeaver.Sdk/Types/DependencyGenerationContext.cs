using Keboo.SourceWeaver.Sdk.Output;

using Microsoft.CodeAnalysis;

namespace Keboo.SourceWeaver.Sdk.Types;

public sealed class DependencyGenerationContext : GenerationContext
{
    private readonly SourceProductionContext _production;

    internal DependencyGenerationContext(AssemblyIdentity dependency, BuildProperties buildProperties, SourceProductionContext production) : base(buildProperties)
    {
        Assembly = dependency;
        _production = production;
    }

    public AssemblyIdentity Assembly { get; }
    public CancellationToken CancellationToken => _production.CancellationToken;

    public void ReportDiagnostic(Diagnostic diagnostic) => _production.ReportDiagnostic(diagnostic);
}
