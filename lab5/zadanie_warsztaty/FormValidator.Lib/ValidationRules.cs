namespace FormValidator.Lib;

// TODO: Stage 1
public class RequiredAttribute : ValidationAttribute
{
    public override string ErrorMessage => throw new NotImplementedException();

    public override bool IsValid(object? value)
    {
        throw new NotImplementedException();
    }
}

// TODO: Stage 1
public class MaxLengthAttribute(int length) : ValidationAttribute
{

    public override string ErrorMessage => throw new NotImplementedException();

    public override bool IsValid(object? value)
    {
        throw new NotImplementedException();
    }
}

// TODO: Stage 1
public class RangeAttribute(int min, int max) : ValidationAttribute
{
    public override string ErrorMessage => throw new NotImplementedException();

    public override bool IsValid(object? value)
    {
        throw new NotImplementedException();
    }
}
