namespace Keboo.SourceWeaver.Sdk.Types;

public class GenerationPropertyContext(BuildProperties buildProperties)
    : GenerationTypeContext(buildProperties)
{
    public string PropertyAccessModifier { get; init; } = "";
    public string PropertyName { get; init; } = "";
    public string PropertyType { get; init; } = "";
}
