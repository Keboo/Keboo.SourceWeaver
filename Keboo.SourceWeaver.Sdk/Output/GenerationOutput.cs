namespace Keboo.SourceWeaver.Sdk.Output;

public class GenerationOutput
{
    private string? _hintName;

    /// <summary>Gets or sets the hint name for this output. A null value uses the generator's default.</summary>
    public string? HintName
    {
        get => _hintName;
        set => _hintName = value is null || !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException("A hint name cannot be blank.", nameof(value));
    }

    private readonly List<string> _usingStatements = [];
    public IReadOnlyList<string> UsingStatements => _usingStatements;
    public void AddUsing(string usingStatement) => _usingStatements.Add(usingStatement);

    private readonly List<string> _namespaceMembers = [];
    public IReadOnlyList<string> NamespaceMembers => _namespaceMembers;
    public void AddNamespaceMember(string member) => _namespaceMembers.Add(member);
    public void AddNamespaceMember(WhitespaceInterpolatedStringHandler member) => _namespaceMembers.Add(member.ToString());

    private readonly List<string> _classMembers = [];
    public IReadOnlyList<string> ClassMembers => _classMembers;
    public void AddClassMember(string member) => _classMembers.Add(member);
    public void AddClassMember(WhitespaceInterpolatedStringHandler member) => _classMembers.Add(member.ToString());

    private readonly List<string> _classInterfaces = [];

    /// <summary>Adds an interface to the generated partial class. Requires <see cref="ClassName"/>.</summary>
    public void AddClassInterface(string interfaceName)
    {
        if (string.IsNullOrWhiteSpace(interfaceName))
        {
            throw new ArgumentException("An interface name is required.", nameof(interfaceName));
        }

        _classInterfaces.Add(interfaceName);
    }

    internal bool HasContent => NamespaceMembers.Count > 0 || ClassMembers.Count > 0 || _classInterfaces.Count > 0;

    internal void WriteOutput(IndentingStringBuilder sb)
    {
        if (!HasContent)
        {
            return;
        }

        if (_classInterfaces.Count > 0 && ClassName is null)
        {
            throw new InvalidOperationException("A class name is required to add a class interface.");
        }

        foreach (var usingStatement in UsingStatements)
        {
            sb.AppendLine(usingStatement);
        }

        if (Namespace is not null)
        {
            sb.AppendLine($"namespace {Namespace}");
            sb.AppendLine("{");
            sb.Indent();
        }

        foreach (var member in NamespaceMembers)
        {
            sb.AppendLines(member);
        }

        if (ClassName is not null && (ClassMembers.Count > 0 || _classInterfaces.Count > 0))
        {
            var interfaces = _classInterfaces.Count == 0 ? "" : $" : {string.Join(", ", _classInterfaces)}";
            sb.AppendLine($"partial class {ClassName}{interfaces}");
            sb.AppendLine("{");
            sb.Indent();
            foreach (var member in ClassMembers)
            {
                sb.AppendLines(member);
            }
            sb.Outdent();
            sb.AppendLine("}");
        }

        if (Namespace is not null)
        {
            sb.Outdent();
            sb.AppendLine("}");
        }
    }

    public string? Namespace { get; set; }
    public string? ClassName { get; set; }
}
