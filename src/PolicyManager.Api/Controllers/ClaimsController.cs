using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyManager.Api.Dtos;
using PolicyManager.Api.Services;

namespace PolicyManager.Api.Controllers;

[ApiController]
[Route("api/claims")]
[Authorize]
public class ClaimsController(IClaimService claims) : ControllerBase
{
    [HttpPost("{id:int}/approve")]
    public async Task<ActionResult<ClaimDto>> Approve(int id, CancellationToken ct)
    {
        return Ok(await claims.ApproveAsync(id, ct));
    }

    [HttpPost("{id:int}/reject")]
    public async Task<ActionResult<ClaimDto>> Reject(int id, RejectClaimRequest request, CancellationToken ct)
    {
        return Ok(await claims.RejectAsync(id, request.Note, ct));
    }
}
