using MiniDI.Lib;

namespace MiniDI.Lib.Shop;

public interface IOrderRepository
{
    void Save(string item);
    int Count { get; }
}

[Service(typeof(IOrderRepository), Singleton = true)]
public class InMemoryOrderRepository(ILogger logger) : IOrderRepository
{
    private readonly List<string> _orders = new();

    public int Count => _orders.Count;

    public void Save(string item)
    {
        _orders.Add(item);
        logger.Log($"Order '{item}' saved");
    }
}

[Service(typeof(OrderService))]
public class OrderService(IOrderRepository repository, IEmailSender emailSender, ILogger logger)
{
    public ILogger Logger => logger;

    public void PlaceOrder(string item, string customerEmail)
    {
        repository.Save(item);
        emailSender.Send(customerEmail, $"Your order '{item}' is confirmed");
        logger.Log($"Orders in total: {repository.Count}");
    }
}
