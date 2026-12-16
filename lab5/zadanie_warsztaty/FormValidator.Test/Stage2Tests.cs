//#define STAGE2
using FormValidator.Lib;

namespace FormValidator.Test;

#if STAGE2
// Test-only rules: Stage 2 does not depend on the attributes written in Stage 1.
public class NotZeroAttribute : ValidationAttribute
{
    public override string ErrorMessage => "Must not be zero";
    public override bool IsValid(object? value) => value is not 0;
}

public class NotNullAttribute : ValidationAttribute
{
    public override string ErrorMessage => "Must not be null";
    public override bool IsValid(object? value) => value is not null;
}

public class StartsWithUpperAttribute : ValidationAttribute
{
    public override string ErrorMessage => "Must start with an upper-case letter";
    public override bool IsValid(object? value) => value is not string s || (s.Length > 0 && char.IsUpper(s[0]));
}

public class Product
{
    [NotNull]
    [StartsWithUpper]
    public string? Name { get; set; }

    [NotZero]
    public int Quantity { get; set; }

    public string? Comment { get; set; }

    [NotZero]
    public static int StaticCounter { get; set; }

    [NotNull]
    private string? Secret { get; set; }
}

[TestClass]
public class Stage2Tests
{
    [TestMethod]
    public void Validate_ValidObject_ShouldReturnNoErrors()
    {
        var product = new Product { Name = "Apple", Quantity = 3 };

        var errors = Validator.Validate(product);

        Assert.HasCount(0, errors);
    }

    [TestMethod]
    public void Validate_ShouldReportInvalidProperty()
    {
        var product = new Product { Name = "Apple", Quantity = 0 };

        var errors = Validator.Validate(product);

        CollectionAssert.AreEquivalent(
            new[] { new ValidationError("Quantity", "Must not be zero") },
            errors);
    }

    [TestMethod]
    public void Validate_ShouldCheckEveryAttributeOfProperty()
    {
        var product = new Product { Name = "apple", Quantity = 1 };

        var errors = Validator.Validate(product);

        CollectionAssert.AreEquivalent(
            new[] { new ValidationError("Name", "Must start with an upper-case letter") },
            errors);
    }

    [TestMethod]
    public void Validate_ShouldReportAllErrors()
    {
        var product = new Product { Name = null, Quantity = 0 };

        var errors = Validator.Validate(product);

        CollectionAssert.AreEquivalent(
            new[]
            {
                new ValidationError("Name", "Must not be null"),
                new ValidationError("Quantity", "Must not be zero")
            },
            errors);
    }

    [TestMethod]
    public void Validate_ShouldIgnoreStaticAndNonPublicProperties()
    {
        Product.StaticCounter = 0;
        var product = new Product { Name = "Apple", Quantity = 1 };

        var errors = Validator.Validate(product);

        Assert.HasCount(0, errors);
    }

    [TestMethod]
    public void Validate_ObjectWithoutAttributes_ShouldReturnNoErrors()
    {
        var errors = Validator.Validate(new { A = 1, B = (string?)null });

        Assert.HasCount(0, errors);
    }
}
#endif
