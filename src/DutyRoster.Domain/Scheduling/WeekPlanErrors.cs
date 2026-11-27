using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// The expected errors of <see cref="WeekPlan"/>.
/// </summary>
public static class WeekPlanErrors
{
    /// <summary>
    /// The plan cannot be approved because it has at least one rule violation or on-call gap (product spec 3.7).
    /// </summary>
    public static readonly DomainError HasViolations = new("WeekPlan.HasViolations");

    /// <summary>
    /// The plan cannot be approved because at least one qualification is missing and the week does not allow it
    /// (CR-7, R-18).
    /// </summary>
    public static readonly DomainError HasQualificationShortfalls = new("WeekPlan.HasQualificationShortfalls");
}
