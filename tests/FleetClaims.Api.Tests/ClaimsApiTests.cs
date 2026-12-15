using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FleetClaims.Api.Contracts;
using FleetClaims.Api.Domain;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FleetClaims.Api.Tests;

/// <summary>
/// End-to-end HTTP tests against the real pipeline (routing, validation, EF Core, seed data),
/// using an isolated in-memory database per test class.
/// </summary>
public sealed class ClaimsApiTests : IClassFixture<ClaimsApiTests.Factory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client;

    public ClaimsApiTests(Factory factory) => _client = factory.CreateClient();

    public sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
            builder.UseSetting("Database:InMemoryName", Guid.NewGuid().ToString());
    }

    private static CreateClaimRequest ValidRequest() => new()
    {
        VehicleId = 1,
        DriverId = 1,
        IncidentDate = DateTimeOffset.UtcNow.AddHours(-4),
        Location = "I-90 EB at E 55th St, Cleveland",
        Description = "Rear-ended while stopped in traffic.",
        EstimatedCost = 2400m,
        AtFault = false,
        PoliceReportNumber = "CLE-26-009999",
    };

    private async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    [Fact]
    public async Task Seed_data_covers_every_status()
    {
        var claims = await ReadAsync<List<ClaimSummaryDto>>(await _client.GetAsync("/api/claims"));

        Assert.True(claims.Count >= 20);
        foreach (var status in Enum.GetValues<ClaimStatus>())
        {
            Assert.Contains(claims, c => c.Status == status);
        }
    }

    [Fact]
    public async Task List_filters_by_status()
    {
        var claims = await ReadAsync<List<ClaimSummaryDto>>(await _client.GetAsync("/api/claims?status=Subrogation"));

        Assert.NotEmpty(claims);
        Assert.All(claims, c => Assert.Equal(ClaimStatus.Subrogation, c.Status));
    }

    [Fact]
    public async Task Lookups_return_reference_data()
    {
        Assert.NotEmpty(await ReadAsync<List<VehicleDto>>(await _client.GetAsync("/api/vehicles")));
        Assert.NotEmpty(await ReadAsync<List<DriverDto>>(await _client.GetAsync("/api/drivers")));
        Assert.NotEmpty(await ReadAsync<List<VendorDto>>(await _client.GetAsync("/api/vendors")));
    }

    [Fact]
    public async Task Unknown_claim_returns_404_problem_details()
    {
        var response = await _client.GetAsync("/api/claims/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Intake_creates_a_reported_claim_with_a_timeline()
    {
        var response = await _client.PostAsJsonAsync("/api/claims", ValidRequest(), Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var claim = await ReadAsync<ClaimDetailDto>(response);
        Assert.Equal(ClaimStatus.Reported, claim.Status);
        Assert.StartsWith("CLM-", claim.ClaimNumber);
        Assert.Single(claim.Timeline);
        Assert.Equal([ClaimStatus.Assigned], claim.NextStatuses);
        Assert.Equal($"/api/claims/{claim.Id}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Intake_rejects_invalid_input_with_field_errors()
    {
        var bad = ValidRequest() with { Location = "", Description = "short" };

        var response = await _client.PostAsJsonAsync("/api/claims", bad, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Location", body);
        Assert.Contains("Description", body);
    }

    [Fact]
    public async Task Intake_rejects_a_future_incident_date()
    {
        var bad = ValidRequest() with { IncidentDate = DateTimeOffset.UtcNow.AddDays(3) };

        var response = await _client.PostAsJsonAsync("/api/claims", bad, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("IncidentDate", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Intake_rejects_unknown_vehicle()
    {
        var response = await _client.PostAsJsonAsync("/api/claims", ValidRequest() with { VehicleId = 9999 }, Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Claim_moves_through_the_full_workflow()
    {
        var created = await ReadAsync<ClaimDetailDto>(
            await _client.PostAsJsonAsync("/api/claims", ValidRequest(), Json));
        var vendors = await ReadAsync<List<VendorDto>>(await _client.GetAsync("/api/vendors"));

        var assigned = await ReadAsync<ClaimDetailDto>(await _client.PostAsJsonAsync(
            $"/api/claims/{created.Id}/assign-vendor", new AssignVendorRequest { VendorId = vendors[0].Id }, Json));
        Assert.Equal(ClaimStatus.Assigned, assigned.Status);
        Assert.Equal(vendors[0].Id, assigned.Vendor?.Id);

        var current = assigned;
        foreach (var next in new[] { ClaimStatus.InRepair, ClaimStatus.Subrogation, ClaimStatus.Closed })
        {
            current = await ReadAsync<ClaimDetailDto>(await _client.PostAsJsonAsync(
                $"/api/claims/{created.Id}/status", new ChangeStatusRequest { Status = next }, Json));
            Assert.Equal(next, current.Status);
        }

        Assert.Equal(5, current.Timeline.Count);
        Assert.Empty(current.NextStatuses);
    }

    [Fact]
    public async Task Invalid_transition_returns_409()
    {
        var created = await ReadAsync<ClaimDetailDto>(
            await _client.PostAsJsonAsync("/api/claims", ValidRequest(), Json));

        var response = await _client.PostAsJsonAsync(
            $"/api/claims/{created.Id}/status", new ChangeStatusRequest { Status = ClaimStatus.Closed }, Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Assigning_an_unknown_vendor_returns_404()
    {
        var created = await ReadAsync<ClaimDetailDto>(
            await _client.PostAsJsonAsync("/api/claims", ValidRequest(), Json));

        var response = await _client.PostAsJsonAsync(
            $"/api/claims/{created.Id}/assign-vendor", new AssignVendorRequest { VendorId = 9999 }, Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_api_route_is_a_404_not_the_spa_shell()
    {
        var response = await _client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_is_healthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
