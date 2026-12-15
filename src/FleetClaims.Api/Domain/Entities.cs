namespace FleetClaims.Api.Domain;

public enum ClaimStatus
{
    Reported,
    Assigned,
    InRepair,
    Subrogation,
    Closed,
}

public class Vehicle
{
    public int Id { get; set; }
    public required string UnitNumber { get; set; }
    public required string Vin { get; set; }
    public int Year { get; set; }
    public required string Make { get; set; }
    public required string Model { get; set; }
    public required string LicensePlate { get; set; }

    public string Description => $"{Year} {Make} {Model}";
}

public class Driver
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string Phone { get; set; }
}

public class RepairVendor
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string City { get; set; }
    public required string Phone { get; set; }
    public required string Specialty { get; set; }
}

public class ClaimStatusChange
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public ClaimStatus Status { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string? Note { get; set; }
}
