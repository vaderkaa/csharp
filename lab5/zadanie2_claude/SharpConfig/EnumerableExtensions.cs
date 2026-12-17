namespace SharpConfig;

public static class EnumerableExtensions
{
    public static IEnumerable<T> FindDuplicates<T>(this IEnumerable<T> source) =>
        source.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key);
}
