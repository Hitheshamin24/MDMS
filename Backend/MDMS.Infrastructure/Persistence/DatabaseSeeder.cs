using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // Create zones and users only if zones don't exist
        if (!await context.Zones.AnyAsync())
        {
            var zones = new List<Zone>
        {
            new() { Name = "Mangalore Zone", Location = "Mangalore", Pincode = "575001", Description = "Mangalore service zone", IsActive = true },
            new() { Name = "Bangalore Zone", Location = "Bangalore", Pincode = "560001", Description = "Bangalore service zone", IsActive = true },
            new() { Name = "Udupi Zone", Location = "Udupi", Pincode = "576101", Description = "Udupi service zone", IsActive = true },
            new() { Name = "Mysore Zone", Location = "Mysore", Pincode = "570001", Description = "Mysore service zone", IsActive = true }
        };

            await context.Zones.AddRangeAsync(zones);
            await context.SaveChangesAsync();

            var users = new List<User>();

            for (int i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];

                users.Add(new User
                {
                    FullName = $"{zone.Name} Admin",
                    Email = $"admin{i + 1}@mdms.com",
                    Phone = $"900000000{i + 1}",
                    Role = UserRole.ZoneAdmin,
                    ZoneId = zone.Id,
                    Status = UserStatus.Active
                });

                for (int j = 1; j <= 12; j++)
                {
                    users.Add(new User
                    {
                        FullName = $"Customer {i + 1}-{j}",
                        Email = $"customer{i + 1}_{j}@mdms.com",
                        Phone = $"91{i + 1}{j:00000000}",
                        Role = UserRole.Customer,
                        ZoneId = zone.Id,
                        Status = UserStatus.Active
                    });
                }
            }

            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();

            for (int i = 0; i < zones.Count; i++)
            {
                zones[i].AssignedAdminId = users[i * 13].Id;
            }

            await context.SaveChangesAsync();
        }

        // Create meters independently
        if (!await context.Meters.AnyAsync())
        {
            var customers = await context.Users
                .Where(u => u.Role == UserRole.Customer)
                .ToListAsync();

            var meters = new List<Meter>();

            foreach (var customer in customers)
            {
                for (int i = 1; i <= 2; i++)
                {
                    meters.Add(new Meter
                    {
                        MeterNumber = $"MTR-{customer.Email.Split('@')[0]}-{i}",
                        CustomerId = customer.Id,
                        ZoneId = customer.ZoneId!.Value,
                        Status = MeterStatus.Active,
                        InstalledDate = DateTime.UtcNow.AddYears(-1),
                        TariffCategory = "Residential"
                    });
                }
            }

            await context.Meters.AddRangeAsync(meters);
            await context.SaveChangesAsync();
        }

        // Generate meter reading history
        if (!await context.MeterReadings.AnyAsync())
        {
            var meters = await context.Meters.ToListAsync();

            var readings = new List<MeterReading>();
            var random = new Random(42);

            foreach (var meter in meters)
            {
                // Generate daily readings for the previous 12 months
                decimal currentReading = 1000m;

                for (int day = 365; day >= 1; day--)
                {
                    currentReading += random.Next(5, 16);

                    readings.Add(new MeterReading
                    {
                        MeterId = meter.Id,
                        ReadingValue = currentReading,
                        ReadingTimeStamp = DateTime.UtcNow.Date.AddDays(-day),
                        Source = ReadingSource.Automated,
                        Notes = "Daily sample meter reading"
                    });
                }

                // Generate hourly readings for one selected day
                var selectedDay = DateTime.UtcNow.Date.AddDays(-1);

                decimal hourlyReading = currentReading;

                for (int hour = 0; hour < 24; hour++)
                {
                    hourlyReading += random.Next(1, 3);

                    readings.Add(new MeterReading
                    {
                        MeterId = meter.Id,
                        ReadingValue = hourlyReading,
                        ReadingTimeStamp = selectedDay.AddHours(hour),
                        Source = ReadingSource.Automated,
                        Notes = "Hourly sample meter reading"
                    });
                }
            }

            await context.MeterReadings.AddRangeAsync(readings);
            await context.SaveChangesAsync();
        }
    }
}