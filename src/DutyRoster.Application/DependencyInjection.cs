using DutyRoster.Application.Employees;
using DutyRoster.Application.Qualifications;
using DutyRoster.Application.ShiftTypes;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Application;

/// <summary>
/// Registers the application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the use case services as scoped services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<QualificationService>();
        services.AddScoped<EmployeeService>();
        services.AddScoped<ShiftTypeService>();
        return services;
    }
}
