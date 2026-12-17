namespace SharpConfig.Exceptions;

public class DuplicateValuesException<T>(IEnumerable<T> values)
    : SharpConfigException($"Duplicate values: {string.Join(", ", values)}.")
{
    public IReadOnlyList<T> Values { get; } = values.ToList();
}
