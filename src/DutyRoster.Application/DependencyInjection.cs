using DutyRoster.Application.Absences;
using DutyRoster.Application.Approval;
using DutyRoster.Application.Employees;
using DutyRoster.Application.Qualifications;
using DutyRoster.Application.Scheduling;
using DutyRoster.Application.ShiftTypes;
using DutyRoster.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DutyRoster.Application;

/// <summary>
/// Registers the application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the use case services as scoped services, the rule check as a singleton and the system clock,
    /// unless a clock is already registered. The rule check needs a registered <see cref="RuleParameters"/> instance.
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
        services.AddScoped<WeekCheckService>();
        services.AddScoped<ApprovalService>();
        services.AddScoped<ApprovalRevalidator>();
        services.AddSingleton<IScheduleRule, DoubleBookingRule>();
        services.AddSingleton<IScheduleRule, MinimumRestRule>();
        services.AddSingleton<IScheduleRule, MaximumDailyWorkingTimeRule>();
        services.AddSingleton<IScheduleRule, AbsenceRule>();
        services.AddSingleton<IScheduleRule, OnCallCoverageRule>();
        services.AddSingleton(provider => new ScheduleChecker(
            provider.GetServices<IScheduleRule>(), provider.GetRequiredService<RuleParameters>()));
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
