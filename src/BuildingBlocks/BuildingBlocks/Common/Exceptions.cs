namespace BuildingBlocks.Common;

/// <summary>Base exception carrying the HTTP status code the API should return.</summary>
public abstract class AppException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
public sealed class NotFoundException(string resource)
    : AppException($"{resource} was not found.", StatusCodes.Status404NotFound);
public sealed class BadRequestException(string message)
    : AppException(message, StatusCodes.Status400BadRequest);
public sealed class ConflictException(string message)
    : AppException(message, StatusCodes.Status409Conflict);
public sealed class UnauthorizedAppException(string message = "Invalid credentials.")
    : AppException(message, StatusCodes.Status401Unauthorized);
