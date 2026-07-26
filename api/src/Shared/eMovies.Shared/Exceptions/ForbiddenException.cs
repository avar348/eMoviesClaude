namespace eMovies.Shared.Exceptions;

public sealed class ForbiddenException(string message)
    : AppException(message, "Forbidden", StatusCodes.Status403Forbidden);
