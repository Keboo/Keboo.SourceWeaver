using System.Collections.Immutable;
using System.Globalization;

using Keboo.SourceWeaver.Sdk.Output;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Keboo.SourceWeaver.Sdk.Generators;

public abstract class AssemblyTypeGenerator : IIncrementalGenerator
{
    public abstract GenerationResult Generate(AssemblyTypeContext context);

    protected virtual bool IsTargetNode(SyntaxNode node, CancellationToken token) =>
        node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax;

    protected virtual TypeDefinition? GetGenerationContext(GeneratorSyntaxContext context, CancellationToken token)
    {
        var symbol = context.SemanticModel.GetDeclaredSymbol(context.Node, token);
        return symbol is INamedTypeSymbol namedTypeSymbol ? new TypeDefinition(namedTypeSymbol) : null;
    }

    protected virtual string GetOutputHintName(AssemblyTypeContext context) => $"{GetType().Name}.g.cs";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var outputResults = context.SyntaxProvider
            .CreateSyntaxProvider(IsTargetNode, (syntaxContext, token) =>
                GetGenerationContext(syntaxContext, token) is { } type ? new ScannedType(type) : null)
            .Where(static item => item is not null)
            .Collect()
            .Combine(context.CompilationProvider)
            .Combine(context.AnalyzerConfigOptionsProvider)
            .SelectMany((input, token) =>
            {
                var ((items, compilation), options) = input;

                var types = new List<TypeDefinition>();
                var seen = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
                foreach (var item in items)
                {
                    token.ThrowIfCancellationRequested();
                    var type = item!.Definition;
                    if (seen.Add(type.Symbol))
                    {
                        types.Add(type);
                    }
                }

                var buildProperties = new BuildProperties(options.GlobalOptions);
                AssemblyTypeContext assemblyContext = new(buildProperties, compilation)
                {
                    AssemblyTypes = types
                };
                if (!Generate(assemblyContext).IsSuccess)
                {
                    return ImmutableArray<GenerationOutputResult>.Empty;
                }

                var results = ImmutableArray.CreateBuilder<GenerationOutputResult>();
                string? defaultHintName = null;
                int defaultHintIndex = 0;
                foreach (var output in assemblyContext.GeneratedOutputs.Where(static output => output.HasContent))
                {
                    token.ThrowIfCancellationRequested();
                    string? hintName = output.HintName;
                    if (hintName is null)
                    {
                        defaultHintName ??= GetOutputHintName(assemblyContext);
                        hintName = GetIndexedHintName(defaultHintName, defaultHintIndex++);
                    }

                    IndentingStringBuilder sb = new();
                    output.WriteOutput(sb);
                    results.Add(new GenerationOutputResult(hintName, sb.ToString()));
                }
                return results.ToImmutable();
            });

        context.RegisterSourceOutput(outputResults,
            static (spc, outputResult) => spc.AddSource(outputResult.OutputHintName, outputResult.GeneratedCode));
    }

    private static string GetIndexedHintName(string hintName, int index)
    {
        if (index == 0)
        {
            return hintName;
        }

        int suffixPosition = hintName.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
            ? hintName.Length - ".g.cs".Length
            : hintName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                ? hintName.Length - ".cs".Length
                : hintName.Length;
        return hintName.Insert(suffixPosition, "_" + index.ToString(CultureInfo.InvariantCulture));
    }

    // TypeDefinition equality compares names only; tracking each scan by reference keeps property edits visible.
    private sealed class ScannedType(TypeDefinition definition)
    {
        public TypeDefinition Definition { get; } = definition;
    }
}
