using IntelligentDocumentQA.Services.Application;
using IntelligentDocumentQA.Services.Models;
using Microsoft.AspNetCore.Mvc;

namespace IntelligentDocumentQA.Rag.Controllers;

public sealed record IndexRequest(IReadOnlyList<IndexChunk> Chunks);
public sealed record AskRequest(string UserId, string Question, Guid? ConversationId = null, int? TopK = null);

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
    public async Task<IActionResult> Ask(AskRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await rag.AskAsync(new RagAskCommand(request.UserId, request.Question, request.ConversationId, request.TopK), cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
