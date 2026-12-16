//#define STAGE3
using System.Reflection;
using FormValidator.Lib;

namespace FormValidator.Test;

#if STAGE3
// Test-only rule, independent of Stage 1.
public class PositiveAttribute : ValidationAttribute
{
    public override string ErrorMessage => "Must be positive";
    public override bool IsValid(object? value) => value is int i && i > 0;
}

public class Engine
{
    [Positive]
    public int Power { get; set; }
}

public class Car
{
    [Positive]
    public int Wheels { get; set; } = 4;

    [Nested]
    public Engine? Engine { get; set; }

    // Not marked with [Nested] - must not be validated recursively.
    public Engine? SpareEngine { get; set; }
}

public class Garage
{
    [Nested]
    public Car? Car { get; set; }
}

[TestClass]
public class Stage3Tests
{
    [TestMethod]
    public void NestedAttribute_ShouldTargetPropertiesOnly()
    {
        var usage = typeof(NestedAttribute).GetCustomAttribute<AttributeUsageAttribute>();

        Assert.IsNotNull(usage);
        Assert.AreEqual(AttributeTargets.Property, usage.ValidOn);
    }

    [TestMethod]
    public void Validate_ShouldValidateNestedObject()
    {
        var car = new Car { Engine = new Engine { Power = 0 } };

        var errors = Validator.Validate(car);

        CollectionAssert.AreEquivalent(
            new[] { new ValidationError("Engine.Power", "Must be positive") },
            errors);
    }

    [TestMethod]
    public void Validate_ValidNestedObject_ShouldReturnNoErrors()
    {
        var car = new Car { Engine = new Engine { Power = 100 } };

        var errors = Validator.Validate(car);

        Assert.HasCount(0, errors);
    }

    [TestMethod]
    public void Validate_NullNestedObject_ShouldBeSkipped()
    {
        var car = new Car { Engine = null };

        var errors = Validator.Validate(car);

        Assert.HasCount(0, errors);
    }

    [TestMethod]
    public void Validate_PropertyWithoutNested_ShouldNotBeValidatedRecursively()
    {
        var car = new Car { Engine = new Engine { Power = 1 }, SpareEngine = new Engine { Power = 0 } };

        var errors = Validator.Validate(car);

        Assert.HasCount(0, errors);
    }

    [TestMethod]
    public void Validate_ShouldReportOuterAndNestedErrors()
    {
        var car = new Car { Wheels = 0, Engine = new Engine { Power = 0 } };

        var errors = Validator.Validate(car);

        CollectionAssert.AreEquivalent(
            new[]
            {
                new ValidationError("Wheels", "Must be positive"),
                new ValidationError("Engine.Power", "Must be positive")
            },
            errors);
    }

    [TestMethod]
    public void Validate_TwoLevelsDeep_ShouldBuildFullPath()
    {
        var garage = new Garage { Car = new Car { Wheels = 0, Engine = new Engine { Power = 0 } } };

        var errors = Validator.Validate(garage);

        CollectionAssert.AreEquivalent(
            new[]
            {
                new ValidationError("Car.Wheels", "Must be positive"),
                new ValidationError("Car.Engine.Power", "Must be positive")
            },
            errors);
    }
}
#endif
