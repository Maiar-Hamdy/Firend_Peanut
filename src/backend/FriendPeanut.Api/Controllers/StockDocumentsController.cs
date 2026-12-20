using FriendPeanut.Application.Authorization;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// INV-CTRL: Stock Documents API Controller
/// Exposes the stock document lifecycle: Draft → Submit → Approve → Post → Reverse
/// 
/// Uses existing IAtomicPostingKernel (no duplication)
/// </summary>
[ApiController]
[Route("api/v1/stock/documents")]
[Authorize(Policy = PermissionCatalog.StockPost)]
public class StockDocumentsController : ControllerBase
{
    private readonly IAtomicPostingKernel _postingKernel;
    
    public StockDocumentsController(IAtomicPostingKernel postingKernel)
    {
        _postingKernel = postingKernel;
    }
    
    /// <summary>
    /// POST /api/v1/stock/documents/{id}/post
    /// Posts an approved stock document atomically
    /// </summary>
    [HttpPost("{id}/post")]
    public async Task<IActionResult> PostDocument(Guid id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        
        try
        {
            await _postingKernel.PostDocumentAsync(id, userId, ct);
            return Ok(new { DocumentId = id, Status = "Posted" });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { Error = ex.Message });
        }
    }
    
    /// <summary>
    /// POST /api/v1/stock/documents/{id}/reverse
    /// Reverses a posted stock document (creates linked reversal entries)
    /// RED LINE: Original ledger entries are NEVER modified
    /// </summary>
    [HttpPost("{id}/reverse")]
    public async Task<IActionResult> ReverseDocument(Guid id, [FromBody] ReverseDocumentRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request?.Reason))
        {
            return BadRequest(new { Error = "Reversal reason is required" });
        }
        
        var userId = GetCurrentUserId();
        
        try
        {
            await _postingKernel.ReverseDocumentAsync(id, userId, request.Reason, ct);
            return Ok(new { DocumentId = id, Status = "Reversed" });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { Error = ex.Message });
        }
    }
    
    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst("sub")?.Value 
                       ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("User ID not found in token");
        }
        
        return userId;
    }
}

public record ReverseDocumentRequest(string Reason);