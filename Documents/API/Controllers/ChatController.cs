using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BuildingBlocks.Contracts;
using BuildingBlocks.Observability;
using Documents.Application;
using Documents.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Documents.Api;

public sealed record AskRequest(string Question, Guid? ConversationId = null, int? TopK = null);

[ApiController]
[Authorize]
[Route("api/chat")]
public sealed class ChatController(IChatService chat) : ControllerBase
{
    private string UserId => User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? throw new InvalidOperationException("The authenticated user id is missing.");

    [HttpPost("ask")]
    public Task Ask(AskRequest request, CancellationToken cancellationToken) =>
        HttpContext.WriteJsonLinesAsync(
            chat.AskAsync(
                new AskCommand(UserId, request.Question, request.ConversationId, request.TopK),
                cancellationToken),
            AnswerEvent.Error("The answer could not be completed. Please try again."),
            cancellationToken);

    [HttpGet("conversations")]
    public async Task<IActionResult> ListConversations(CancellationToken cancellationToken) =>
        Ok(await chat.ListConversationsAsync(UserId, cancellationToken));

    [HttpGet("conversations/search")]
    public async Task<IActionResult> Search([FromQuery] string? query, CancellationToken cancellationToken) =>
        Ok(await chat.SearchAsync(UserId, query, cancellationToken));

    [HttpGet("conversations/{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(Guid id, CancellationToken cancellationToken) =>
        Ok(await chat.GetMessagesAsync(id, UserId, cancellationToken));
}
