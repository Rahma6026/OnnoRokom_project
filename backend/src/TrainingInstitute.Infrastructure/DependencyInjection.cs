using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Infrastructure.Caching;
using TrainingInstitute.Infrastructure.Persistence;
using TrainingInstitute.Infrastructure.Persistence.Repositories;
using TrainingInstitute.Infrastructure.Time;

namespace TrainingInstitute.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        string? redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<IBangladeshClock, BangladeshClock>();
        services.AddSingleton<ICacheService, RedisCacheService>();

        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IProgramRepository, ProgramRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        return services;
    }
}
