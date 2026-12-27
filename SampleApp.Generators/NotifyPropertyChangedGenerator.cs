using Keboo.SourceWeaver.Sdk;

using Microsoft.CodeAnalysis;

namespace SampleApp.Generators;

[Generator(LanguageNames.CSharp)]
public class NotifyPropertyChangedGenerator : ClassAttributeGenerator<NotifyPropertyChangedAttribute>
{
    public override GenerationResult Generate(GenerationClassContext context)
    {
        if (context.ClassName.EndsWith("Foo"))
        {
            return GenerationResult.Skip;
        }

        context.Output.AddUsing("using System.ComponentModel;");
        context.Output.AddClassInterface("INotifyPropertyChanged");
        context.Output.AddClassMember("public event PropertyChangedEventHandler? PropertyChanged;");

        return GenerationResult.Success;
    }
}
