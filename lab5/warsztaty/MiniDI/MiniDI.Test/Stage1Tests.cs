//#define STAGE1
using System.Reflection;
using MiniDI.Lib;
using MiniDI.Lib.Shop;

namespace MiniDI.Test;

#if STAGE1
// Declares a service it does not implement - RegisterAll must reject it.
[Service(typeof(IDisposable))]
public class NotReallyDisposable
{
}

[TestClass]
public class Stage1Tests
{
    private static readonly Assembly ShopAssembly = typeof(OrderService).Assembly;

    [TestMethod]
    public void ServiceAttribute_ShouldStoreServiceType()
    {
        var attribute = new ServiceAttribute(typeof(ILogger));

        Assert.AreEqual(typeof(ILogger), attribute.ServiceType);
    }

    [TestMethod]
    public void ServiceAttribute_SingletonShouldDefaultToFalse()
    {
        Assert.IsFalse(new ServiceAttribute(typeof(ILogger)).Singleton);
        Assert.IsTrue(new ServiceAttribute(typeof(ILogger)) { Singleton = true }.Singleton);
    }

    [TestMethod]
    public void ServiceAttribute_ShouldTargetClassesOnly()
    {
        var usage = typeof(ServiceAttribute).GetCustomAttribute<AttributeUsageAttribute>();

        Assert.IsNotNull(usage);
        Assert.AreEqual(AttributeTargets.Class, usage.ValidOn);
    }

    [TestMethod]
    public void RegisterAll_ShouldRegisterAllMarkedClasses()
    {
        var container = new Container();

        container.RegisterAll(ShopAssembly);

        CollectionAssert.AreEquivalent(
            new[] { typeof(ILogger), typeof(IOrderRepository), typeof(IEmailSender), typeof(OrderService) },
            container.Services.ToArray());
    }

    [TestMethod]
    public void RegisterAll_ShouldMapServiceToImplementation()
    {
        var container = new Container();

        container.RegisterAll(ShopAssembly);

        Assert.AreEqual(typeof(FakeEmailSender), container.GetRegistration(typeof(IEmailSender))?.Implementation);
        Assert.AreEqual(typeof(OrderService), container.GetRegistration(typeof(OrderService))?.Implementation);
    }

    [TestMethod]
    public void RegisterAll_ShouldReadSingletonFlag()
    {
        var container = new Container();

        container.RegisterAll(ShopAssembly);

        Assert.AreEqual(new Registration(typeof(ConsoleLogger), true), container.GetRegistration(typeof(ILogger)));
        Assert.AreEqual(new Registration(typeof(FakeEmailSender), false), container.GetRegistration(typeof(IEmailSender)));
    }

    [TestMethod]
    public void RegisterAll_ClassNotImplementingService_ShouldThrow()
    {
        var container = new Container();

        Assert.Throws<InvalidOperationException>(() => container.RegisterAll(typeof(Stage1Tests).Assembly));
    }
}
#endif
