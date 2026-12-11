namespace PluginContracts;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
// atrybut nakladany na METODY
public sealed class OnInitAttribute : Attribute
{
}