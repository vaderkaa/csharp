namespace FormValidator.Lib;

// TODO: Stage 1
public class RequiredAttribute : ValidationAttribute
{
    public override string ErrorMessage => "Field is required";

    public override bool IsValid(object? value)
    {
        //throw new NotImplementedException();

        if(value is null)
            return false;

        if(value is string)
        {
            string? val = (string)value;
            if (string.IsNullOrWhiteSpace(val))
            {
                Console.WriteLine("Field is required");
                return false;
            }
        }

        return true;
    }
}

// TODO: Stage 1
public class MaxLengthAttribute(int length) : ValidationAttribute
{

    public override string ErrorMessage => $"Length must be at most {length}";

    public override bool IsValid(object? value)
    {
        //throw new NotImplementedException();

        if (value is null)
            return false;

        if (value is string)
        {
            string? val = (string)value;
            if (val.Length > length)
            {
                Console.WriteLine($"Length must be at most {length}");
                return false;
            }
        }

        return true;
    }
}

// TODO: Stage 1
public class RangeAttribute(int min, int max) : ValidationAttribute
{
    public override string ErrorMessage => throw new NotImplementedException();

    public override bool IsValid(object? value)
    {
        //throw new NotImplementedException();

        if (value is null)
            return false;

        if (value is int)
        {
            int? val = (int)value;
            if (val < min || val > max)
            {
                Console.WriteLine($"Value must be between {min} and {max}");
                return false;
            }
            return true;
        }

        return false;
    }
}
