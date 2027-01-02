using Keboo.SourceWeaver.Sdk.Output;

namespace Keboo.SourceWeaver.Sdk.Types;


public class GenerationTypeContext(BuildProperties buildProperties)
    : GenerationContext(buildProperties)
{
    public required TypeDefinition Type { get; init; }

    public override GenerationOutput CreateFromCurrent()
    {
        var rv = base.CreateFromCurrent();
        rv.ClassName = Type.Name;
        return rv;
    }
}
