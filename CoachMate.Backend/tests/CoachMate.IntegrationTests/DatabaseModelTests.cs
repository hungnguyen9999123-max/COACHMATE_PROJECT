using CoachMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachMate.IntegrationTests;

public sealed class DatabaseModelTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseMySQL("Server=127.0.0.1;Database=coachmate_dev;User ID=model-test;Password=not-used")
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public void Maps_all_32_existing_tables()
    {
        using var db = CreateContext();
        var tables = db.Model.GetEntityTypes().Select(e => e.GetTableName()).Distinct().ToArray();
        Assert.Equal(32, tables.Length);
        Assert.Contains("matches", tables);
        Assert.Contains("tournament_registration_members", tables);
    }

    [Fact]
    public void Maps_foreign_keys_and_composite_keys()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(Match));
        Assert.NotNull(entity);
        Assert.Contains(entity!.GetForeignKeys(), fk => fk.Properties.Select(p => p.Name).SequenceEqual(["CategoryId", "TournamentId"]));
    }
}
