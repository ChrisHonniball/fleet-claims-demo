using FleetClaims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FleetClaims.Api.Data;

public class FleetDbContext(DbContextOptions<FleetDbContext> options) : DbContext(options)
{
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<RepairVendor> RepairVendors => Set<RepairVendor>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimStatusChange> ClaimStatusChanges => Set<ClaimStatusChange>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Vehicle>(e =>
        {
            e.Property(v => v.UnitNumber).HasMaxLength(20);
            e.Property(v => v.Vin).HasMaxLength(17);
            e.Property(v => v.Make).HasMaxLength(40);
            e.Property(v => v.Model).HasMaxLength(60);
            e.Property(v => v.LicensePlate).HasMaxLength(12);
            e.HasIndex(v => v.UnitNumber).IsUnique();
            e.HasIndex(v => v.Vin).IsUnique();
        });

        modelBuilder.Entity<Driver>(e =>
        {
            e.Property(d => d.FullName).HasMaxLength(100);
            e.Property(d => d.Email).HasMaxLength(200);
            e.Property(d => d.Phone).HasMaxLength(20);
        });

        modelBuilder.Entity<RepairVendor>(e =>
        {
            e.Property(v => v.Name).HasMaxLength(120);
            e.Property(v => v.City).HasMaxLength(80);
            e.Property(v => v.Phone).HasMaxLength(20);
            e.Property(v => v.Specialty).HasMaxLength(80);
        });

        modelBuilder.Entity<Claim>(e =>
        {
            // Stored as text so the table is readable in SSMS and survives enum reordering.
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Location).HasMaxLength(200);
            e.Property(c => c.Description).HasMaxLength(2000);
            e.Property(c => c.PoliceReportNumber).HasMaxLength(40);
            e.Property(c => c.EstimatedCost).HasPrecision(18, 2);
            e.HasIndex(c => c.Status);

            e.HasOne(c => c.Vehicle).WithMany().HasForeignKey(c => c.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Driver).WithMany().HasForeignKey(c => c.DriverId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.RepairVendor).WithMany().HasForeignKey(c => c.RepairVendorId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(c => c.Timeline).WithOne().HasForeignKey(t => t.ClaimId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(c => c.Timeline).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ClaimStatusChange>(e =>
        {
            e.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.Note).HasMaxLength(500);
        });
    }
}
