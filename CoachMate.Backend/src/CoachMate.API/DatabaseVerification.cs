using System.Reflection;
using CoachMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MySql.Data.MySqlClient;

internal static class DatabaseVerification
{
    public static async Task<int> RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        try
        {
            await db.Database.OpenConnectionAsync();
            var connection = db.Database.GetDbConnection();
            if (!string.Equals(connection.Database, "coachmate_dev", StringComparison.Ordinal))
                throw new InvalidOperationException("Target database must be coachmate_dev.");
            Console.WriteLine($"PASS connection: coachmate_dev (server {connection.ServerVersion})");

            await db.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY");
            await using (var transaction = await db.Database.BeginTransactionAsync())
            {
                var tables = db.Model.GetEntityTypes().OrderBy(e => e.GetTableName()).ToArray();
                if (tables.Length != 32)
                    throw new InvalidOperationException("Expected 32 mapped tables.");
                foreach (var entity in tables)
                {
                    var method = typeof(DatabaseVerification).GetMethod(nameof(ReadTableAsync), BindingFlags.NonPublic | BindingFlags.Static)!
                        .MakeGenericMethod(entity.ClrType);
                    await (Task)method.Invoke(null, [db])!;
                    Console.WriteLine($"PASS read: {entity.GetTableName()}");
                }

                var joined = await (from student in db.StudentProfiles.AsNoTracking()
                                    join user in db.Users.AsNoTracking() on student.UserId equals user.Id
                                    select student.UserId).Take(1).ToListAsync();
                Console.WriteLine($"PASS FK join: student_profiles -> users ({joined.Count} sample row)");
                await transaction.RollbackAsync();
                Console.WriteLine("PASS read-only transaction: BEGIN / ROLLBACK");
            }

            var health = services.GetRequiredService<HealthCheckService>();
            var result = await health.CheckHealthAsync(registration => registration.Name == "mysql");
            if (result.Status != HealthStatus.Healthy)
                throw new InvalidOperationException("Database health check is unhealthy.");
            Console.WriteLine("PASS database health check");
            Console.WriteLine("VERIFICATION PASSED: no data or schema changes were performed.");
            return 0;
        }
        catch (Exception error)
        {
            // Do not print provider messages: these can contain connection details or row data.
            Console.Error.WriteLine(error is MySqlException mysql
                ? $"VERIFICATION FAILED: MySQL error {mysql.Number}. Check local credentials, permissions and schema."
                : $"VERIFICATION FAILED: {error.GetType().Name}. Check configuration and mapping locally.");
            return 1;
        }
    }

    private static async Task ReadTableAsync<TEntity>(ApplicationDbContext db) where TEntity : class
        => _ = await db.Set<TEntity>().AsNoTracking().Take(1).ToListAsync();
}
