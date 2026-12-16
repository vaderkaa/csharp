namespace FormValidator.Lib;

// TODO: Stage 1
public class RequiredAttribute : ValidationAttribute
{
    public override string ErrorMessage => "Field is required";

    public override bool IsValid(object? value)
    {
        if (value is null)
            return false;

        if (value is string s)
            return !string.IsNullOrWhiteSpace(s);

        return true;
    }
}

// TODO: Stage 1
public class MaxLengthAttribute(int length) : ValidationAttribute
{
    public override string ErrorMessage => $"Length must be at most {length}";

    public override bool IsValid(object? value)
    {
        if (value is string s)
            return s.Length <= length;

        return true;
    }
}

// TODO: Stage 1
public class RangeAttribute(int min, int max) : ValidationAttribute
{
    public override string ErrorMessage => $"Value must be between {min} and {max}";

    public override bool IsValid(object? value)
    {
        if (value is int i)
            return i >= min && i <= max;

        return false;
    }
}