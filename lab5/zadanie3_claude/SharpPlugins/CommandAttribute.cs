namespace SharpPlugins;

[AttributeUsage(AttributeTargets.Method)]
public class CommandAttribute : Attribute
{
    public string Name { get; }
    public string? Help { get; set; } = null;

    public CommandAttribute(string name)
    {
        Name = name;
    }
}
