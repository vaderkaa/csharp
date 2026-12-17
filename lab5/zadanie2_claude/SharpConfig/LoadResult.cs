namespace SharpConfig;

public class LoadResult<T> where T : SharpConfigBase
{
    private LoadResult(T? config, IReadOnlyList<string> errors)
    {
        Config = config;
        Errors = errors;
    }

    public T? Config { get; }
    public IReadOnlyList<string> Errors { get; }
    public bool IsSuccess => Errors.Count == 0;

    public static LoadResult<T> Success(T config) => new(config, []);
    public static LoadResult<T> Failure(IReadOnlyList<string> errors) => new(null, errors);
}
