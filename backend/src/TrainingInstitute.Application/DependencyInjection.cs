using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TrainingInstitute.Application.Services;
using TrainingInstitute.Application.Validators;

namespace TrainingInstitute.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateBranchRequestValidator>();
        services.AddScoped<BranchService>();
        services.AddScoped<ProgramCatalogService>();
        services.AddScoped<AdmissionService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<ReportService>();
        return services;
    }
}
