using FleetClaims.Api.Contracts;
using FleetClaims.Api.Data;
using FleetClaims.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetClaims.Api.Controllers;

/// <summary>Read-only reference data that feeds the dropdowns in the UI.</summary>
[ApiController]
[Route("api")]
public class LookupsController(FleetDbContext db) : ControllerBase
{
    [HttpGet("vehicles")]
    public async Task<IReadOnlyList<VehicleDto>> Vehicles(CancellationToken ct) =>
        (await db.Vehicles.AsNoTracking().OrderBy(v => v.UnitNumber).ToListAsync(ct))
            .Select(v => v.ToDto()).ToList();

    [HttpGet("drivers")]
    public async Task<IReadOnlyList<DriverDto>> Drivers(CancellationToken ct) =>
        (await db.Drivers.AsNoTracking().OrderBy(d => d.FullName).ToListAsync(ct))
            .Select(d => d.ToDto()).ToList();

    [HttpGet("vendors")]
    public async Task<IReadOnlyList<VendorDto>> Vendors(CancellationToken ct) =>
        (await db.RepairVendors.AsNoTracking().OrderBy(v => v.Name).ToListAsync(ct))
            .Select(v => v.ToDto()).ToList();
}
