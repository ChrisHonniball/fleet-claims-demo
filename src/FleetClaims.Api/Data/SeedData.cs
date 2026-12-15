using FleetClaims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FleetClaims.Api.Data;

/// <summary>
/// Fictional but realistic demo data: a Northeast Ohio delivery and service fleet, its drivers,
/// local repair shops, and a spread of claims across every status. Dates are relative to "now"
/// so the dashboard always looks current.
/// </summary>
public static class SeedData
{
    public static async Task ApplyAsync(FleetDbContext db, DateTimeOffset now, CancellationToken ct = default)
    {
        if (await db.Vehicles.AnyAsync(ct))
        {
            return;
        }

        var vehicles = Vehicles();
        var drivers = Drivers();
        var vendors = Vendors();
        db.Vehicles.AddRange(vehicles);
        db.Drivers.AddRange(drivers);
        db.RepairVendors.AddRange(vendors);
        await db.SaveChangesAsync(ct);

        // Oldest first, so claim numbers increase with time like they would in production.
        foreach (var seed in Claims().OrderByDescending(c => c.DaysAgo))
        {
            db.Claims.Add(Build(seed, vehicles, drivers, vendors, now));
        }

        await db.SaveChangesAsync(ct);
    }

    private sealed record ClaimSeed(
        int DaysAgo, int Vehicle, int Driver, string Location, string Description,
        decimal Cost, bool AtFault, string? Police, ClaimStatus Final, int Vendor = 0);

    private static Claim Build(
        ClaimSeed s, List<Vehicle> vehicles, List<Driver> drivers, List<RepairVendor> vendors, DateTimeOffset now)
    {
        var incident = now.AddDays(-s.DaysAgo).AddHours(-3);
        var reported = now.AddDays(-s.DaysAgo);
        DateTimeOffset At(double days) => reported.AddDays(days) > now ? now : reported.AddDays(days);

        var claim = Claim.Report(
            vehicles[s.Vehicle].Id, drivers[s.Driver].Id, incident, s.Location, s.Description,
            s.Cost, s.AtFault, s.Police, reported);

        if (s.Final >= ClaimStatus.Assigned)
        {
            claim.AssignVendor(vendors[s.Vendor], At(1));
        }

        if (s.Final >= ClaimStatus.InRepair)
        {
            claim.MoveTo(ClaimStatus.InRepair, At(3), "Estimate approved. Repairs started.");
        }

        if (s.Final == ClaimStatus.Subrogation || (s.Final == ClaimStatus.Closed && !s.AtFault))
        {
            claim.MoveTo(ClaimStatus.Subrogation, At(9), "Demand sent to the other driver's insurer.");
        }

        if (s.Final == ClaimStatus.Closed)
        {
            claim.MoveTo(ClaimStatus.Closed, At(16), s.AtFault ? "Repairs complete. Vehicle back in service." : "Recovery received. Claim closed.");
        }

        return claim;
    }

    private static List<Vehicle> Vehicles()
    {
        static Vehicle V(string unit, string vinPrefix, int seq, int year, string make, string model, string plate) =>
            new()
            {
                UnitNumber = unit, Vin = $"{vinPrefix}{seq:D5}", Year = year,
                Make = make, Model = model, LicensePlate = plate,
            };

        return
        [
            V("FR-101", "1FTBR1C80PKA", 10231, 2023, "Ford", "Transit 250 Cargo Van", "JNP4412"),
            V("FR-102", "1FTBR1C80PKA", 10232, 2023, "Ford", "Transit 250 Cargo Van", "JNP4413"),
            V("FR-103", "1FTBR1C80PKA", 11874, 2022, "Ford", "Transit 350 Cargo Van", "HKX2208"),
            V("FR-104", "1GCWGAFP4N1K", 20417, 2022, "Chevrolet", "Express 2500 Cargo", "HLM9051"),
            V("FR-105", "1GCWGAFP4N1K", 20418, 2022, "Chevrolet", "Express 2500 Cargo", "HLM9052"),
            V("FR-106", "3C6TRVDG0NEK", 30552, 2022, "Ram", "ProMaster 2500", "GZT7730"),
            V("FR-107", "3C6TRVDG0NEK", 30553, 2022, "Ram", "ProMaster 2500", "GZT7731"),
            V("FR-108", "3C6TRVDG0NEK", 31909, 2021, "Ram", "ProMaster 3500", "FWB1184"),
            V("FR-201", "1FTFW1E50PFA", 40128, 2023, "Ford", "F-150 XL", "JQD3361"),
            V("FR-202", "1FTFW1E50PFA", 40129, 2023, "Ford", "F-150 XL", "JQD3362"),
            V("FR-203", "1GCUYDED5NZ1", 50772, 2022, "Chevrolet", "Silverado 1500 WT", "HRV6045"),
            V("FR-204", "1GCUYDED5NZ1", 50773, 2022, "Chevrolet", "Silverado 1500 WT", "HRV6046"),
            V("FR-205", "1GCUYDED5NZ1", 51420, 2021, "Chevrolet", "Silverado 2500HD", "GBN8827"),
            V("FR-206", "1FTFW1E50PFA", 41866, 2021, "Ford", "F-250 Super Duty", "FXC5519"),
            V("FR-301", "1FMSK8DH9NGA", 60315, 2022, "Ford", "Explorer Police Interceptor", "HPT2290"),
            V("FR-302", "1FMSK8DH9NGA", 60316, 2023, "Ford", "Explorer XLT", "JMA7714"),
            V("FR-303", "1FMSK8DH9NGA", 60940, 2021, "Ford", "Escape SE", "GCQ4108"),
            V("FR-401", "JALC4W168N7K", 70211, 2022, "Isuzu", "NPR-HD Box Truck", "HDD3392"),
            V("FR-402", "JALC4W168N7K", 70212, 2022, "Isuzu", "NPR-HD Box Truck", "HDD3393"),
            V("FR-403", "JALC4W168N7K", 71588, 2020, "Isuzu", "NQR Box Truck", "FKP9906"),
            V("FR-501", "3AKJHHDR5NSM", 80164, 2022, "Freightliner", "Cascadia 126 Sleeper", "PTK1187"),
            V("FR-502", "3AKJHHDR5NSM", 80165, 2022, "Freightliner", "Cascadia 126 Sleeper", "PTK1188"),
            V("FR-503", "3AKJHHDR5NSM", 81037, 2021, "Freightliner", "M2 106 Straight Truck", "PTK0954"),
            V("FR-504", "3AKJHHDR5NSM", 81502, 2020, "Freightliner", "Cascadia 116 Day Cab", "PTK0721"),
        ];
    }

