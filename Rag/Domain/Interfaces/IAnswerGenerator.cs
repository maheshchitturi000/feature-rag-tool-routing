using BuildingBlocks.Contracts;

namespace Rag.Domain;

public interface IAnswerGenerator
{
    /// <summary>Yields the answer in pieces without model reasoning, or nothing if the model did not finish reasoning.</summary>
    IAsyncEnumerable<string> GenerateAsync(string instructions, IReadOnlyList<ChatTurn> history, string prompt, CancellationToken cancellationToken);
}
