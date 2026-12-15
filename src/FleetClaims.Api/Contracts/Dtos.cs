using FleetClaims.Api.Domain;

namespace FleetClaims.Api.Contracts;

public sealed record VehicleDto(int Id, string UnitNumber, string Description, string Vin, string LicensePlate);

public sealed record DriverDto(int Id, string FullName, string Email, string Phone);

public sealed record VendorDto(int Id, string Name, string City, string Phone, string Specialty);

public sealed record ClaimSummaryDto(
    int Id,
    string ClaimNumber,
    ClaimStatus Status,
    DateTimeOffset IncidentDate,
    DateTimeOffset ReportedAt,
    string Location,
    decimal EstimatedCost,
    bool AtFault,
    VehicleDto Vehicle,
    DriverDto Driver,
    VendorDto? Vendor);

public sealed record TimelineEntryDto(ClaimStatus Status, DateTimeOffset OccurredAt, string? Note);

public sealed record ClaimDetailDto(
    int Id,
    string ClaimNumber,
    ClaimStatus Status,
    DateTimeOffset IncidentDate,
    DateTimeOffset ReportedAt,
    string Location,
    string Description,
    string? PoliceReportNumber,
    decimal EstimatedCost,
    bool AtFault,
    VehicleDto Vehicle,
    DriverDto Driver,
    VendorDto? Vendor,
    IReadOnlyList<TimelineEntryDto> Timeline,
    IReadOnlyList<ClaimStatus> NextStatuses);
