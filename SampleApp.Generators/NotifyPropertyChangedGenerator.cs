using Keboo.SourceWeaver.Sdk.Generators;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;

namespace SampleApp.Generators;

[Generator(LanguageNames.CSharp)]
public class NotifyPropertyChangedGenerator : ClassAttributeGenerator<NotifyPropertyChangedAttribute>
{
    public override GenerationResult Generate(GenerationTypeContext context)
    {
        if (context.Type.Name.EndsWith("Foo"))
        {
            return GenerationResult.Skip;
        }

        context.Output.AddUsing("using System.ComponentModel;");
        context.Output.AddClassInterface("INotifyPropertyChanged");
        context.Output.AddClassMember("public event PropertyChangedEventHandler? PropertyChanged;");

        return GenerationResult.Success;
    }
}
