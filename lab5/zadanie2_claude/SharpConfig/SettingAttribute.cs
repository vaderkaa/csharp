namespace SharpConfig;

[AttributeUsage(AttributeTargets.Property)]
public class SettingAttribute : Attribute
{
    public string Key { get; }
    public string? Help { get; set; } = null;

    public SettingAttribute(string key)
    {
        Key = key;
    }
}
