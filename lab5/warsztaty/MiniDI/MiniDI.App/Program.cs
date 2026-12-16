//#define STAGE1
//#define STAGE2
//#define STAGE3
#if STAGE1 && STAGE2 && STAGE3
using MiniDI.Lib;
using MiniDI.Lib.Shop;

var container = new Container();
container.RegisterAll(typeof(OrderService).Assembly);

Console.WriteLine("Registered services:");
foreach (Type service in container.Services)
{
    Registration registration = container.GetRegistration(service)!;
    Console.WriteLine($"  {service.Name} -> {registration.Implementation.Name}" +
                      (registration.Singleton ? " (singleton)" : ""));
}

Console.WriteLine();
var first = container.Resolve<OrderService>();
first.PlaceOrder("keyboard", "ann@example.com");

var second = container.Resolve<OrderService>();
second.PlaceOrder("mouse", "bob@example.com");

Console.WriteLine();
Console.WriteLine($"Same OrderService: {ReferenceEquals(first, second)}");
Console.WriteLine($"Same logger:       {ReferenceEquals(first.Logger, second.Logger)}");
#else
Console.WriteLine("Enable STAGE1, STAGE2 and STAGE3 in Stage.props to run the shop.");
#endif
