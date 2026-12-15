using FleetClaims.Api.Contracts;
using FleetClaims.Api.Domain;
using FleetClaims.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FleetClaims.Api.Controllers;

[ApiController]
[Route("api/claims")]
public class ClaimsController(IClaimService claims) : ControllerBase
{
    /// <summary>Lists claims newest first, optionally filtered by status.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<ClaimSummaryDto>> List([FromQuery] ClaimStatus? status, CancellationToken ct) =>
        await claims.ListAsync(status, ct);

    [HttpGet("{id:int}")]
    public async Task<ClaimDetailDto> Get(int id, CancellationToken ct) =>
        await claims.GetAsync(id, ct);

    /// <summary>Accident intake: creates a claim in the Reported status.</summary>
    [HttpPost]
    public async Task<CreatedAtActionResult> Create(CreateClaimRequest request, CancellationToken ct)
    {
        var claim = await claims.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = claim.Id }, claim);
    }

    /// <summary>Assigns a repair vendor and moves the claim from Reported to Assigned.</summary>
    [HttpPost("{id:int}/assign-vendor")]
    public async Task<ClaimDetailDto> AssignVendor(int id, AssignVendorRequest request, CancellationToken ct) =>
        await claims.AssignVendorAsync(id, request, ct);

    /// <summary>Advances the claim along the workflow (In Repair, Subrogation, Closed).</summary>
    [HttpPost("{id:int}/status")]
    public async Task<ClaimDetailDto> ChangeStatus(int id, ChangeStatusRequest request, CancellationToken ct) =>
        await claims.ChangeStatusAsync(id, request, ct);
}
