using FleetClaims.Api.Contracts;
using FleetClaims.Api.Data;
using FleetClaims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FleetClaims.Api.Services;

public interface IClaimService
{
    Task<IReadOnlyList<ClaimSummaryDto>> ListAsync(ClaimStatus? status, CancellationToken ct);
    Task<ClaimDetailDto> GetAsync(int id, CancellationToken ct);
    Task<ClaimDetailDto> CreateAsync(CreateClaimRequest request, CancellationToken ct);
    Task<ClaimDetailDto> AssignVendorAsync(int id, AssignVendorRequest request, CancellationToken ct);
    Task<ClaimDetailDto> ChangeStatusAsync(int id, ChangeStatusRequest request, CancellationToken ct);
}

public sealed class ClaimService(FleetDbContext db, TimeProvider clock) : IClaimService
{
    public async Task<IReadOnlyList<ClaimSummaryDto>> ListAsync(ClaimStatus? status, CancellationToken ct)
    {
        var query = WithRelations(db.Claims.AsNoTracking());
        if (status is { } s)
        {
            query = query.Where(c => c.Status == s);
        }

        var claims = await query.OrderByDescending(c => c.ReportedAt).ToListAsync(ct);
        return claims.Select(c => c.ToSummary()).ToList();
    }

    public async Task<ClaimDetailDto> GetAsync(int id, CancellationToken ct)
    {
        var claim = await WithRelations(db.Claims.AsNoTracking())
            .Include(c => c.Timeline)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == id, ct);

        return (claim ?? throw ClaimNotFound(id)).ToDetail();
    }

    public async Task<ClaimDetailDto> CreateAsync(CreateClaimRequest request, CancellationToken ct)
    {
        if (!await db.Vehicles.AnyAsync(v => v.Id == request.VehicleId, ct))
        {
            throw new NotFoundException($"Vehicle {request.VehicleId} does not exist.");
        }

        if (!await db.Drivers.AnyAsync(d => d.Id == request.DriverId, ct))
        {
            throw new NotFoundException($"Driver {request.DriverId} does not exist.");
        }

        var claim = Claim.Report(
            request.VehicleId,
            request.DriverId,
            request.IncidentDate,
            request.Location.Trim(),
            request.Description.Trim(),
            request.EstimatedCost,
            request.AtFault,
            string.IsNullOrWhiteSpace(request.PoliceReportNumber) ? null : request.PoliceReportNumber.Trim(),
            clock.GetUtcNow());

        db.Claims.Add(claim);
        await db.SaveChangesAsync(ct);
        return await GetAsync(claim.Id, ct);
    }

    public async Task<ClaimDetailDto> AssignVendorAsync(int id, AssignVendorRequest request, CancellationToken ct)
    {
        var claim = await LoadForUpdateAsync(id, ct);
        var vendor = await db.RepairVendors.SingleOrDefaultAsync(v => v.Id == request.VendorId, ct)
            ?? throw new NotFoundException($"Repair vendor {request.VendorId} does not exist.");

        claim.AssignVendor(vendor, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<ClaimDetailDto> ChangeStatusAsync(int id, ChangeStatusRequest request, CancellationToken ct)
    {
        var claim = await LoadForUpdateAsync(id, ct);

        claim.MoveTo(request.Status, clock.GetUtcNow(), request.Note);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private static IQueryable<Claim> WithRelations(IQueryable<Claim> query) =>
        query.Include(c => c.Vehicle).Include(c => c.Driver).Include(c => c.RepairVendor);

    private async Task<Claim> LoadForUpdateAsync(int id, CancellationToken ct) =>
        await db.Claims.Include(c => c.Timeline).SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw ClaimNotFound(id);

    private static NotFoundException ClaimNotFound(int id) => new($"Claim {id} does not exist.");
}
