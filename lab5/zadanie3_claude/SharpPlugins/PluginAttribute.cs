namespace SharpPlugins;

[AttributeUsage(AttributeTargets.Class)]
public class PluginAttribute : Attribute
{
    public string Name { get; }
    public int Priority { get; set; } = 0;
    public string? Description { get; set; } = null;

    public PluginAttribute(string name)
    {
        Name = name;
    }
}
