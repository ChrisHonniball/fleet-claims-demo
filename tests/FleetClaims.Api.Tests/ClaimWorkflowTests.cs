using FleetClaims.Api.Domain;

namespace FleetClaims.Api.Tests;

public class ClaimWorkflowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static Claim NewClaim(bool atFault) =>
        Claim.Report(1, 1, Now.AddHours(-2), "I-90 EB", "Rear-ended at a light.", 1500m, atFault, null, Now);

    private static RepairVendor Vendor() =>
        new() { Id = 7, Name = "Lakeshore Collision", City = "Cleveland", Phone = "216-555-0301", Specialty = "Collision" };

    [Theory]
    [InlineData(ClaimStatus.Reported, false, new[] { ClaimStatus.Assigned })]
    [InlineData(ClaimStatus.Assigned, false, new[] { ClaimStatus.InRepair })]
    [InlineData(ClaimStatus.InRepair, false, new[] { ClaimStatus.Subrogation, ClaimStatus.Closed })]
    [InlineData(ClaimStatus.InRepair, true, new[] { ClaimStatus.Closed })]
    [InlineData(ClaimStatus.Subrogation, false, new[] { ClaimStatus.Closed })]
    [InlineData(ClaimStatus.Closed, false, new ClaimStatus[0])]
    public void NextStatuses_follow_the_lifecycle(ClaimStatus current, bool atFault, ClaimStatus[] expected) =>
        Assert.Equal(expected, ClaimWorkflow.NextStatuses(current, atFault));

    [Fact]
    public void New_claim_starts_reported_with_one_timeline_entry()
    {
        var claim = NewClaim(atFault: false);

        Assert.Equal(ClaimStatus.Reported, claim.Status);
        var entry = Assert.Single(claim.Timeline);
        Assert.Equal(ClaimStatus.Reported, entry.Status);
        Assert.Equal(Now, entry.OccurredAt);
    }

    [Fact]
    public void Assigning_a_vendor_moves_to_assigned_and_records_it()
    {
        var claim = NewClaim(atFault: false);

        claim.AssignVendor(Vendor(), Now.AddHours(1));

        Assert.Equal(ClaimStatus.Assigned, claim.Status);
        Assert.Equal(7, claim.RepairVendorId);
        Assert.Equal(2, claim.Timeline.Count);
        Assert.Contains("Lakeshore Collision", claim.Timeline[1].Note);
    }

    [Fact]
    public void Cannot_assign_a_vendor_twice()
    {
        var claim = NewClaim(atFault: false);
        claim.AssignVendor(Vendor(), Now);

        Assert.Throws<ConflictException>(() => claim.AssignVendor(Vendor(), Now));
    }

    [Fact]
    public void Cannot_skip_straight_to_repair_or_closed()
    {
        var claim = NewClaim(atFault: false);

        Assert.Throws<ConflictException>(() => claim.MoveTo(ClaimStatus.InRepair, Now));
        Assert.Throws<ConflictException>(() => claim.MoveTo(ClaimStatus.Closed, Now));
    }

    [Fact]
    public void Assigned_status_is_only_reachable_through_vendor_assignment()
    {
        var claim = NewClaim(atFault: false);

        Assert.Throws<ConflictException>(() => claim.MoveTo(ClaimStatus.Assigned, Now));
    }

    [Fact]
    public void At_fault_claims_cannot_go_to_subrogation()
    {
        var claim = NewClaim(atFault: true);
        claim.AssignVendor(Vendor(), Now);
        claim.MoveTo(ClaimStatus.InRepair, Now);

        Assert.Throws<ConflictException>(() => claim.MoveTo(ClaimStatus.Subrogation, Now));
    }

    [Fact]
    public void Not_at_fault_claim_runs_the_full_lifecycle()
    {
        var claim = NewClaim(atFault: false);

        claim.AssignVendor(Vendor(), Now.AddDays(1));
        claim.MoveTo(ClaimStatus.InRepair, Now.AddDays(2));
        claim.MoveTo(ClaimStatus.Subrogation, Now.AddDays(9), "Demand letter sent.");
        claim.MoveTo(ClaimStatus.Closed, Now.AddDays(20));

        Assert.Equal(ClaimStatus.Closed, claim.Status);
        Assert.Empty(claim.NextStatuses());
        Assert.Equal(
            [ClaimStatus.Reported, ClaimStatus.Assigned, ClaimStatus.InRepair, ClaimStatus.Subrogation, ClaimStatus.Closed],
            claim.Timeline.Select(t => t.Status));
        Assert.Equal("Demand letter sent.", claim.Timeline[3].Note);
    }

    [Fact]
    public void Closed_claims_cannot_be_changed()
    {
        var claim = NewClaim(atFault: true);
        claim.AssignVendor(Vendor(), Now);
        claim.MoveTo(ClaimStatus.InRepair, Now);
        claim.MoveTo(ClaimStatus.Closed, Now);

        Assert.Throws<ConflictException>(() => claim.MoveTo(ClaimStatus.InRepair, Now));
    }
}
