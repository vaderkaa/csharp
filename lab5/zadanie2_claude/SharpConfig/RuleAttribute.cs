namespace SharpConfig;

[AttributeUsage(AttributeTargets.Method)]
public class RuleAttribute : Attribute
{
    public int Order { get; }
    public string Message { get; }

    public RuleAttribute(int order, string message)
    {
        Order = order;
        Message = message;
    }
}
