using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyManager.Api.Dtos;
using PolicyManager.Api.Services;

namespace PolicyManager.Api.Controllers;

[ApiController]
[Route("api/policies")]
[Authorize]
public class PoliciesController(IPolicyService policies, IClaimService claims) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PolicyDto>>> Search([FromQuery] PolicySearchQuery query, CancellationToken ct)
    {
        return Ok(await policies.SearchAsync(query, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PolicyDto>> Get(int id, CancellationToken ct)
    {
        return Ok(await policies.GetByIdAsync(id, ct));
    }

    [HttpPost]
    public async Task<ActionResult<PolicyDto>> Create(CreatePolicyRequest request, CancellationToken ct)
    {
        var policy = await policies.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = policy.Id }, policy);
    }

    [HttpPost("{id:int}/activate")]
    public async Task<ActionResult<PolicyDto>> Activate(int id, CancellationToken ct)
    {
        return Ok(await policies.ActivateAsync(id, ct));
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<PolicyDto>> Cancel(int id, CancelPolicyRequest request, CancellationToken ct)
    {
        return Ok(await policies.CancelAsync(id, request.Reason, ct));
    }

    [HttpGet("{id:int}/claims")]
    public async Task<ActionResult<IReadOnlyList<ClaimDto>>> GetClaims(int id, CancellationToken ct)
    {
        return Ok(await claims.ListByPolicyAsync(id, ct));
    }

    [HttpPost("{id:int}/claims")]
    public async Task<ActionResult<ClaimDto>> CreateClaim(int id, CreateClaimRequest request, CancellationToken ct)
    {
        var claim = await claims.CreateAsync(id, request, ct);
        return CreatedAtAction(nameof(GetClaims), new { id }, claim);
    }
}
