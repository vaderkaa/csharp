using System.Reflection;
using SharpConfig.Exceptions;

namespace SharpConfig;

public abstract class SharpConfigBase
{
    public void ValidateModel()
    {
        ValidateSettings();
        ValidateRules();
    }

    public void ValidateSettings()
    {
        var attributesList = new List<string>();

        PropertyInfo[] properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach(var property in properties)
        {
            SettingAttribute? setting = property.GetCustomAttribute<SettingAttribute>();
            if (setting is null)
                continue;

            Type type = property.PropertyType;

            Type[] interfaces = type.GetInterfaces();
            bool flag = false;
            foreach(var iface in interfaces)
            {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IParsable<>))
                    flag = true;
            }
            if (flag == false && type != typeof(string))
                throw new InvalidTypeException(property.Name, property.PropertyType);

            attributesList.Add(setting.Key);
        }

        var duplicates = EnumerableExtensions.FindDuplicates<string>(attributesList);
        if(duplicates.Any() == true)
            throw new DuplicateValuesException<string>(duplicates);
    }

    public void ValidateRules()
    {
        var attributesList = new List<int>();

        MethodInfo[] methods = GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance);

        foreach(var method in methods)
        {
            RuleAttribute? rule = method.GetCustomAttribute<RuleAttribute>();
            if (rule is null)
                continue;

            if (method.ReturnType != typeof(bool) || method.GetParameters().Length > 0)
                throw new InvalidTypeException(method.Name, method.ReturnType);

            attributesList.Add(rule.Order);
        }

        var duplicates = EnumerableExtensions.FindDuplicates<int>(attributesList);
        if (duplicates.Any() == true)
            throw new DuplicateValuesException<int>(duplicates);
    }
}
