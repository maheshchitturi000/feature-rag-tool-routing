using BuildingBlocks.Contracts;

namespace Rag.Domain;

public interface IAnswerGenerator
{
    IAsyncEnumerable<string> GenerateAsync(string instructions, IReadOnlyList<ChatTurn> history, string prompt, CancellationToken cancellationToken);
}
