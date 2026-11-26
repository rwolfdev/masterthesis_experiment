using DutyRoster.Application.Absences;
using DutyRoster.Application.Employees;
using DutyRoster.Application.Qualifications;
using DutyRoster.Application.Scheduling;
using DutyRoster.Application.ShiftTypes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DutyRoster.Application;

/// <summary>
/// Registers the application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the use case services as scoped services and the system clock, unless a clock is already registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<QualificationService>();
        services.AddScoped<EmployeeService>();
        services.AddScoped<ShiftTypeService>();
        services.AddScoped<WeekScheduleService>();
        services.AddScoped<AbsenceService>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
