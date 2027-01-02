using SampleApp.Generated;

TemplateGreeting.Run();

Console.WriteLine($"{Thing1.Value}, {Thing2.Value}, {Thing3.Value}, {Thing4.Value}");

internal static partial class TemplateGreeting
{
    public static void Run() => WriteGreeting();

    static partial void WriteGreeting();
}
