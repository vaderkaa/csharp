namespace FormValidator.Lib;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public abstract class ValidationAttribute : Attribute
{
    public abstract string ErrorMessage { get; }

    public abstract bool IsValid(object? value);
}
