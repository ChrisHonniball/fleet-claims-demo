namespace FleetClaims.Api.Domain;

/// <summary>
/// Aggregate root for an accident claim. All status changes go through the methods on this
/// type so the workflow rules live in one place and every change lands on the timeline.
/// </summary>
public class Claim
{
    private readonly List<ClaimStatusChange> _timeline = [];

    private Claim()
    {
    }

    public int Id { get; private set; }
    public int VehicleId { get; private set; }
    public Vehicle Vehicle { get; private set; } = null!;
    public int DriverId { get; private set; }
    public Driver Driver { get; private set; } = null!;
    public int? RepairVendorId { get; private set; }
    public RepairVendor? RepairVendor { get; private set; }

    public ClaimStatus Status { get; private set; }
    public DateTimeOffset IncidentDate { get; private set; }
    public DateTimeOffset ReportedAt { get; private set; }
    public string Location { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal EstimatedCost { get; private set; }
    public bool AtFault { get; private set; }
    public string? PoliceReportNumber { get; private set; }

    public IReadOnlyList<ClaimStatusChange> Timeline => _timeline;

    /// <summary>Derived from the key so numbering needs no separate sequence or lock.</summary>
    public string ClaimNumber => $"CLM-{ReportedAt.Year}-{Id:D5}";

    public static Claim Report(
        int vehicleId,
        int driverId,
        DateTimeOffset incidentDate,
        string location,
        string description,
        decimal estimatedCost,
        bool atFault,
        string? policeReportNumber,
        DateTimeOffset now)
    {
        var claim = new Claim
        {
            VehicleId = vehicleId,
            DriverId = driverId,
            IncidentDate = incidentDate,
            ReportedAt = now,
            Location = location,
            Description = description,
            EstimatedCost = estimatedCost,
            AtFault = atFault,
            PoliceReportNumber = policeReportNumber,
            Status = ClaimStatus.Reported,
        };
        claim.Record(ClaimStatus.Reported, now, "Accident reported by driver.");
        return claim;
    }

    public IReadOnlyList<ClaimStatus> NextStatuses() => ClaimWorkflow.NextStatuses(Status, AtFault);

    public void AssignVendor(RepairVendor vendor, DateTimeOffset now)
    {
        ClaimWorkflow.EnsureCanMove(Status, ClaimStatus.Assigned, AtFault);

        RepairVendor = vendor;
        RepairVendorId = vendor.Id;
        Status = ClaimStatus.Assigned;
        Record(ClaimStatus.Assigned, now, $"Assigned to {vendor.Name}.");
    }

    public void MoveTo(ClaimStatus next, DateTimeOffset now, string? note = null)
    {
        if (next == ClaimStatus.Assigned)
        {
            throw new ConflictException("Use the assign-vendor action to move a claim to Assigned.");
        }

        ClaimWorkflow.EnsureCanMove(Status, next, AtFault);

        Status = next;
        Record(next, now, string.IsNullOrWhiteSpace(note) ? DefaultNote(next) : note.Trim());
    }

    private void Record(ClaimStatus status, DateTimeOffset at, string? note) =>
        _timeline.Add(new ClaimStatusChange { Status = status, OccurredAt = at, Note = note });

    private static string DefaultNote(ClaimStatus status) => status switch
    {
        ClaimStatus.InRepair => "Vehicle is in the repair shop.",
        ClaimStatus.Subrogation => "Recovery sent to the at-fault party's insurer.",
        ClaimStatus.Closed => "Claim closed.",
        _ => status.ToString(),
    };
}
