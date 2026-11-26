using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Approval;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Employees;

namespace DutyRoster.Application.Absences;

/// <summary>
/// The use cases for maintaining the absences of an employee: create, change, delete and list (US-7, K-8).
/// Absences never prevent assignments; the rule check reports assignments during an absence (US-13).
/// An absence is always addressed together with its employee, so it cannot be changed via another employee.
/// </summary>
/// <param name="absences">The absence repository.</param>
/// <param name="employees">The employee repository.</param>
/// <param name="revalidator">
/// Saves the changes and re-evaluates the approved plans, which can lose their approval by a new or changed
/// absence (K-9).
/// </param>
public sealed class AbsenceService(IAbsenceRepository absences, IEmployeeRepository employees, ApprovalRevalidator revalidator)
{
    /// <summary>
    /// Lists the absences of an employee in chronological order.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The employee with the absences, or <see langword="null"/> if the employee does not exist.</returns>
    public async Task<EmployeeAbsencesDto?> ListForEmployeeAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await employees.GetByIdAsync(employeeId, cancellationToken).ConfigureAwait(false);
        if (employee is null)
        {
            return null;
        }

        var all = await absences.GetByEmployeeAsync(employeeId, cancellationToken).ConfigureAwait(false);
        var sorted = all
            .OrderBy(absence => absence.From)
            .ThenBy(absence => absence.To)
            .Select(ToDto)
            .ToList();
        return new EmployeeAbsencesDto(employee.Id, employee.Name, sorted);
    }

    /// <summary>
    /// Gets a single absence of an employee.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="absenceId">The id of the absence.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The absence, or <see langword="null"/> if it does not exist or belongs to another employee.</returns>
    public async Task<AbsenceDto?> GetAsync(Guid employeeId, Guid absenceId, CancellationToken cancellationToken = default)
    {
        var absence = await FindAsync(employeeId, absenceId, cancellationToken).ConfigureAwait(false);
        return absence is null ? null : ToDto(absence);
    }

    /// <summary>
    /// Creates an absence of an employee. It may span several days and cross week boundaries.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day, inclusive.</param>
    /// <param name="kind">The kind of the absence.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The id of the new absence, or <see cref="EmployeeErrors.NotFound"/> or a validation error of
    /// <see cref="AbsenceErrors"/>; then nothing is stored.
    /// </returns>
    public async Task<Result<Guid>> CreateAsync(
        Guid employeeId,
        DateOnly? from,
        DateOnly? to,
        AbsenceKind? kind,
        CancellationToken cancellationToken = default)
    {
        if (await employees.GetByIdAsync(employeeId, cancellationToken).ConfigureAwait(false) is null)
        {
            return Result.Failure<Guid>(EmployeeErrors.NotFound);
        }

        var created = Absence.Create(employeeId, from, to, kind);
        if (created.IsFailure)
        {
            return Result.Failure<Guid>(created.Error!);
        }

        absences.Add(created.Value);
        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(created.Value.Id);
    }

    /// <summary>
    /// Changes period and kind of an absence.
    /// </summary>
    /// <param name="employeeId">The id of the employee the absence belongs to.</param>
    /// <param name="absenceId">The id of the absence.</param>
    /// <param name="from">The new first day.</param>
    /// <param name="to">The new last day, inclusive.</param>
    /// <param name="kind">The new kind.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Success, or <see cref="AbsenceErrors.NotFound"/> or a validation error of <see cref="AbsenceErrors"/>;
    /// then nothing is stored.
    /// </returns>
    public async Task<Result> UpdateAsync(
        Guid employeeId,
        Guid absenceId,
        DateOnly? from,
        DateOnly? to,
        AbsenceKind? kind,
        CancellationToken cancellationToken = default)
    {
        var absence = await FindAsync(employeeId, absenceId, cancellationToken).ConfigureAwait(false);
        if (absence is null)
        {
            return Result.Failure(AbsenceErrors.NotFound);
        }

        var updated = absence.Update(from, to, kind);
        if (updated.IsFailure)
        {
            return updated;
        }

        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Deletes an absence.
    /// </summary>
    /// <param name="employeeId">The id of the employee the absence belongs to.</param>
    /// <param name="absenceId">The id of the absence.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Success, or <see cref="AbsenceErrors.NotFound"/>.</returns>
    public async Task<Result> DeleteAsync(Guid employeeId, Guid absenceId, CancellationToken cancellationToken = default)
    {
        var absence = await FindAsync(employeeId, absenceId, cancellationToken).ConfigureAwait(false);
        if (absence is null)
        {
            return Result.Failure(AbsenceErrors.NotFound);
        }

        absences.Remove(absence);
        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private static AbsenceDto ToDto(Absence absence) =>
        new(absence.Id, absence.EmployeeId, absence.From, absence.To, absence.Kind);

    private async Task<Absence?> FindAsync(Guid employeeId, Guid absenceId, CancellationToken cancellationToken)
    {
        var absence = await absences.GetByIdAsync(absenceId, cancellationToken).ConfigureAwait(false);
        return absence?.EmployeeId == employeeId ? absence : null;
    }
}
