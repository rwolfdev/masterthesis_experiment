using DutyRoster.Domain.Rules;

namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// A rule for tests whose violations are computed by a delegate; it records the evaluated contexts.
/// </summary>
internal sealed class DelegateRule(Func<ScheduleContext, IEnumerable<Violation>> evaluate) : IScheduleRule
{
    public List<ScheduleContext> Contexts { get; } = [];

    /// <summary>
    /// Creates a rule that reports every work shift as a violation of rule 1 on its day.
    /// </summary>
    public static DelegateRule EveryWorkShift() =>
        new(context => context.WorkShifts.Select(shift =>
            new Violation(RuleKind.DoubleBooking, shift.Date, [shift.EmployeeId], [shift.AssignmentId])));

    public IEnumerable<Violation> Evaluate(ScheduleContext context)
    {
        Contexts.Add(context);
        return evaluate(context);
    }
}
