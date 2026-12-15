namespace FleetClaims.Api.Domain;

/// <summary>
/// The allowed claim lifecycle: Reported -> Assigned -> In Repair -> (Subrogation) -> Closed.
/// Subrogation (recovering cost from another party's insurer) only applies when our driver
/// was not at fault.
/// </summary>
public static class ClaimWorkflow
{
    public static IReadOnlyList<ClaimStatus> NextStatuses(ClaimStatus current, bool atFault) => current switch
    {
        ClaimStatus.Reported => [ClaimStatus.Assigned],
        ClaimStatus.Assigned => [ClaimStatus.InRepair],
        ClaimStatus.InRepair when atFault => [ClaimStatus.Closed],
        ClaimStatus.InRepair => [ClaimStatus.Subrogation, ClaimStatus.Closed],
        ClaimStatus.Subrogation => [ClaimStatus.Closed],
        _ => [],
    };

    public static bool CanMove(ClaimStatus current, ClaimStatus next, bool atFault) =>
        NextStatuses(current, atFault).Contains(next);

    public static void EnsureCanMove(ClaimStatus current, ClaimStatus next, bool atFault)
    {
        if (!CanMove(current, next, atFault))
        {
            throw new ConflictException($"A claim in '{current}' cannot move to '{next}'.");
        }
    }
}
