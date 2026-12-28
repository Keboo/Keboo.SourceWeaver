using Microsoft.CodeAnalysis;

namespace Keboo.SourceWeaver.Sdk.Types;

public class TypeDefinition : IEquatable<TypeDefinition?>
{
    private IEnumerable<PropertyDefinition>? _properties;

    public TypeDefinition(ITypeSymbol typeSymbol)
    {
        Symbol = typeSymbol;
        Name = typeSymbol.Name;
        FullName = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        Namespace = typeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespace
            ? containingNamespace.ToDisplayString()
            : null;
    }

    internal ITypeSymbol Symbol { get; }

    public string FullName { get; }

    public string Name { get; }

    public string? Namespace { get; }

    public TypeDefinition OriginalDefinition =>
        SymbolEqualityComparer.Default.Equals(Symbol, Symbol.OriginalDefinition) ? this : new TypeDefinition(Symbol.OriginalDefinition);

    public IEnumerable<PropertyDefinition> Properties
    {
        get => _properties ??= Symbol.GetMembers().OfType<IPropertySymbol>()
            .Select(static property => new PropertyDefinition(property)).ToArray();
        set => _properties = value;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as TypeDefinition);
    }

    public bool Equals(TypeDefinition? other)
    {
        return other is not null &&
               FullName == other.FullName;
    }

    public override int GetHashCode()
    {
        return 733961487 + EqualityComparer<string>.Default.GetHashCode(FullName);
    }

    public static bool operator ==(TypeDefinition? left, TypeDefinition? right)
    {
        return EqualityComparer<TypeDefinition?>.Default.Equals(left, right);
    }

    public static bool operator !=(TypeDefinition? left, TypeDefinition? right)
    {
        return !(left == right);
    }
}
