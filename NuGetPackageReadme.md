# Keboo.SourceWeaver.Sdk

## Generate source from JSON or JSON Lines

In your **source-generator project**, reference `Keboo.SourceWeaver.Sdk` and
`Microsoft.CodeAnalysis.CSharp`. The SDK emits the internal JSON generator base classes only when
that project also references `System.Text.Json`, either from its target framework or through a
package reference. The SDK does not install `System.Text.Json`.

Derive from `JsonFileSourceGenerator<TRecord>` for `.json`, or from
`JsonLinesFileSourceGenerator<TRecord>` for `.jsonl`. To support both formats, register one concrete
`internal` generator per format using `[Generator(LanguageNames.CSharp)]`. Both share the same
`Generate(SourceProductionContext, TRecord, Location)` override; it runs once per deserialized
record. Use a unique hint name for every call to `AddSource` within a generator.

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
