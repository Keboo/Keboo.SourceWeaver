using Keboo.SourceWeaver.Sdk.Output;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;

namespace Keboo.SourceWeaver.Sdk.Generators;

/// <summary>Generates source once when the consumer references a matching assembly.</summary>
public abstract class DependencySourceGenerator : IIncrementalGenerator
{
    private readonly string _assemblyName;
    private readonly Version? _minimumVersion;
    private readonly Version? _maximumVersionExclusive;
    private readonly string? _enabledPropertyName;

    /// <param name="assemblyName">The simple assembly name, not the NuGet package ID.</param>
    /// <param name="minimumVersion">The inclusive minimum assembly version, or null for no minimum.</param>
    /// <param name="maximumVersionExclusive">The exclusive maximum assembly version, or null for no maximum.</param>
    /// <param name="enabledPropertyName">A compiler-visible MSBuild property. Only false disables generation.</param>
    protected DependencySourceGenerator(
        string assemblyName,
        Version? minimumVersion = null,
        Version? maximumVersionExclusive = null,
        string? enabledPropertyName = null)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            throw new ArgumentException("An assembly name is required.", nameof(assemblyName));
        }

        if (minimumVersion is not null && maximumVersionExclusive is not null && minimumVersion >= maximumVersionExclusive)
        {
            throw new ArgumentException("The exclusive maximum must be greater than the minimum.", nameof(maximumVersionExclusive));
        }

        if (enabledPropertyName is not null && string.IsNullOrWhiteSpace(enabledPropertyName))
        {
            throw new ArgumentException("The enable property name cannot be blank.", nameof(enabledPropertyName));
        }

        _assemblyName = assemblyName;
        _minimumVersion = minimumVersion;
        _maximumVersionExclusive = maximumVersionExclusive;
        _enabledPropertyName = enabledPropertyName;
    }

    protected abstract GenerationResult Generate(DependencyGenerationContext context);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var dependencies = context.CompilationProvider
            .Select((compilation, _) => compilation.ReferencedAssemblyNames.FirstOrDefault(MatchesDependency));

        context.RegisterSourceOutput(dependencies.Combine(context.AnalyzerConfigOptionsProvider), (production, input) =>
        {
            var (dependency, options) = input;
            if (dependency is null)
            {
                return;
            }

            var buildProperties = new BuildProperties(options.GlobalOptions);
            if (!buildProperties.IsEnabled(_enabledPropertyName))
            {
                return;
            }

            var generationContext = new DependencyGenerationContext(dependency, buildProperties, production);
            if (Generate(generationContext).IsSuccess && generationContext.Output.HasContent)
            {
                IndentingStringBuilder builder = new();
                generationContext.Output.WriteOutput(builder);
                production.AddSource(generationContext.Output.HintName ?? $"{GetType().Name}.g.cs", builder.ToString());
            }
        });
    }

    private bool MatchesDependency(AssemblyIdentity reference) =>
        string.Equals(reference.Name, _assemblyName, StringComparison.OrdinalIgnoreCase) &&
        (_minimumVersion is null || reference.Version >= _minimumVersion) &&
        (_maximumVersionExclusive is null || reference.Version < _maximumVersionExclusive);
}
