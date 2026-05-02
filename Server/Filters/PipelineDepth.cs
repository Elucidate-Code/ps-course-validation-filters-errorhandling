namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// Tracks pipeline nesting depth per-request using AsyncLocal.
/// Each layer calls Enter() before await next() and Leave() after.
/// The Indent property returns whitespace matching the current depth.
/// Works correctly with short-circuiting — depth only increases for layers that actually run.
/// </summary>
public static class PipelineDepth
{
    private static readonly AsyncLocal<int> _depth = new();

    public static string Indent => new string(' ', _depth.Value * 2);

    public static void Enter() => _depth.Value++;
    public static void Leave() => _depth.Value--;
    public static void Reset() => _depth.Value = 0;
}
