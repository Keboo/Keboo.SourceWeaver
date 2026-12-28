using Microsoft.CodeAnalysis;

namespace Keboo.SourceWeaver.Sdk.Types;

public class AssemblyTypeContext : GenerationContext
{
    private readonly Compilation? _compilation;

    public AssemblyTypeContext() { }

    internal AssemblyTypeContext(Compilation compilation) => _compilation = compilation;

    public IEnumerable<TypeDefinition> AssemblyTypes { get; set; } = [];

    public TypeDefinition? GetTypeDefinition(string metadataName) =>
        _compilation?.GetTypeByMetadataName(metadataName) is { } symbol ? new TypeDefinition(symbol) : null;
}
