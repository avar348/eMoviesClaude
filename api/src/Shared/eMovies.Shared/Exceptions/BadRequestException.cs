namespace eMovies.Shared.Exceptions;

public sealed class BadRequestException(string message)
    : AppException(message, "Invalid request", StatusCodes.Status400BadRequest);
