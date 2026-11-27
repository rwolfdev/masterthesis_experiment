using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Approval;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Scheduling;

/// <summary>
/// The use cases of the week view: load a week, assign a work shift or the on-call duty and remove an
/// assignment (US-5, US-6). Rule violations never prevent an assignment (product spec 3.4).
/// </summary>
/// <param name="assignments">The assignment repository.</param>
/// <param name="employees">The employee repository.</param>
/// <param name="qualifications">The qualification repository, used to name missing qualifications (CR-6).</param>
/// <param name="shiftTypes">The shift type repository.</param>
/// <param name="absences">The absence repository, used to mark absent employees in the week view.</param>
/// <param name="weekPlans">The week plan repository, used to show the approval status (US-15).</param>
/// <param name="timeProvider">The clock used to determine the current week.</param>
/// <param name="weekCheck">The rule check of a week, whose violations the week view shows (US-8).</param>
/// <param name="revalidator">Saves the changes and re-evaluates the approved plans (K-9).</param>
public sealed class WeekScheduleService(
    IAssignmentRepository assignments,
    IEmployeeRepository employees,
    IQualificationRepository qualifications,
    IShiftTypeRepository shiftTypes,
    IAbsenceRepository absences,
    IWeekPlanRepository weekPlans,
    TimeProvider timeProvider,
    WeekCheckService weekCheck,
    ApprovalRevalidator revalidator)
{
    /// <summary>
    /// Gets the week that contains today's local date.
    /// </summary>
    /// <returns>The current week.</returns>
    public IsoWeek GetCurrentWeek() => IsoWeek.FromDate(DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));

    /// <summary>
    /// Loads everything the week view shows for a week, including the current check result (US-8 AK 1) and the
    /// approval status (US-15).
    /// A week needs no prior creation (A-6).
    /// </summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The week schedule.</returns>
    public async Task<WeekScheduleDto> GetWeekAsync(IsoWeek week, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(week);

        var weekAssignments = await assignments.GetByDateRangeAsync(week.Monday, week.Sunday, cancellationToken).ConfigureAwait(false);
        var allEmployees = await employees.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var allShiftTypes = await shiftTypes.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var weekAbsences = await absences.GetOverlappingAsync(week.Monday, week.Sunday, cancellationToken).ConfigureAwait(false);
        var checkResult = await weekCheck.CheckWeekAsync(week, cancellationToken).ConfigureAwait(false);
        var plan = await weekPlans.GetByWeekAsync(week, cancellationToken).ConfigureAwait(false);
        var catalog = await qualifications.GetAllAsync(cancellationToken).ConfigureAwait(false);

        var employeeNames = allEmployees.ToDictionary(employee => employee.Id, employee => employee.Name);
        var qualificationNames = catalog.ToDictionary(qualification => qualification.Id, qualification => qualification.Name);
        var rows = allShiftTypes
            .Where(shiftType => !shiftType.IsOnCall)
            .OrderBy(shiftType => shiftType.Start)
            .ThenBy(shiftType => shiftType.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(shiftType => ToRow(shiftType, week, weekAssignments, employeeNames, checkResult, qualificationNames))
            .ToList();
        var onCallDays = week.Days
            .Select(day => new OnCallDayDto(
                day,
                ToAssignmentDtos(weekAssignments.Where(
                    assignment => assignment.ShiftTypeId == ShiftType.OnCallId && assignment.Date == day), employeeNames)))
            .ToList();
        var absenceDays = week.Days
            .Select(day => ToAbsenceDay(day, weekAbsences, employeeNames))
            .ToList();
        var options = allEmployees
            .OrderBy(employee => employee.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(employee => new EmployeeOptionDto(employee.Id, employee.Name))
            .ToList();

        var violations = checkResult.Violations
            .Select(violation => ToViolationDto(violation, employeeNames))
            .ToList();

        return new WeekScheduleDto(
            week,
            week.Days,
            rows,
            onCallDays,
            absenceDays,
            options,
            violations,
            plan?.IsApproved ?? false,
            plan?.AllowsQualificationShortfall ?? false);
    }

    /// <summary>
    /// Sets or clears the setting "allow missing qualifications" of a week (US-18 AK 5, CR-7). The plan is created
    /// if it does not exist yet (R-17). The approved plans are re-evaluated, so clearing the setting revokes the
    /// approval of a plan with missing qualifications (CR-8); the approval is never granted here.
    /// </summary>
    /// <param name="week">The week.</param>
    /// <param name="allowed">Whether missing qualifications are allowed in the week.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the setting is stored.</returns>
    public async Task SetQualificationShortfallAllowedAsync(IsoWeek week, bool allowed, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(week);

        var plan = await weekPlans.GetByWeekAsync(week, cancellationToken).ConfigureAwait(false);
        if (plan is null)
        {
            plan = WeekPlan.Create(week);
            weekPlans.Add(plan);
        }

        plan.SetQualificationShortfallAllowed(allowed);
        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Assigns an employee to a work shift on a day. Multiple or rule-violating assignments are allowed.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="shiftTypeId">The id of the work shift type.</param>
    /// <param name="date">The day the shift begins on.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The id of the new assignment, or <see cref="EmployeeErrors.NotFound"/>, <see cref="ShiftTypeErrors.NotFound"/>
    /// or <see cref="AssignmentErrors.WorkShiftRequired"/>; then nothing is stored.
    /// </returns>
    public async Task<Result<Guid>> AssignAsync(
        Guid employeeId,
        Guid shiftTypeId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        if (await employees.GetByIdAsync(employeeId, cancellationToken).ConfigureAwait(false) is null)
        {
            return Result.Failure<Guid>(EmployeeErrors.NotFound);
        }

        var shiftType = await shiftTypes.GetByIdAsync(shiftTypeId, cancellationToken).ConfigureAwait(false);
        if (shiftType is null)
        {
            return Result.Failure<Guid>(ShiftTypeErrors.NotFound);
        }

        if (shiftType.IsOnCall)
        {
            return Result.Failure<Guid>(AssignmentErrors.WorkShiftRequired);
        }

        var assignment = Assignment.Create(employeeId, shiftTypeId, date);
        assignments.Add(assignment);
        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(assignment.Id);
    }

    /// <summary>
    /// Assigns an employee to the on-call duty of a day. The employee may also have a work shift that day (US-6 AK 2),
    /// no qualification is required (AK 3), and several on-call assignments per day are allowed (A-10).
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="date">The day.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The id of the new assignment, or <see cref="EmployeeErrors.NotFound"/>; then nothing is stored.</returns>
    public async Task<Result<Guid>> AssignOnCallAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken = default)
    {
        if (await employees.GetByIdAsync(employeeId, cancellationToken).ConfigureAwait(false) is null)
        {
            return Result.Failure<Guid>(EmployeeErrors.NotFound);
        }

        var assignment = Assignment.Create(employeeId, ShiftType.OnCallId, date);
        assignments.Add(assignment);
        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(assignment.Id);
    }

    /// <summary>
    /// Removes an assignment of a work shift or of the on-call duty.
    /// </summary>
    /// <param name="assignmentId">The id of the assignment.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Success, or <see cref="AssignmentErrors.NotFound"/>.</returns>
    public async Task<Result> RemoveAsync(Guid assignmentId, CancellationToken cancellationToken = default)
    {
        var assignment = await assignments.GetByIdAsync(assignmentId, cancellationToken).ConfigureAwait(false);
        if (assignment is null)
        {
            return Result.Failure(AssignmentErrors.NotFound);
        }

        assignments.Remove(assignment);
        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private static ShiftRowDto ToRow(
        ShiftType shiftType,
        IsoWeek week,
        IReadOnlyList<Assignment> weekAssignments,
        Dictionary<Guid, string> employeeNames,
        CheckResult checkResult,
        Dictionary<Guid, string> qualificationNames)
    {
        var cells = week.Days
            .Select(day => new ShiftCellDto(
                day,
                ToAssignmentDtos(
                    weekAssignments.Where(assignment => assignment.ShiftTypeId == shiftType.Id && assignment.Date == day),
                    employeeNames),
                checkResult.Shortfalls
                    .Where(shortfall => shortfall.ShiftTypeId == shiftType.Id && shortfall.Date == day)
                    .Select(shortfall => new ShortfallDto(shortfall.Actual, shortfall.Required))
                    .SingleOrDefault(),
                ToQualificationShortfallDtos(
                    checkResult.QualificationShortfalls.Where(
                        shortfall => shortfall.ShiftTypeId == shiftType.Id && shortfall.Date == day),
                    qualificationNames)))
            .ToList();

        return new ShiftRowDto(
            shiftType.Id,
            shiftType.Name,
            shiftType.Start!.Value,
            shiftType.End!.Value,
            shiftType.CrossesMidnight,
            shiftType.RequiredStaff!.Value,
            cells);
    }

    private static List<AssignmentDto> ToAssignmentDtos(
        IEnumerable<Assignment> dayAssignments,
        Dictionary<Guid, string> employeeNames) =>
        dayAssignments
            .Select(assignment => new AssignmentDto(
                assignment.Id, assignment.EmployeeId, employeeNames.GetValueOrDefault(assignment.EmployeeId, string.Empty)))
            .OrderBy(assignment => assignment.EmployeeName, StringComparer.InvariantCultureIgnoreCase)
            .ToList();

    private static List<QualificationShortfallDto> ToQualificationShortfallDtos(
        IEnumerable<QualificationShortfall> cellShortfalls,
        Dictionary<Guid, string> qualificationNames) =>
        cellShortfalls
            .Select(shortfall => new QualificationShortfallDto(
                shortfall.QualificationId,
                qualificationNames.GetValueOrDefault(shortfall.QualificationId, string.Empty),
                shortfall.Actual,
                shortfall.Required))
            .OrderBy(shortfall => shortfall.QualificationName, StringComparer.InvariantCultureIgnoreCase)
            .ToList();

    private static ViolationDto ToViolationDto(Violation violation, Dictionary<Guid, string> employeeNames) =>
        new(
            violation.Rule,
            violation.Date,
            violation.EmployeeIds
                .Select(employeeId => employeeNames.GetValueOrDefault(employeeId, string.Empty))
                .Order(StringComparer.InvariantCultureIgnoreCase)
                .ToList(),
            violation.AssignmentIds);

    private static AbsenceDayDto ToAbsenceDay(
        DateOnly day,
        IReadOnlyList<Absence> weekAbsences,
        Dictionary<Guid, string> employeeNames) =>
        new(
            day,
            weekAbsences
                .Where(absence => absence.Covers(day))
                .Select(absence => new AbsentEmployeeDto(
                    absence.EmployeeId, employeeNames.GetValueOrDefault(absence.EmployeeId, string.Empty), absence.Kind))
                .OrderBy(absent => absent.EmployeeName, StringComparer.InvariantCultureIgnoreCase)
                .ToList());
}
