namespace SharpPlugins;

[AttributeUsage(AttributeTargets.Assembly)]
public class PluginPackAttribute : Attribute
{
    public string Author { get; }
    public string? Website { get; set; } = null;

    public PluginPackAttribute(string author)
    {
        Author = author;
    }
}
