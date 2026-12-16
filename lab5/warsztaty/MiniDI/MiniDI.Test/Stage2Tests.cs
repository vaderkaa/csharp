//#define STAGE2
using MiniDI.Lib;

namespace MiniDI.Test;

#if STAGE2
public interface IClock
{
    DateTime Now { get; }
}

public class FixedClock : IClock
{
    public DateTime Now => new(2025, 1, 1);
}

public interface IGreeter
{
    IClock Clock { get; }
    string Greet(string name);
}

public class Greeter(IClock clock) : IGreeter
{
    public IClock Clock => clock;
    public string Greet(string name) => $"Hello {name}, it is {clock.Now.Year}";
}

public class WelcomePage(IGreeter greeter, IClock clock)
{
    public IGreeter Greeter => greeter;
    public IClock Clock => clock;
    public string Render() => greeter.Greet("Ann");
}

[TestClass]
public class Stage2Tests
{
    private static Container CreateContainer()
    {
        var container = new Container();
        container.Register(typeof(IClock), typeof(FixedClock));
        container.Register(typeof(IGreeter), typeof(Greeter));
        container.Register(typeof(WelcomePage), typeof(WelcomePage));
        return container;
    }

    [TestMethod]
    public void Resolve_ServiceWithoutDependencies_ShouldCreateImplementation()
    {
        object clock = CreateContainer().Resolve(typeof(IClock));

        Assert.IsInstanceOfType<FixedClock>(clock);
    }

    [TestMethod]
    public void ResolveGeneric_ShouldWork()
    {
        IClock clock = CreateContainer().Resolve<IClock>();

        Assert.IsInstanceOfType<FixedClock>(clock);
    }

    [TestMethod]
    public void Resolve_ShouldInjectConstructorDependencies()
    {
        IGreeter greeter = CreateContainer().Resolve<IGreeter>();

        Assert.IsInstanceOfType<Greeter>(greeter);
        Assert.IsInstanceOfType<FixedClock>(greeter.Clock);
        Assert.AreEqual("Hello Ann, it is 2025", greeter.Greet("Ann"));
    }

    [TestMethod]
    public void Resolve_ShouldResolveDependenciesRecursively()
    {
        WelcomePage page = CreateContainer().Resolve<WelcomePage>();

        Assert.IsNotNull(page.Greeter);
        Assert.IsNotNull(page.Clock);
        Assert.IsNotNull(page.Greeter.Clock);
        Assert.AreEqual("Hello Ann, it is 2025", page.Render());
    }

    [TestMethod]
    public void Resolve_NonSingleton_ShouldReturnNewInstanceEveryTime()
    {
        var container = CreateContainer();

        Assert.AreNotSame(container.Resolve<IClock>(), container.Resolve<IClock>());
    }

    [TestMethod]
    public void Resolve_NotRegistered_ShouldThrow()
    {
        Assert.Throws<InvalidOperationException>(() => CreateContainer().Resolve<IDisposable>());
    }

    [TestMethod]
    public void Resolve_MissingDependency_ShouldThrow()
    {
        var container = new Container();
        container.Register(typeof(IGreeter), typeof(Greeter));

        Assert.Throws<InvalidOperationException>(() => container.Resolve<IGreeter>());
    }
}
#endif
