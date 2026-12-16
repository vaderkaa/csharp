namespace MiniDI.Lib;

// TODO: Stage 1
public class ServiceAttribute : Attribute
{
    public Type ServiceType => throw new NotImplementedException();

    // Named parameter, used as: [Service(typeof(ILogger), Singleton = true)]
    public bool Singleton { get; set; }

    public ServiceAttribute(Type serviceType)
    {
    }
}
