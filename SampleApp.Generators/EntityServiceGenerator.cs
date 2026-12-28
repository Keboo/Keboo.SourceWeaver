using Keboo.SourceWeaver.Sdk.Generators;
using Keboo.SourceWeaver.Sdk.Output;
using Keboo.SourceWeaver.Sdk.Types;

using Microsoft.CodeAnalysis;

namespace SampleApp.Generators;

[Generator(LanguageNames.CSharp)]
public class EntityServiceGenerator : AssemblyTypeGenerator
{
    public override GenerationResult Generate(AssemblyTypeContext context)
    {
        TypeDefinition? listType = context.GetTypeDefinition("System.Collections.Generic.List`1");
        if (listType is null) return GenerationResult.Skip;

        foreach (var type in context.AssemblyTypes.Where(type => type.FullName == "global::SampleApp.DbContext"))
        {
            foreach (var property in type.Properties.Where(property => property.PropertyType.OriginalDefinition == listType))
            {
                GenerationOutput output = context.CreateFromCurrent();
                output.Namespace = type.Namespace;
                GenerateService(output, type, property);
            }
        }

        return GenerationResult.Success;
    }

    private static void GenerateService(GenerationOutput output, TypeDefinition contextType, PropertyDefinition property)
    {
        var entityType = property.GenericTypeArguments[0];
        string serviceName = $"{entityType.Name}Service";
        output.AddUsing("#nullable enable");
        output.AddNamespaceMember($$"""
            public class {{serviceName}}
            {
                private readonly {{contextType.FullName}} _context;
                public {{serviceName}}({{contextType.FullName}} context)
                {
                    _context = context;
                }

                public {{property.PropertyType.FullName}} Get()
                {
                    return new {{property.PropertyType.FullName}}(_context.@{{property.Name}});
                }

                public {{entityType.FullName}}? Get(int id)
                {
                    return _context.@{{property.Name}}.Find(entity => entity.Id == id);
                }
            }
            """);
    }
}
