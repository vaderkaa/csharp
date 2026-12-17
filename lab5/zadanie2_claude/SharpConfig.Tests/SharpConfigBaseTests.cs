using SharpConfig.Exceptions;
using Xunit;

namespace SharpConfig.Tests;

public class SharpConfigBaseTests
{
    private class Valid : SharpConfigBase
    {
        [Setting("a")] public string A { get; set; } = "";
        [Setting("b")] public Guid B { get; set; }
        [Setting("c")] public bool C { get; set; }
        [Rule(1, "x")] public bool Check() => true;
    }

    private class WrongSettingType : SharpConfigBase
    {
        [Setting("a")] public object A { get; set; } = new();
    }

    private class DuplicateKeys : SharpConfigBase
    {
        [Setting("a")] public int A { get; set; }
        [Setting("a")] public int B { get; set; }
    }

    private class WrongReturnType : SharpConfigBase
    {
        [Rule(1, "x")] public int Check() => 0;
    }

    private class RuleWithParameter : SharpConfigBase
    {
        [Rule(1, "x")] public bool Check(int x) => x > 0;
    }

    private class DuplicateOrder : SharpConfigBase
    {
        [Rule(1, "x")] public bool First() => true;
        [Rule(1, "y")] public bool Second() => true;
    }

    [Fact]
    public void ValidModelDoesNotThrow() => new Valid().ValidateModel();

    [Fact]
    public void WrongSettingTypeThrows() =>
        Assert.Throws<InvalidTypeException>(() => new WrongSettingType().ValidateSettings());

    [Fact]
    public void DuplicateKeysThrow() =>
        Assert.Throws<DuplicateValuesException<string>>(() => new DuplicateKeys().ValidateSettings());

    [Fact]
    public void WrongReturnTypeThrows() =>
        Assert.Throws<InvalidTypeException>(() => new WrongReturnType().ValidateRules());

    [Fact]
    public void RuleWithParameterThrows() =>
        Assert.Throws<InvalidTypeException>(() => new RuleWithParameter().ValidateRules());

    [Fact]
    public void DuplicateOrderThrows() =>
        Assert.Throws<DuplicateValuesException<int>>(() => new DuplicateOrder().ValidateRules());
}
