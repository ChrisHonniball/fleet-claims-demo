using System.ComponentModel.DataAnnotations;
using FleetClaims.Api.Domain;

namespace FleetClaims.Api.Contracts;

public sealed record CreateClaimRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int VehicleId { get; init; }

    [Range(1, int.MaxValue)]
    public int DriverId { get; init; }

    public DateTimeOffset IncidentDate { get; init; }

    [Required, StringLength(200)]
    public string Location { get; init; } = "";

    [Required, StringLength(2000, MinimumLength = 10)]
    public string Description { get; init; } = "";

    [Range(0, 1_000_000)]
    public decimal EstimatedCost { get; init; }

    public bool AtFault { get; init; }

    [StringLength(40)]
    public string? PoliceReportNumber { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IncidentDate > DateTimeOffset.UtcNow.AddMinutes(5))
        {
            yield return new ValidationResult(
                "The incident date cannot be in the future.", [nameof(IncidentDate)]);
        }
    }
}

public sealed record AssignVendorRequest
{
    [Range(1, int.MaxValue)]
    public int VendorId { get; init; }
}

public sealed record ChangeStatusRequest
{
    public ClaimStatus Status { get; init; }

    [StringLength(500)]
    public string? Note { get; init; }
}
