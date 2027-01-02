using Microsoft.CodeAnalysis.Diagnostics;

namespace Keboo.SourceWeaver.Sdk;

public readonly struct BuildProperties(AnalyzerConfigOptions options)
{
    private readonly AnalyzerConfigOptions? _options = options;

    public string? Get(string name) =>
        _options is not null && _options.TryGetValue($"build_property.{name}", out var value) ? value : null;

    internal bool IsEnabled(string? name) =>
        name is null || !string.Equals(Get(name)?.Trim(), "false", StringComparison.OrdinalIgnoreCase);
}
