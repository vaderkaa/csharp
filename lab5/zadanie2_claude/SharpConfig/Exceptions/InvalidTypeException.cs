namespace SharpConfig.Exceptions;

public class InvalidTypeException(string memberName, Type type)
    : SharpConfigException($"Member '{memberName}' has invalid type or signature: {type.Name}.");
