namespace GoogleContactsToDymoAddress;

/// <summary>A problem the user can act on: a one-line summary, plus lines of supporting detail.</summary>
public class ConversionException(string message, params IEnumerable<string> details) : Exception(message)
{
    public IReadOnlyList<string> Details { get; } = [.. details];
}
