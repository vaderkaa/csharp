//#define STAGE1
using FormValidator.Lib;

namespace FormValidator.Test;

#if STAGE1
[TestClass]
public class Stage1Tests
{
    [TestMethod]
    public void Required_Null_ShouldBeInvalid()
    {
        Assert.IsFalse(new RequiredAttribute().IsValid(null));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Required_EmptyOrWhitespaceString_ShouldBeInvalid(string value)
    {
        Assert.IsFalse(new RequiredAttribute().IsValid(value));
    }

    [TestMethod]
    public void Required_NonEmptyString_ShouldBeValid()
    {
        Assert.IsTrue(new RequiredAttribute().IsValid("Ann"));
    }

    [TestMethod]
    public void Required_NonStringObject_ShouldBeValid()
    {
        Assert.IsTrue(new RequiredAttribute().IsValid(42));
        Assert.IsTrue(new RequiredAttribute().IsValid(new object()));
    }

    [TestMethod]
    public void Required_ErrorMessage()
    {
        Assert.AreEqual("Field is required", new RequiredAttribute().ErrorMessage);
    }

    [TestMethod]
    [DataRow("", true)]
    [DataRow("abcde", true)]
    [DataRow("abcdef", false)]
    public void MaxLength_ShouldCheckStringLength(string value, bool expected)
    {
        Assert.AreEqual(expected, new MaxLengthAttribute(5).IsValid(value));
    }

    [TestMethod]
    public void MaxLength_Null_ShouldBeValid()
    {
        Assert.IsTrue(new MaxLengthAttribute(5).IsValid(null));
    }

    [TestMethod]
    public void MaxLength_ErrorMessage()
    {
        Assert.AreEqual("Length must be at most 5", new MaxLengthAttribute(5).ErrorMessage);
    }

    [TestMethod]
    [DataRow(17, false)]
    [DataRow(18, true)]
    [DataRow(50, true)]
    [DataRow(120, true)]
    [DataRow(121, false)]
    public void Range_ShouldCheckInclusiveBounds(int value, bool expected)
    {
        Assert.AreEqual(expected, new RangeAttribute(18, 120).IsValid(value));
    }

    [TestMethod]
    public void Range_NonInt_ShouldBeInvalid()
    {
        Assert.IsFalse(new RangeAttribute(0, 10).IsValid(null));
        Assert.IsFalse(new RangeAttribute(0, 10).IsValid("5"));
    }

    [TestMethod]
    public void Range_ErrorMessage()
    {
        Assert.AreEqual("Value must be between 18 and 120", new RangeAttribute(18, 120).ErrorMessage);
    }
}
#endif
