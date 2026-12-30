using BuildingBlocks.Contracts;
using BuildingBlocks.Observability;
using Microsoft.AspNetCore.Mvc;
using Rag.Application;

namespace Rag.Api;

public sealed record IndexRequest(IReadOnlyList<IndexChunk> Chunks);
public sealed record AskRequest(string UserId, string Question, Guid? ConversationId = null, int? TopK = null, IReadOnlyList<ChatTurn>? History = null);

[ApiController]
[Route("internal")]
public sealed class InternalRagController(IRagService rag) : ControllerBase
{
    [HttpPost("index")]
    public async Task<IActionResult> Index(IndexRequest request, CancellationToken cancellationToken)
    {
        await rag.IndexAsync(request.Chunks, cancellationToken);
        return Ok(new { indexed = request.Chunks.Count });
    }

    [HttpDelete("index/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] string userId, CancellationToken cancellationToken)
    {
        await rag.DeleteDocumentAsync(id, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("ask")]
    public Task Ask(AskRequest request, CancellationToken cancellationToken) =>
        HttpContext.WriteJsonLinesAsync(
            rag.AskAsync(
                new RagAskCommand(request.UserId, request.Question, request.ConversationId, request.TopK, request.History),
                cancellationToken),
            AnswerEvent.Error("The answer could not be completed."),
            cancellationToken);
}
