namespace eMovies.Shared.Exceptions;

public sealed class ConflictException(string message)
    : AppException(message, "Conflict", StatusCodes.Status409Conflict);
