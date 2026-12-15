using FleetClaims.Api.Contracts;
using FleetClaims.Api.Domain;

namespace FleetClaims.Api.Services;

internal static class ClaimMapper
{
    public static VehicleDto ToDto(this Vehicle v) => new(v.Id, v.UnitNumber, v.Description, v.Vin, v.LicensePlate);

    public static DriverDto ToDto(this Driver d) => new(d.Id, d.FullName, d.Email, d.Phone);

    public static VendorDto ToDto(this RepairVendor v) => new(v.Id, v.Name, v.City, v.Phone, v.Specialty);

    public static ClaimSummaryDto ToSummary(this Claim c) => new(
        c.Id, c.ClaimNumber, c.Status, c.IncidentDate, c.ReportedAt, c.Location, c.EstimatedCost, c.AtFault,
        c.Vehicle.ToDto(), c.Driver.ToDto(), c.RepairVendor?.ToDto());

    public static ClaimDetailDto ToDetail(this Claim c) => new(
        c.Id, c.ClaimNumber, c.Status, c.IncidentDate, c.ReportedAt, c.Location, c.Description,
        c.PoliceReportNumber, c.EstimatedCost, c.AtFault,
        c.Vehicle.ToDto(), c.Driver.ToDto(), c.RepairVendor?.ToDto(),
        c.Timeline.OrderBy(t => t.OccurredAt).ThenBy(t => t.Id)
            .Select(t => new TimelineEntryDto(t.Status, t.OccurredAt, t.Note)).ToList(),
        c.NextStatuses());
}
