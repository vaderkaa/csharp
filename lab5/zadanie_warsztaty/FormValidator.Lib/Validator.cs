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

    private static void Validate(object obj, string prefix, List<ValidationError> errors)
    {
        Type objType = obj.GetType();

        foreach (PropertyInfo prop in objType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            object? propValue = prop.GetValue(obj);

            // Etap 2: walidacja atrybutów bezpośrednio na tej właściwości
            foreach (ValidationAttribute attribute in prop.GetCustomAttributes<ValidationAttribute>())
            {
                if (!attribute.IsValid(propValue))
                {
                    errors.Add(new ValidationError(prefix + prop.Name, attribute.ErrorMessage));
                }
            }

            // Etap 3: rekurencyjna walidacja zagnieżdżonego obiektu
            if (prop.IsDefined(typeof(NestedAttribute)) && propValue is not null)
            {
                Validate(propValue, prefix + prop.Name + ".", errors);
            }
        }
    }
}