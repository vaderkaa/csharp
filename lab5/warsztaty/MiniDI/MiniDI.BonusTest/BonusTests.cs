//#define BONUS
using MiniDI.Lib;

namespace MiniDI.BonusTest;

#if BONUS
public class ChickenService
{
    public ChickenService(EggService egg) { }
}

public class EggService
{
    public EggService(ChickenService chicken) { }
}

public class Narcissus
{
    public Narcissus(Narcissus self) { }
}

[TestClass]
public class BonusTests
{
    [TestMethod]
    public void Resolve_CircularDependency_ShouldThrowInvalidOperationException()
    {
        var container = new Container();
        container.Register(typeof(ChickenService), typeof(ChickenService));
        container.Register(typeof(EggService), typeof(EggService));

        Assert.Throws<InvalidOperationException>(() => container.Resolve<ChickenService>());
    }

    [TestMethod]
    public void Resolve_SelfDependency_ShouldThrowInvalidOperationException()
    {
        var container = new Container();
        container.Register(typeof(Narcissus), typeof(Narcissus));

        Assert.Throws<InvalidOperationException>(() => container.Resolve<Narcissus>());
    }
}
#endif
