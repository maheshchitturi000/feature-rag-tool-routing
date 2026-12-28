using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Documents.Application;
using Documents.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Documents.Api;

[ApiController]
[Authorize]
[Route("api/documents")]
public sealed class DocumentsController(IDocumentService documents) : ControllerBase
{
    private string UserId => User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? throw new InvalidOperationException("The authenticated user id is missing.");

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(21 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
            return BadRequest(new { message = "Upload a PDF in field 'file'." });

        await using var stream = file.OpenReadStream();
        var result = await documents.UploadAsync(UserId, file.FileName, stream, file.Length, cancellationToken);
        return Accepted($"/api/documents/{result.DocumentId}", result);
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var items = await documents.ListAsync(UserId, cancellationToken);
        return Ok(items.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var document = await documents.GetAsync(id, UserId, cancellationToken);
        return document is null ? NotFound() : Ok(ToResponse(document));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await documents.DeleteAsync(id, UserId, cancellationToken) ? NoContent() : NotFound();

    private static object ToResponse(Document document) => new
    {
        documentId = document.DocumentId,
        documentName = document.DocumentName,
        processingStatus = document.ProcessingStatus,
        errorMessage = document.ErrorMessage,
        uploadedDate = document.UploadedDate
    };
}
