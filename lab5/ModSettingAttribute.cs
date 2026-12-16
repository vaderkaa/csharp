namespace MiniMod.Contracts;

[AttributeUsage(AttributeTargets.Field)]
public class ModSettingAttribute(string description) : Attribute
{
    public string Description { get; } = description;
}