using Keboo.SourceWeaver.Sdk.Generators;
using Keboo.SourceWeaver.Sdk.Tests.Generators;
using Keboo.SourceWeaver.Sdk.Types;

namespace Keboo.SourceWeaver.Sdk.Tests;

using static Keboo.SourceWeaver.Sdk.Tests.ClassOutputTests;

public class ClassOutputTests : SourceGeneratorTestBase<OutputTestGenerator>
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class OutputTestAttribute : Attribute;

    public class OutputTestGenerator : ClassAttributeGenerator<OutputTestAttribute>
    {
        public override GenerationResult Generate(GenerationTypeContext context)
        {
            context.Output.AddUsing("using System.ComponentModel;");
            if (context.Type.Name == "Empty")
            {
                return GenerationResult.Success;
            }

            context.Output.AddClassInterface("IMarker");
            if (context.Type.Name == "InterfacesOnly")
            {
                return GenerationResult.Success;
            }

            context.Output.HintName = $"{context.Type.Name}.g.cs";
            context.Output.AddClassInterface("INotifyPropertyChanged");
            context.Output.AddClassMember("public event PropertyChangedEventHandler PropertyChanged;");
            return context.Type.Name == "Skipped" ? GenerationResult.Skip : GenerationResult.Success;
        }
    }

    [Test]
    public async Task EmitsOneFilePerNonemptySuccessfulTarget()
    {
        var test = new CSharpSourceGeneratorVerifier<OutputTestGenerator>.Test
        {
            TestCode = """
                using static Keboo.SourceWeaver.Sdk.Tests.ClassOutputTests;

                namespace Test;

                internal interface IMarker { }

                [OutputTest]
                internal partial class Observed { }

                [OutputTest]
                internal partial class InterfacesOnly { }

                [OutputTest]
                internal partial class Empty { }

                [OutputTest]
                internal partial class Skipped { }
                """,
            TestState =
            {
                GeneratedSources =
                {
                    GetSourceFile("""
                        using System.ComponentModel;
                        namespace Test
                        {
                            partial class Observed : IMarker, INotifyPropertyChanged
                            {
                                public event PropertyChangedEventHandler PropertyChanged;
                            }
                        }

                        """, "Observed.g.cs"),
                    GetSourceFile("""
                        using System.ComponentModel;
                        namespace Test
                        {
                            partial class InterfacesOnly : IMarker
                            {
                            }
                        }

                        """, "InterfacesOnly_OutputTestAttribute.g.cs")
                }
            }
        };
        await test.RunAsync(CT);
    }
}
