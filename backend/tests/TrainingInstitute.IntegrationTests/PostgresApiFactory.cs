using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TrainingInstitute.Infrastructure.Persistence;

namespace TrainingInstitute.IntegrationTests;

public sealed class PostgresApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public string ConnectionString { get; }

    public PostgresApiFactory()
    {
        ConnectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=training_institute_test;Username=postgres;Password=postgres";

        // Ensure Program.cs reads the test connection string when AddInfrastructure runs.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
        Environment.SetEnvironmentVariable("ConnectionStrings__Redis",
            Environment.GetEnvironmentVariable("TEST_REDIS_CONNECTION") ?? "");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            var overrides = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["ConnectionStrings:Redis"] = Environment.GetEnvironmentVariable("TEST_REDIS_CONNECTION") ?? "",
                ["Database:AutoMigrate"] = "false",
            };
            config.AddInMemoryCollection(overrides);
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await ResetDatabaseAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(@"
            TRUNCATE TABLE
                idempotency_records,
                payment_reversals,
                payments,
                admission_courses,
                admissions,
                students,
                program_courses,
                courses,
                programs,
                branch_receipt_sequences,
                branches
            RESTART IDENTITY CASCADE;", conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
