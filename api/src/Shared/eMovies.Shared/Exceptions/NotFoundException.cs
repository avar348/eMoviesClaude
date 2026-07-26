namespace eMovies.Shared.Exceptions;

public sealed class NotFoundException(string message)
    : AppException(message, "Resource not found", StatusCodes.Status404NotFound)
{
    public static NotFoundException For<T>(object key) =>
        new($"{typeof(T).Name} '{key}' was not found.");
}
