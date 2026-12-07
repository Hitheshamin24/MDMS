using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MDMS.Tests;

public class MigrationVerificationTests
{
    [Fact]
    public void ApplicationDbContext_HasNoPendingModelChangesAgainstSnapshot()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=mdms_verify;Username=postgres;Password=postgres")
            .Options;

        using var context = new ApplicationDbContext(options);

        var migrationsAssembly = context.GetService<IMigrationsAssembly>();
        var modelDiffer = context.GetService<IMigrationsModelDiffer>();
        var designTimeModel = context.GetService<IDesignTimeModel>();
        var runtimeInitializer = context.GetService<IModelRuntimeInitializer>();

        Assert.NotNull(migrationsAssembly.ModelSnapshot);
        Assert.True(migrationsAssembly.Migrations.Count >= 2);

        var initializedSnapshot = runtimeInitializer.Initialize(migrationsAssembly.ModelSnapshot!.Model);
        var hasDifferences = modelDiffer.HasDifferences(
            initializedSnapshot.GetRelationalModel(),
            designTimeModel.Model.GetRelationalModel());

        Assert.False(hasDifferences);
    }
}
