using System.Reflection;

namespace FormValidator.Lib;

public static class Validator
{
    public static List<ValidationError> Validate(object obj)
    {
        var errors = new List<ValidationError>();
        Validate(obj, "", errors);
        return errors;
    }

    // TODO: Stage 2 - validate properties of obj, add errors with property name prefixed by prefix
    // TODO: Stage 3 - validate properties marked with [Nested] recursively
    private static void Validate(object obj, string prefix, List<ValidationError> errors)
    {
        //throw new NotImplementedException();

        Type objType = obj.GetType();

        foreach(PropertyInfo prop in objType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            Type propType = prop.PropertyType;
            
            var propValue = prop.GetValue(prop);

            foreach(var attribute in propType.GetCustomAttributes<ValidationAttribute>(inherit: true))
            {
                if(attribute.IsValid())
                {
                    errors.Add(new ValidationError(prefix + propType.Name, ""));
                }
            }
        }
    }
}
