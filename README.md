# Keboo.SourceWeaver

SourceWeaver provides building blocks for C# incremental source generators. See the
[SDK documentation](NuGetPackageReadme.md) and [sample generators](SampleApp.Generators) for examples.

## Start a generator project

With the .NET 11 SDK or later, install the template and scaffold a generator:

```sh
dotnet new install Keboo.SourceWeaver.Templates
dotnet new keboo.sourceweaver -n Demo.Generators
```

See the [template documentation](Keboo.SourceWeaver.Templates/README.md) for instructions on
running the generated example from an application.
