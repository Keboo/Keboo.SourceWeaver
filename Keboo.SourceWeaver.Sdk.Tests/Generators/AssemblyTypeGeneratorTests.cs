using Keboo.SourceWeaver.Sdk.Generators;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Keboo.SourceWeaver.Sdk.Tests.Generators;

public class AssemblyTypeGeneratorTests : UnitTestBase
{
    private sealed class ServiceGenerator : AssemblyTypeGenerator
    {
        public AssemblyTypeContext Context { get; private set; } = null!;

        protected override string GetOutputHintName(AssemblyTypeContext context) => "Services.g.cs";

        public override GenerationResult Generate(AssemblyTypeContext context)
        {
            Context = context;
            if (context.GetTypeDefinition("System.Collections.Generic.List`1") is not { } listType)
            {
                return GenerationResult.Skip;
            }

            foreach (var type in context.AssemblyTypes.Where(type => type.Name == "Model"))
            {
                foreach (var property in type.Properties.Where(property => property.PropertyType.OriginalDefinition == listType))
                {
                    var output = context.CreateFromCurrent();
                    output.Namespace = type.Namespace;
                    output.AddNamespaceMember($$"""
                        public class {{property.GenericTypeArguments[0].Name}}Service
                        {
                            public {{property.PropertyType.FullName}} Read({{type.FullName}} model) => model.{{property.Name}};
                        }
                        """);
                }
            }

            return GenerationResult.Success;
        }
    }

    [Test]
    public async Task GeneratesDistinctSourcesFromAllPartsOfAType()
    {
        var compilation = CreateCompilation(
            CSharpSyntaxTree.ParseText("""
                using System.Collections.Generic;
                namespace Demo;
                public partial record Model { public List<First> Entries => new(); }
                public record First;
                public interface IModel { }
                public enum Status { Active }
                public delegate void Changed();
                file class Local { }
                """, path: "First.cs"),
            CSharpSyntaxTree.ParseText("""
                using System.Collections.Generic;
                namespace Demo;
                public partial record Model { public List<Outer.Second> OtherEntries => new(); }
                public class Outer { public record struct Second; }
                file class Local { }
                """, path: "Second.cs"));
        var generator = new ServiceGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, CT);
        var sources = driver.GetRunResult().Results.Single().GeneratedSources;

        await Assert.That(diagnostics).IsEmpty();
        await Assert.That(updated.GetDiagnostics(CT).Where(d => d.Severity == DiagnosticSeverity.Error)).IsEmpty();
        await Assert.That(sources.Length).IsEqualTo(2);
        await Assert.That(sources[0].HintName).IsEqualTo("Services.g.cs");
        await Assert.That(sources[1].HintName).IsEqualTo("Services_1.g.cs");
        await Assert.That(sources.Any(source => source.SourceText.ToString().Contains("class FirstService"))).IsTrue();
        await Assert.That(sources.Any(source => source.SourceText.ToString().Contains("class SecondService"))).IsTrue();

        var types = generator.Context.AssemblyTypes.ToArray();
        await Assert.That(types.Length).IsEqualTo(9);
        await Assert.That(types.Count(type => type.Name == "Model")).IsEqualTo(1);
        await Assert.That(types.Count(type => type.Name == "Local")).IsEqualTo(2);
        var names = types.Select(type => type.Name).ToHashSet();
        await Assert.That(names.SetEquals(["Model", "First", "Second", "Outer", "IModel", "Status", "Changed", "Local"])).IsTrue();
        await Assert.That(generator.Context.GetTypeDefinition("Demo.Outer+Second")?.FullName).IsEqualTo("global::Demo.Outer.Second");
        await Assert.That(generator.Context.GetTypeDefinition("Demo.Missing")).IsNull();
    }

    [Test]
    public async Task RegeneratesWhenAPropertyChangesInAnotherPartOfAType()
    {
        var firstPart = CSharpSyntaxTree.ParseText("namespace Demo; public partial class Model { }");
        var secondPart = CSharpSyntaxTree.ParseText("""
            using System.Collections.Generic;
            namespace Demo;
            public partial class Model { public List<First> Entries => new(); }
            public class First { }
            """);
        var compilation = CreateCompilation(firstPart, secondPart);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ServiceGenerator().AsSourceGenerator());

        driver = driver.RunGenerators(compilation, CT);
        var before = driver.GetRunResult().Results.Single().GeneratedSources.Single();
        await Assert.That(before.SourceText.ToString().Contains("class FirstService")).IsTrue();

        var changedPart = CSharpSyntaxTree.ParseText("""
            using System.Collections.Generic;
            namespace Demo;
            public partial class Model { public List<First> UpdatedEntries => new(); }
            public class First { }
            """);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation.ReplaceSyntaxTree(secondPart, changedPart),
            out var updated, out var diagnostics, CT);
        var after = driver.GetRunResult().Results.Single().GeneratedSources.Single();

        await Assert.That(diagnostics).IsEmpty();
        await Assert.That(updated.GetDiagnostics(CT).Where(d => d.Severity == DiagnosticSeverity.Error)).IsEmpty();
        await Assert.That(after.HintName).IsEqualTo(before.HintName);
        await Assert.That(after.SourceText.ToString().Contains("model.UpdatedEntries")).IsTrue();
    }

    [Test]
    public async Task HonorsExplicitHintNamesAndOmitsEmptyOutputs()
    {
        var result = CSharpGeneratorDriver.Create(new NamedOutputGenerator().AsSourceGenerator())
            .RunGenerators(CreateCompilation(), CT)
            .GetRunResult();

        await Assert.That(result.Diagnostics).IsEmpty();
        var sources = result.Results.Single().GeneratedSources;
        await Assert.That(sources.Select(source => source.HintName).ToArray())
            .IsEquivalentTo(["Custom.g.cs", "NamedOutputGenerator.g.cs"]);
    }

    private sealed class NamedOutputGenerator : AssemblyTypeGenerator
    {
        public override GenerationResult Generate(AssemblyTypeContext context)
        {
            context.Output.AddUsing("using System;");
            var customOutput = context.CreateFromCurrent();
            customOutput.HintName = "Custom.g.cs";
            customOutput.AddNamespaceMember("internal class Custom { }");
            context.CreateFromCurrent();
            context.CreateFromCurrent().AddNamespaceMember("internal class Default { }");
            return GenerationResult.Success;
        }
    }

    private static CSharpCompilation CreateCompilation(params SyntaxTree[] syntaxTrees) =>
        CSharpCompilation.Create("Consumer", syntaxTrees,
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
}
