using Keboo.SourceWeaver.Sdk.Output;

namespace Keboo.SourceWeaver.Sdk.Types;

public class GenerationContext
{
    public NamespaceDefinition? Namespace { get; init; }

    private readonly List<GenerationOutput> _generatedOutputs = [];
    private GenerationOutput? _output;

    internal IEnumerable<GenerationOutput> GeneratedOutputs =>
        _generatedOutputs.Where(output => output != _output || output.HasContent);

    /// <summary>
    /// Gets the shared output for the current target. It is emitted on success only if it
    /// contains a member or adds an interface to the target class.
    /// </summary>
    public GenerationOutput Output => _output ??= CreateFromCurrent();

    public GenerationOutput NewOutput(GenerationOutput output)
    {
        _generatedOutputs.Add(output);
        return output;
    }

    public virtual GenerationOutput CreateFromCurrent()
    {
        var rv = new GenerationOutput
        {
            Namespace = Namespace?.Namespace
        };
        NewOutput(rv);
        return rv;
    }
}
