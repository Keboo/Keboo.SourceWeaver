# Keboo.SourceWeaver.Templates

Scaffold a C# incremental source generator using the SourceWeaver SDK. Use the .NET 11 SDK or later
to build the generator and its consumer.

```sh
dotnet new install Keboo.SourceWeaver.Templates
dotnet new keboo.sourceweaver -n Demo.Generators
dotnet build Demo.Generators
```

The generated `netstandard2.0` project uses NuGet references instead of requiring a checkout of
SourceWeaver. Its `GreetingGenerator` reads `Greeting.txt` as an additional file and generates a
`Greeting.Message` constant. When a consumer references the project as an analyzer, the generator
project also supplies the SourceWeaver SDK assembly to the compiler. The consumer does not need
its own SourceWeaver package reference.

To try it from a sibling application, add this to the application's project file:

```xml
<ItemGroup>
  <ProjectReference Include="../Demo.Generators/Demo.Generators.csproj"
                    OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
  <AdditionalFiles Include="Greeting.txt" />
</ItemGroup>
```

Create `Greeting.txt` in the application directory and read the generated constant:

```csharp
Console.WriteLine(Demo.Generators.Generated.Greeting.Message);
```
