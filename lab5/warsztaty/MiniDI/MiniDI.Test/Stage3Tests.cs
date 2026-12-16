//#define STAGE3
using MiniDI.Lib;

namespace MiniDI.Test;

#if STAGE3
public interface ICounter
{
    int Next();
}

public class Counter : ICounter
{
    private int _value;
    public int Next() => ++_value;
}

public class TicketMachine(ICounter counter)
{
    public ICounter Counter => counter;
    public int Print() => counter.Next();
}

public class Office(TicketMachine machine, ICounter counter)
{
    public TicketMachine Machine => machine;
    public ICounter Counter => counter;
}

[TestClass]
public class Stage3Tests
{
    [TestMethod]
    public void Resolve_Singleton_ShouldReturnSameInstance()
    {
        var container = new Container();
        container.Register(typeof(ICounter), typeof(Counter), singleton: true);

        Assert.AreSame(container.Resolve<ICounter>(), container.Resolve<ICounter>());
    }

    [TestMethod]
    public void Resolve_SingletonShouldBeSharedBetweenDependents()
    {
        var container = new Container();
        container.Register(typeof(ICounter), typeof(Counter), singleton: true);
        container.Register(typeof(TicketMachine), typeof(TicketMachine));
        container.Register(typeof(Office), typeof(Office));

        Office office = container.Resolve<Office>();

        Assert.AreSame(office.Counter, office.Machine.Counter);
    }

    [TestMethod]
    public void Resolve_TransientWithSingletonDependency()
    {
        var container = new Container();
        container.Register(typeof(ICounter), typeof(Counter), singleton: true);
        container.Register(typeof(TicketMachine), typeof(TicketMachine));

        TicketMachine first = container.Resolve<TicketMachine>();
        TicketMachine second = container.Resolve<TicketMachine>();

        Assert.AreNotSame(first, second);
        Assert.AreEqual(1, first.Print());
        Assert.AreEqual(2, second.Print());
    }

    [TestMethod]
    public void Resolve_NonSingletonDependency_ShouldNotBeShared()
    {
        var container = new Container();
        container.Register(typeof(ICounter), typeof(Counter));
        container.Register(typeof(TicketMachine), typeof(TicketMachine));
        container.Register(typeof(Office), typeof(Office));

        Office office = container.Resolve<Office>();

        // Only ICounter is a singleton - the dependents are still created anew.
        Assert.AreNotSame(office.Counter, office.Machine.Counter);
        container.Register(typeof(ICounter), typeof(Counter), singleton: true);
        Office another = container.Resolve<Office>();
        Assert.AreSame(another.Counter, another.Machine.Counter);
        Assert.AreNotSame(office.Machine, another.Machine);
    }

    [TestMethod]
    public void Resolve_SingletonsShouldNotBeSharedBetweenContainers()
    {
        var first = new Container();
        var second = new Container();
        first.Register(typeof(ICounter), typeof(Counter), singleton: true);
        second.Register(typeof(ICounter), typeof(Counter), singleton: true);

        Assert.AreSame(first.Resolve<ICounter>(), first.Resolve<ICounter>());
        Assert.AreNotSame(first.Resolve<ICounter>(), second.Resolve<ICounter>());
    }
}
#endif