    private static List<Driver> Drivers()
    {
        static Driver D(string name, string phoneTail) =>
            new()
            {
                FullName = name,
                Email = $"{name.ToLowerInvariant().Replace(' ', '.').Replace("'", "")}@northcoastfreight.example",
                Phone = $"216-555-{phoneTail}",
            };

        return
        [
            D("Marcus Delgado", "0114"), D("Priya Raman", "0127"), D("Tommy O'Brien", "0133"),
            D("Danielle Whitaker", "0148"), D("Luis Ortega", "0152"), D("Keisha Brown", "0166"),
            D("Greg Kowalski", "0171"), D("Aisha Mohammed", "0185"), D("Brian Fitzgerald", "0199"),
            D("Natalie Sokolov", "0203"), D("Andre Jefferson", "0216"), D("Hannah Lindqvist", "0224"),
            D("Wei Zhang", "0239"), D("Carla Mendes", "0247"),
        ];
    }

    private static List<RepairVendor> Vendors() =>
    [
        new() { Name = "Lakeshore Collision & Frame", City = "Cleveland", Phone = "216-555-0301", Specialty = "Collision and frame straightening" },
        new() { Name = "Flats Heavy Duty Repair", City = "Cleveland", Phone = "216-555-0314", Specialty = "Class 7-8 trucks and tractors" },
        new() { Name = "Parma Fleet Body Works", City = "Parma", Phone = "440-555-0322", Specialty = "Cargo vans and light trucks" },
        new() { Name = "Rocky River Glass & Trim", City = "Rocky River", Phone = "440-555-0338", Specialty = "Windshield, glass and trim" },
        new() { Name = "Euclid Truck & Trailer", City = "Euclid", Phone = "216-555-0345", Specialty = "Box trucks, liftgates and trailers" },
        new() { Name = "Strongsville Auto Body", City = "Strongsville", Phone = "440-555-0357", Specialty = "Collision repair and paint" },
        new() { Name = "Summit Diesel & Collision", City = "Akron", Phone = "330-555-0361", Specialty = "Diesel, collision and alignment" },
        new() { Name = "Solon Fleet Service Center", City = "Solon", Phone = "440-555-0376", Specialty = "Preventive maintenance and light collision" },
    ];

