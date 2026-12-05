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

            await context.DomainUsers.AddRangeAsync(users);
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
            var customers = await context.DomainUsers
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
        // Generate 12 months of billing history
        if (!await context.Bills.AnyAsync())
        {
            var meters = await context.Meters
                .Include(m => m.Customer)
                .ToListAsync();

            var bills = new List<Bill>();
            var random = new Random(100);

            for (int month = 11; month >= 0; month--)
            {
                var billingMonth = new DateTime(
                DateTime.UtcNow.Year,
                DateTime.UtcNow.Month,
                1,
                0, 0, 0,
                DateTimeKind.Utc
                ).AddMonths(-month);

                foreach (var meter in meters)
                {
                    decimal consumption = random.Next(100, 301);
                    decimal ratePerUnit = 6.5m;
                    decimal amount = consumption * ratePerUnit;

                    var dueDate = billingMonth.AddMonths(1).AddDays(14);

                    var status = month >= 2
                        ? BillStatus.Paid
                        : BillStatus.Pending;

                    if (dueDate < DateTime.UtcNow.Date &&
                        status == BillStatus.Pending)
                    {
                        status = BillStatus.Overdue;
                    }

                    bills.Add(new Bill
                    {
                        CustomerId = meter.CustomerId,
                        MeterId = meter.Id,
                        BillingMonth = billingMonth,
                        Amount = Math.Round(amount, 2),
                        DueDate = dueDate,
                        Status = status
                    });
                }
            }

            await context.Bills.AddRangeAsync(bills);
            await context.SaveChangesAsync();
        }


        if (!await context.BillDays.AnyAsync())
        {
            var bills = await context.Bills.ToListAsync();
            var billDays = new List<BillDay>();

            foreach (var bill in bills)
            {
                var startDate = bill.BillingMonth;
                var endDate = startDate.AddMonths(1);

                var readings = await context.MeterReadings
                    .Where(r =>
                        r.MeterId == bill.MeterId &&
                        r.ReadingTimeStamp >= startDate &&
                        r.ReadingTimeStamp < endDate)
                    .OrderBy(r => r.ReadingTimeStamp)
                    .ToListAsync();

                var dailyReadings = readings
                    .GroupBy(r => r.ReadingTimeStamp.Date)
                    .Select(g => g.OrderByDescending(r => r.ReadingTimeStamp).First())
                    .OrderBy(r => r.ReadingTimeStamp)
                    .ToList();

                decimal? previousReading = null;

                foreach (var reading in dailyReadings)
                {
                    var consumption = previousReading.HasValue
                        ? Math.Max(0, reading.ReadingValue - previousReading.Value)
                        : 0;

                    billDays.Add(new BillDay
                    {
                        BillId = bill.Id,
                        ReadingDate = DateTime.SpecifyKind(
                            reading.ReadingTimeStamp.Date,
                            DateTimeKind.Utc
                        ),
                        ReadingValue = reading.ReadingValue,
                        Consumption = consumption,
                        Cost = consumption * 6.5m
                    });

                    previousReading = reading.ReadingValue;
                }
            }

            await context.BillDays.AddRangeAsync(billDays);
            await context.SaveChangesAsync();
        }

        if (!await context.Alerts.AnyAsync())
        {
            var zones = await context.Zones
                .Include(z => z.Users)
                .ToListAsync();

            var meters = await context.Meters
                .Include(m => m.Customer)
                .ToListAsync();

            var alerts = new List<Alert>();

            var alertTypes = Enum.GetValues<AlertType>();
            var severities = Enum.GetValues<AlertSeverity>();
            var statuses = Enum.GetValues<AlertStatus>();

            for (int i = 0; i < 20; i++)
            {
                var zone = zones[i % zones.Count];

                var zoneMeters = meters
                    .Where(m => m.ZoneId == zone.Id)
                    .ToList();

                var meter = zoneMeters[i % zoneMeters.Count];

                alerts.Add(new Alert
                {
                    ZoneId = zone.Id,
                    MeterId = meter.Id,
                    CustomerId = meter.CustomerId,
                    Type = alertTypes[i % alertTypes.Length],
                    Severity = severities[i % severities.Length],
                    Status = statuses[i % statuses.Length]
                });
            }

            await context.Alerts.AddRangeAsync(alerts);
            await context.SaveChangesAsync();
        }

        if (!await context.Notifications.AnyAsync())
        {
            var users = await context.Users
                .ToListAsync();

            var notifications = new List<Notification>();

            var notificationTypes = Enum.GetValues<NotificationType>();

            var titles = new[]
            {
        "High Consumption Alert",
        "Monthly Bill Generated",
        "Meter Reading Updated",
        "Maintenance Notice",
        "Account Information"
    };

            var messages = new[]
            {
        "Your electricity consumption is higher than usual.",
        "Your monthly electricity bill is now available.",
        "Your latest meter reading has been recorded.",
        "Scheduled maintenance may affect your service.",
        "Your account information has been updated."
    };

            for (int i = 0; i < 20; i++)
            {
                var user = users[i % users.Count];

                notifications.Add(new Notification
                {
                    UserId = user.Id,
                    Title = titles[i % titles.Length],
                    Message = messages[i % messages.Length],
                    Type = notificationTypes[i % notificationTypes.Length],
                    IsRead = i % 3 == 0
                });
            }

            await context.Notifications.AddRangeAsync(notifications);
            await context.SaveChangesAsync();
        }

        if (!await context.AuditLogs.AnyAsync())
        {
            var users = await context.Users.ToListAsync();

            var actions = new[]
            {
        "UserViewed",
        "MeterViewed",
        "BillViewed",
        "AlertViewed",
        "ZoneViewed",
        "SettingsViewed"
    };

            var resources = new[]
            {
        "User",
        "Meter",
        "Bill",
        "Alert",
        "Zone",
        "Settings"
    };

            var auditLogs = new List<AuditLog>();

            for (int i = 0; i < 30; i++)
            {
                var user = users[i % users.Count];

                auditLogs.Add(new AuditLog
                {
                    UserId = user.Id,
                    Action = actions[i % actions.Length],
                    Resource = resources[i % resources.Length],
                    Status = "Success"
                });
            }

            await context.AuditLogs.AddRangeAsync(auditLogs);
            await context.SaveChangesAsync();
        }

        if (!await context.ZoneSettings.AnyAsync())
        {
            var zones = await context.Zones.ToListAsync();

            var zoneSettings = zones.Select(zone => new ZoneSettings
            {
                ZoneId = zone.Id,
                HighConsumptionThreshold = 300m,
                LowConsumptionThreshold = 20m,
                AbnormalReadingFrequencyMinutes = 60,
                InactiveMeterDurationDays = 30,
                EmailNotificationsEnabled = true,
                SmsNotificationsEnabled = true
            }).ToList();

            await context.ZoneSettings.AddRangeAsync(zoneSettings);
            await context.SaveChangesAsync();
        }

        if (!await context.EnterpriseSettings.AnyAsync())
        {
            var enterpriseSettings = new EnterpriseSettings
            {
                DataRetentionPeriodDays = 365,
                AutoLogoutMinutes = 30,
                AuditRetentionPeriodDays = 730,
                TimeZone = "Asia/Kolkata",
                DefaultLanguage = "en",
                Currency = "INR",
                DefaultEmailNotificationsEnabled = true,
                DefaultSmsNotificationsEnabled = true
            };

            await context.EnterpriseSettings.AddAsync(enterpriseSettings);
            await context.SaveChangesAsync();
        }

        if (!await context.UserNotificationPreferences.AnyAsync())
        {
            var users = await context.Users.ToListAsync();

            var preferences = users.Select(user =>
                new UserNotificationPreference
                {
                    UserId = user.Id,
                    EmailEnabled = true,
                    SmsEnabled = true
                }).ToList();

            await context.UserNotificationPreferences.AddRangeAsync(preferences);
            await context.SaveChangesAsync();
        }


    }
}