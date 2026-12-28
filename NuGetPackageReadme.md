# Keboo.SourceWeaver.Sdk

## Generate source from an attribute

Derive from `ClassAttributeGenerator<TAttribute>` or `PropertyAttributeGenerator<TAttribute>` and
register your generator with `[Generator(LanguageNames.CSharp)]`. In `Generate`, write to
`context.Output`. It uses the target namespace and wraps class members in a partial declaration
of the target class. Use `AddNamespaceMember` for declarations that belong outside that class.

For example, a `ClassAttributeGenerator<NotifyPropertyChangedAttribute>` can generate an
interface and its event together without writing the partial class declaration:

```csharp
public override GenerationResult Generate(GenerationTypeContext context)
{
    context.Output.AddUsing("using System.ComponentModel;");
    context.Output.AddClassInterface("INotifyPropertyChanged");
    context.Output.AddClassMember("public event PropertyChangedEventHandler? PropertyChanged;");
    return GenerationResult.Success;
}
```

Property generators use the same `context.Output.AddClassMember(...)` API and can interpolate
`context.PropertyType` and `context.PropertyName` into a raw string. Each target has one shared
default output, so helpers can contribute to the same file. Set `context.Output.HintName` to
override the generator's default hint name. Return `GenerationResult.Skip` to
discard the output. An empty default output (including one with only `using` directives) is not emitted.

## Generate source from an additional file

Derive from `AdditionalFilesSourceGenerator` and override
`protected GenerationResult Generate(GenerationFileContext context)`. Use `context.Path` and
`context.Text` to read the input and the same `context.Output` API to build the source.
Return `GenerationResult.Success` to emit it or `GenerationResult.Skip` to discard it.
The SDK derives a hint name from the input; set `context.Output.HintName` to supply your own unique name.
Use `context.ReportDiagnostic(...)` to report an error, even if you skip output.

## Generate source from the types in a project

Derive from `Keboo.SourceWeaver.Sdk.Generators.AssemblyTypeGenerator`, register the concrete
generator with `[Generator(LanguageNames.CSharp)]`, and override `Generate(AssemblyTypeContext)`.
`context.AssemblyTypes` contains the C# types declared in the project, including nested types and
records. Partial declarations appear as a single type with properties from all its parts.
Referenced assemblies are not scanned.

Use ``context.GetTypeDefinition("System.Collections.Generic.List`1")`` to look up a type in the
compilation or its references. The lookup returns `null` if no unique match can be resolved.
Compare the result with `property.PropertyType.OriginalDefinition` to match constructed types
such as `List<Person>`, and use `property.GenericTypeArguments` to read their arguments.

Write to `context.Output` for a single file, or call `context.CreateFromCurrent()` for each file
to emit, then return `GenerationResult.Success`.
Set `output.Namespace` if the generated code belongs in a namespace; the assembly itself has no
single namespace. Outputs receive distinct default hint names; set `output.HintName` to supply
your own unique name. Empty outputs and `GenerationResult.Skip` emit nothing.
See the [entity service generator](SampleApp.Generators/EntityServiceGenerator.cs) for a complete example.

## Generate source from JSON or JSON Lines

In your **source-generator project**, reference `Keboo.SourceWeaver.Sdk` and
`Microsoft.CodeAnalysis.CSharp`. The SDK emits the internal JSON generator base classes only when
that project also references `System.Text.Json`, either from its target framework or through a
package reference. The SDK does not install `System.Text.Json`.

Derive from `JsonFileSourceGenerator<TRecord>` for `.json`, or from
`JsonLinesFileSourceGenerator<TRecord>` for `.jsonl`. To support both formats, register one concrete
`internal` generator per format using `[Generator(LanguageNames.CSharp)]`. Both call
`protected GenerationResult Generate(GenerationContext<TRecord> context)` once per
deserialized record. Read the record from `context.Input` and use `context.Location` for
diagnostics. Each record gets its own output and default hint name.

The older three-parameter `Generate` overrides still work for both raw files and JSON records.

If you distribute your own generator, its compiler host must be able to load `System.Text.Json`
and its dependencies. If the host doesn't provide a compatible version, package the required
assemblies alongside your analyzer. The application using your generator doesn't need a JSON
package reference just to supply `AdditionalFiles`.

In the project **using** the generator, add your input files:

```xml
<ItemGroup>
  <AdditionalFiles Include="Models.json;Models.jsonl" />
</ItemGroup>
```

Use a single record or an array of records in `.json`. In `.jsonl`, put one complete JSON record on
each nonblank line. Records are deserialized using `System.Text.Json` defaults, so JSON property names
must match the model's property names unless you map them with `[JsonPropertyName]`.

Override `AdditionalFileSelector` and combine it with `base.AdditionalFileSelector(file)` to opt in to
specific filenames instead of reading all additional files with that generator's extension.
Unreadable files and invalid records are reported as compiler errors; a malformed JSONL line does not
prevent generation from other lines. The sample generators share the same class output code: each
record's unique `name` becomes the C# class name, and its `value` becomes a string constant.