    private static List<ClaimSeed> Claims() =>
    [
        // Closed
        new(58, 0, 0, "I-90 EB at E 55th St, Cleveland", "Rear-ended by a sedan while stopped in construction traffic. Rear doors and bumper damaged.", 6400m, false, "CLE-26-004417", ClaimStatus.Closed, 0),
        new(52, 14, 6, "Lorain Ave and W 117th St, Cleveland", "Driver clipped a parked vehicle while turning into a loading zone. Passenger side scrape.", 2150m, true, null, ClaimStatus.Closed, 5),
        new(47, 20, 8, "Brookpark Rd, Brook Park", "Backed into a loading dock bumper. Rear box panel and liftgate bracket damaged.", 3980m, true, null, ClaimStatus.Closed, 4),
        new(41, 3, 3, "Pearl Rd and Ridge Rd, Parma", "Stone chip spread across the full windshield during highway travel.", 840m, false, null, ClaimStatus.Closed, 3),
        new(39, 9, 4, "SR-8 NB near Boston Heights", "Deer strike on the right front corner. Headlamp, fender and hood damaged.", 5275m, true, "SUM-26-000912", ClaimStatus.Closed, 6),
        new(34, 15, 9, "Chester Ave and E 9th St, Cleveland", "Sideswiped by a rideshare vehicle changing lanes. Driver door and mirror replaced.", 3120m, false, "CLE-26-005230", ClaimStatus.Closed, 0),
        new(30, 5, 1, "Detroit Ave, Lakewood", "Hit a pothole and bent a front wheel. Tire and rim replaced, alignment done.", 960m, true, null, ClaimStatus.Closed, 7),

        // Subrogation
        new(27, 1, 2, "I-480 WB at Ridge Rd, Parma", "Struck from behind at a light. Third party admitted fault at the scene.", 7350m, false, "PAR-26-001884", ClaimStatus.Subrogation, 2),
        new(24, 10, 11, "Euclid Ave and E 105th St, Cleveland", "Other driver ran a red light and hit the front left corner of the pickup.", 8820m, false, "CLE-26-006071", ClaimStatus.Subrogation, 0),
        new(21, 17, 12, "Brookpark Rd and Tiedeman Rd, Brooklyn", "Box truck struck by a pickup that crossed the center line. Cab and steps damaged.", 11240m, false, "BRK-26-000652", ClaimStatus.Subrogation, 4),
        new(19, 7, 5, "W 25th St and Clark Ave, Cleveland", "Parked van hit by a hit-and-run driver. Footage obtained. Plate partially captured.", 4410m, false, "CLE-26-006390", ClaimStatus.Subrogation, 5),

        // In Repair
        new(16, 21, 7, "I-71 SB at Pearl Rd, Strongsville", "Tractor sideswiped a guardrail while avoiding debris. Fuel tank and step damaged.", 14600m, true, "OSP-26-003318", ClaimStatus.InRepair, 1),
        new(14, 6, 10, "Snow Rd, Parma", "Backed into a utility pole in a customer lot. Rear door and bumper damaged.", 3790m, true, null, ClaimStatus.InRepair, 2),
        new(12, 18, 13, "Euclid Ave, Euclid", "Liftgate was struck by a forklift during unloading at a customer dock.", 2890m, false, "EUC-26-000411", ClaimStatus.InRepair, 4),
        new(11, 12, 0, "Cedar Rd and Lee Rd, Cleveland Heights", "Truck rear-ended a stopped car after brake failure. Front end repair and brake service.", 9350m, true, "CHH-26-000720", ClaimStatus.InRepair, 5),
        new(9, 2, 1, "Rockside Rd, Independence", "Mirror and driver door damaged by a passing delivery truck on a narrow street.", 1980m, false, null, ClaimStatus.InRepair, 2),
        new(8, 22, 12, "I-77 SB near Fulton Rd, Cleveland", "Straight truck hit an overhead sign bracket in a low clearance zone. Roof and cargo box damaged.", 12700m, true, "OSP-26-003402", ClaimStatus.InRepair, 1),

        // Assigned
        new(6, 13, 3, "Chagrin Blvd, Beachwood", "Pickup hit by a driver pulling out of a plaza lot. Rear quarter panel damaged.", 4650m, false, "BCH-26-000388", ClaimStatus.Assigned, 0),
        new(5, 4, 9, "W 130th St, Brook Park", "Van slid on ice into a curb. Front suspension and tire damaged.", 2740m, true, null, ClaimStatus.Assigned, 7),
        new(4, 16, 5, "Mayfield Rd, South Euclid", "Hail damage to roof, hood and windshield during a storm while parked at a job site.", 5900m, true, null, ClaimStatus.Assigned, 3),
        new(3, 23, 8, "Brecksville Rd, Brecksville", "Day cab clipped a trailer at a truck stop. Fairing and mirror assembly damaged.", 3320m, true, null, ClaimStatus.Assigned, 6),

        // Reported
        new(2, 8, 4, "E 9th St and Superior Ave, Cleveland", "Struck by a delivery bike in the crosswalk. Minor side panel damage. Cyclist treated and released.", 1100m, false, "CLE-26-006912", ClaimStatus.Reported),
        new(1, 19, 13, "SR-17 at Brookpark Rd, Brooklyn Heights", "Rear-ended while braking for a merging truck. Bumper and cargo door damaged.", 5200m, false, "BKH-26-000204", ClaimStatus.Reported),
        new(1, 11, 7, "Detroit Rd, Westlake", "Driver backed into a bollard at a customer lot. Rear bumper cracked.", 1450m, true, null, ClaimStatus.Reported),
        new(0, 0, 2, "W 3rd St and Superior Viaduct, Cleveland", "Side mirror torn off by a passing bus. Driver was not injured.", 620m, false, "CLE-26-006955", ClaimStatus.Reported),
        new(0, 20, 10, "Miles Ave, Cleveland", "Cargo van slid into a snowbank, damaging the front fascia and a fog lamp.", 1380m, true, null, ClaimStatus.Reported),
    ];
}
