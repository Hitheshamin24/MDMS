
using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Persistence;
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    public DbSet<User> Users => Set<User>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Meter> Meters => Set<Meter>();
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillDay> BillDays => Set<BillDay>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<EnterpriseSettings> EnterpriseSettings => Set<EnterpriseSettings>();
    public DbSet<UserNotificationPreference> UserNotificationPreferences => Set<UserNotificationPreference>();
    public DbSet<ZoneSettings> ZoneSettings => Set<ZoneSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<User>()
        .HasOne(u => u.Zone)
        .WithMany(z => z.Users)
        .HasForeignKey(u => u.ZoneId)
        .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Zone>()
        .HasOne(z => z.AssignedAdmin)
        .WithMany()
        .HasForeignKey(z => z.AssignedAdminId)
        .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Zone>()
      .HasIndex(z => z.AssignedAdminId)
      .IsUnique();

        // Meter belongs to a Customer
        modelBuilder.Entity<Meter>()
            .HasOne(m => m.Customer)
            .WithMany(u => u.Meters)
            .HasForeignKey(m => m.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Meter belongs to a Zone
        modelBuilder.Entity<Meter>()
            .HasOne(m => m.Zone)
            .WithMany(z => z.Meters)
            .HasForeignKey(m => m.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Meter can have multiple MeterReadings
        modelBuilder.Entity<MeterReading>()
            .HasOne(mr => mr.Meter)
            .WithMany(m => m.MeterReadings)
            .HasForeignKey(mr => mr.MeterId)
            .OnDelete(DeleteBehavior.Cascade);
        // Bill belongs to a Customer
        modelBuilder.Entity<Bill>()
            .HasOne(b => b.Customer)
            .WithMany(u => u.Bills)
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bill belongs to a Meter
        modelBuilder.Entity<Bill>()
            .HasOne(b => b.Meter)
            .WithMany(m => m.Bills)
            .HasForeignKey(b => b.MeterId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Bill can have multiple BillDays
        modelBuilder.Entity<BillDay>()
            .HasOne(bd => bd.Bill)
            .WithMany(b => b.BillDays)
            .HasForeignKey(bd => bd.BillId)
            .OnDelete(DeleteBehavior.Cascade);
        // Alert belongs to a Zone
        modelBuilder.Entity<Alert>()
            .HasOne(a => a.Zone)
            .WithMany(z => z.Alerts)
            .HasForeignKey(a => a.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        // Alert can be associated with a Meter
        modelBuilder.Entity<Alert>()
            .HasOne(a => a.Meter)
            .WithMany(m => m.Alerts)
            .HasForeignKey(a => a.MeterId)
            .OnDelete(DeleteBehavior.Restrict);

        // Alert can be associated with a Customer
        modelBuilder.Entity<Alert>()
            .HasOne(a => a.Customer)
            .WithMany(u => u.Alerts)
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        // One User can have multiple Notifications
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        // One User can have multiple AuditLogs
        modelBuilder.Entity<AuditLog>()
            .HasOne(al => al.User)
            .WithMany(u => u.AuditLogs)
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.SetNull);
        // One Zone has one ZoneSettings record
        modelBuilder.Entity<Zone>()
            .HasOne(z => z.Settings)
            .WithOne(zs => zs.Zone)
            .HasForeignKey<ZoneSettings>(zs => zs.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
        // One User has one UserNotificationPreference
        modelBuilder.Entity<User>()
            .HasOne(u => u.NotificationPreference)
            .WithOne(np => np.User)
            .HasForeignKey<UserNotificationPreference>(np => np.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        // Every user must have a unique email address
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Every meter must have a unique meter number
        modelBuilder.Entity<Meter>()
            .HasIndex(m => m.MeterNumber)
            .IsUnique();

        // A meter should have only one bill per billing month
        modelBuilder.Entity<Bill>()
            .HasIndex(b => new { b.MeterId, b.BillingMonth })
            .IsUnique();
    }

}
