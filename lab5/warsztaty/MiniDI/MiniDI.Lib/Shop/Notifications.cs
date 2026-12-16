using MiniDI.Lib;

namespace MiniDI.Lib.Shop;

public interface IEmailSender
{
    void Send(string to, string message);
}

[Service(typeof(IEmailSender))]
public class FakeEmailSender(ILogger logger) : IEmailSender
{
    public void Send(string to, string message) => logger.Log($"Email to {to}: {message}");
}

// Not marked with [Service] - must not be registered.
public class SmsSender(ILogger logger) : IEmailSender
{
    public void Send(string to, string message) => logger.Log($"SMS to {to}: {message}");
}
