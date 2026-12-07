using System.Text;
using MDMS.Application.Common;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;

namespace MDMS.Tests;

public class CsvTests
{
    [Fact]
    public async Task CustomerCsvPreviewAndImport_ValidatesDuplicatesAndZoneScope()
    {
        var zone1 = new Zone { Name = "Mangalore Zone", IsActive = true };
        var zone2 = new Zone { Name = "Bangalore Zone", IsActive = true };

        var zoneRepo = new FakeZoneRepository();
        zoneRepo.Zones.AddRange([zone1, zone2]);

        var userRepo = new FakeUserRepository();
        userRepo.Users.Add(new User { FullName = "Existing", Email = "existing@mdms.com", Role = UserRole.Customer, ZoneId = zone1.Id });

        var meterRepo = new FakeMeterRepository();
        var auth = new FakeAuthService();
        var audit = new FakeAuditLogService();
        var userService = new UserService(userRepo, zoneRepo, auth, audit);
        var meterService = new MeterService(meterRepo, userRepo, zoneRepo, audit);
        var csvService = new CsvService(userRepo, zoneRepo, meterRepo, userService, meterService, audit);

        var csv = """
            FullName,Email,Phone,ZoneName
            Alice Customer,alice@mdms.com,9876543210,Mangalore Zone
            Dup In File,alice@mdms.com,9876543211,Mangalore Zone
            Already Exists,existing@mdms.com,9876543212,Mangalore Zone
            Other Zone,bob@mdms.com,9876543213,Bangalore Zone
            """;

        // Preview as ZoneAdmin of Mangalore Zone: 1 valid, 3 invalid, nothing persisted yet.
        await using var previewStream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var preview = await csvService.PreviewCustomersAsync(previewStream, UserRole.ZoneAdmin, zone1.Id);

        Assert.True(preview.Succeeded);
        Assert.Equal(4, preview.Data!.TotalRows);
        Assert.Equal(1, preview.Data.ValidCount);
        Assert.Equal(3, preview.Data.InvalidCount);
        Assert.Single(userRepo.Users);

        // Import imports only the 1 valid row.
        await using var importStream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var import = await csvService.ImportCustomersAsync(importStream, false, Guid.NewGuid(), UserRole.ZoneAdmin, zone1.Id);

        Assert.True(import.Succeeded);
        Assert.Equal(1, import.Data!.ImportedCount);
        Assert.Contains(userRepo.Users, u => u.Email == "alice@mdms.com");
    }

    [Fact]
    public async Task BulkDeactivateMeters_RespectsZoneIsolationAndDeactivatesValidMeters()
    {
        var zone1 = new Zone { Name = "Zone 1", IsActive = true };
        var zone2 = new Zone { Name = "Zone 2", IsActive = true };
        var m1 = new Meter { MeterNumber = "MTR-1", ZoneId = zone1.Id, Status = MeterStatus.Active };
        var m2 = new Meter { MeterNumber = "MTR-2", ZoneId = zone2.Id, Status = MeterStatus.Active };

        var zoneRepo = new FakeZoneRepository();
        zoneRepo.Zones.AddRange([zone1, zone2]);
        var userRepo = new FakeUserRepository();
        var meterRepo = new FakeMeterRepository();
        meterRepo.Meters.AddRange([m1, m2]);
        var audit = new FakeAuditLogService();
        var userService = new UserService(userRepo, zoneRepo, new FakeAuthService(), audit);
        var meterService = new MeterService(meterRepo, userRepo, zoneRepo, audit);
        var csvService = new CsvService(userRepo, zoneRepo, meterRepo, userService, meterService, audit);

        var result = await csvService.BulkDeactivateMetersAsync(
            [m1.Id, m2.Id],
            Guid.NewGuid(),
            UserRole.ZoneAdmin,
            zone1.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Data!.DeactivatedCount);
        Assert.Equal(1, result.Data.FailedCount);
        Assert.Equal(MeterStatus.Inactive, m1.Status);
        Assert.Equal(MeterStatus.Active, m2.Status);
    }

    [Fact]
    public void CsvHelper_EscapesFormulaInjectionCharacters()
    {
        Assert.Equal("'=CMD()", CsvHelper.EscapeField("=CMD()"));
        Assert.Equal("'+SUM(A1:A2)", CsvHelper.EscapeField("+SUM(A1:A2)"));
        Assert.Equal("\"hello, \"\"world\"\"\"", CsvHelper.EscapeField("hello, \"world\""));
    }
}
