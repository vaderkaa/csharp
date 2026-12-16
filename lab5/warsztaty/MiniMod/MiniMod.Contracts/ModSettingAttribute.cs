namespace MiniMod.Contracts;

[AttributeUsage(AttributeTargets.Field)]
public class ModSettingAttribute(string description) : Attribute // konstruktor glowny
{
    public string Description { get; } = description;
}