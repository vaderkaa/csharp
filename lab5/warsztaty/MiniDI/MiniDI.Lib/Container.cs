using System.Reflection;

namespace MiniDI.Lib;

public class Container
{
    private readonly Dictionary<Type, Registration> _registrations = new();
    private readonly Dictionary<Type, object> _singletons = new();

    public IReadOnlyCollection<Type> Services => _registrations.Keys;

    public void Register(Type service, Type implementation, bool singleton = false)
    {
        _registrations[service] = new Registration(implementation, singleton);
    }

    public Registration? GetRegistration(Type service) =>
        _registrations.GetValueOrDefault(service);

    public T Resolve<T>() => (T)Resolve(typeof(T));

    // TODO: Stage 1
    public void RegisterAll(Assembly assembly)
    {
        throw new NotImplementedException();
    }

    // TODO: Stage 2 - create the implementation, resolving constructor parameters recursively
    // TODO: Stage 3 - return the same instance for singletons
    public object Resolve(Type service)
    {
        throw new NotImplementedException();
    }
}
