namespace MiniMod.Contracts;

[AttributeUsage(AttributeTargets.Class)]
public class ModInfoAttribute : Attribute
{
    public string Name { get; }
    public string Version { get; }
    public string Author { get; set; } = "Unknown";
    public ModInfoAttribute(string name, string version)
    {
        Name = name;
        Version = version;
    }
}