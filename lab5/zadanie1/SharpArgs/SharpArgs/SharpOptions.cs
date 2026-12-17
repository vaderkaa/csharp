using SharpArgs.Exceptions;
using System.Reflection;

namespace SharpArgs;

/// <summary>
/// An abstract base class for defining command-line option models.
/// Provides validation logic for flag and options.
/// </summary>
public abstract class SharpOptions
{
    private readonly List<PropertyInfo> _properties = [];

    public SharpOptions()
    {
        // PropertyInfo[] properties = typeof(PropertyInfo).GetProperties(BindingFlags.Public | BindingFlags.Instance);
    }

    /// <summary>
    /// Validates all properties marked with the <see cref="FlagAttribute"/>.
    /// </summary>
    /// <exception cref="InvalidTypeException">Thrown if a flag property is not of type <see cref="bool"/>.</exception>
    /// <exception cref="DuplicateValuesException{T}">Thrown if duplicate short names are found among flags.</exception>
    public virtual void ValidateFlags()
    {
        List<FlagAttribute> flags = new List<FlagAttribute>();

        PropertyInfo[] properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach(var property in properties)
        {
            FlagAttribute? flagAttribute = property.GetCustomAttribute<FlagAttribute>();
            if (flagAttribute is null)
                continue;
            
            if(property.PropertyType == typeof(bool)) // tutaj PropertyType, zeby nie zwrocilo mi PropertyInfo tylko typ wlasciwosci!!!
                    flags.Add(flagAttribute);
            else
                throw new InvalidTypeException(property.PropertyType);
        }

        var duplicates = EnumerableExtensions.FindDuplicates<char>((from flag in flags
                         select flag.Short).ToList());
        if (duplicates.Any())
            throw new DuplicateValuesException<char>(duplicates);
    }

    /// <summary>
    /// Validates all properties marked with the <see cref="OptionAttribute"/>
    /// </summary>
    /// <exception cref="InvalidTypeException">Thrown if an option property's type is not a <see cref="string"/> and does not implement <see cref="IParsable{TSelf}"/>.</exception>
    public virtual void ValidateOptions()
    {
        PropertyInfo[] properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var property in properties)
        {
            OptionAttribute? flagAttribute = property.GetCustomAttribute<OptionAttribute>();
            if (flagAttribute is null)
                continue;

            Type type = property.PropertyType; // czy typ kazdej wlasciwosci implementuje IParsable<> lub jest stringiem
            // typeof(System.IParsable<>).IsAssignableFrom(type) NIE ZADZIALA, BO IParsable<> JEST TYPEM GENERYCZNYM, nie wiemy czy ma int czy string czy co
            Type[] interfaces = type.GetInterfaces();
            bool flag = false;
            foreach (var someInterface in interfaces)
            {
                // czy jest generyczny i czy jest IParsable
                if (someInterface.IsGenericType && someInterface.GetGenericTypeDefinition() == typeof(IParsable<>))
                    flag = true;
            }

            if (flag == false || type != typeof(string))
                throw new InvalidTypeException(type);
        }
    }

    /// <summary>
    /// Validates the entire options model by calling all individual validation methods.
    /// </summary>
    public void ValidateModel()
    {
        ValidateFlags();
        ValidateOptions();
    }
}