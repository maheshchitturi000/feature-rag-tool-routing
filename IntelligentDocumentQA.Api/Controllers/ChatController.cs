using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using IntelligentDocumentQA.Services.Abstractions;
using IntelligentDocumentQA.Services.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IntelligentDocumentQA.Api.Controllers;

public sealed record AskRequest(string Question, Guid? ConversationId = null, int? TopK = null);

[ApiController]
[Authorize]
[Route("api/chat")]
public sealed class ChatController(IChatService chat) : ControllerBase
{
    private string UserId => User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new InvalidOperationException("The authenticated user id is missing.");

    [HttpPost("ask")]
    public async Task<IActionResult> Ask(AskRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await chat.AskAsync(new AskCommand(UserId, request.Question, request.ConversationId, request.TopK), cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (HttpRequestException) { return Problem("The RAG service is unavailable.", statusCode: 503); }
    }

    [HttpGet("conversations")]
    public async Task<IActionResult> ListConversations(CancellationToken cancellationToken) => Ok(await chat.ListConversationsAsync(UserId, cancellationToken));

    [HttpGet("conversations/{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(Guid id, CancellationToken cancellationToken) => Ok(await chat.GetMessagesAsync(id, UserId, cancellationToken));
}
