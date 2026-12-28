namespace BuildingBlocks.Exceptions;

public sealed class ConflictException(string message) : Exception(message)
{
}
