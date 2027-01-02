using System.Collections.Immutable;

using Keboo.SourceWeaver.Sdk.Output;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;

namespace Keboo.SourceWeaver.Sdk.Generators;

public abstract class AttributeGenerator<TAttribute, TContext> : IIncrementalGenerator
    where TAttribute : Attribute
    where TContext : GenerationContext
{
    private protected AttributeGenerator() { }

    protected string GetAttributeFullName() => typeof(TAttribute).FullName!;

    protected abstract string GetOutputHintName(TContext context);

    public abstract GenerationResult Generate(TContext context);

    protected abstract TContext? GetGenerationContext(GeneratorAttributeSyntaxContext ctx, BuildProperties buildProperties, CancellationToken token);

    protected abstract bool IsTargetNode(SyntaxNode node, CancellationToken token);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var outputResults = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                GetAttributeFullName(),
                IsTargetNode,
                static (target, _) => target)
            .Combine(context.AnalyzerConfigOptionsProvider)
            .SelectMany((input, token) =>
            {
                var (target, options) = input;
                var buildProperties = new BuildProperties(options.GlobalOptions);
                if (GetGenerationContext(target, buildProperties, token) is not { } item)
                {
                    return [];
                }
                if (Generate(item) is { IsSuccess: true })
                {
                    var rv = ImmutableArray.CreateBuilder<GenerationOutputResult>();
                    string hintName = GetOutputHintName(item);

                    foreach(var outputItem in item.GeneratedOutputs)
                    {
                        IndentingStringBuilder sb = new();
                        outputItem.WriteOutput(sb);
                        rv.Add(new GenerationOutputResult(outputItem.HintName ?? hintName, sb.ToString()));
                    }

                    return rv;
                }
                return [];
            })
            .Where(static outputResult => outputResult is not null);

        context.RegisterSourceOutput(outputResults,
            static (spc, outputResult) => spc.AddSource(outputResult!.OutputHintName, outputResult.GeneratedCode));
    }
}
