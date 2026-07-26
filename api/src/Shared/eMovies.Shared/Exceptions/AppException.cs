namespace eMovies.Shared.Exceptions;

/// <summary>Base for exceptions that map to a deliberate HTTP status code rather than a 500.</summary>
public abstract class AppException(string message, string title, int statusCode) : Exception(message)
{
    public string Title { get; } = title;

    public int StatusCode { get; } = statusCode;
}
