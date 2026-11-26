using DutyRoster.Application.Absences;
using DutyRoster.Application.Employees;
using DutyRoster.Domain.Absences;
using Microsoft.AspNetCore.Mvc;

namespace DutyRoster.Web.Pages.Employees.Absences;

/// <summary>
/// Changes an absence of an employee.
/// </summary>
/// <param name="absenceService">The absence use cases.</param>
/// <param name="employeeService">The employee use cases, used to show the name of the employee.</param>
public sealed class EditModel(AbsenceService absenceService, EmployeeService employeeService)
    : AbsenceFormModel(employeeService)
{
    /// <summary>
    /// Shows the form with the current values.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="id">The id of the absence.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page, or 404 if the absence does not exist or belongs to another employee.</returns>
    public async Task<IActionResult> OnGetAsync(Guid employeeId, Guid id, CancellationToken cancellationToken)
    {
        var absence = await absenceService.GetAsync(employeeId, id, cancellationToken);
        if (absence is null || !await LoadEmployeeAsync(employeeId, cancellationToken))
        {
            return NotFound();
        }

        From = absence.From;
        To = absence.To;
        Kind = absence.Kind;
        return Page();
    }

    /// <summary>
    /// Saves the changes and returns to the absence list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="id">The id of the absence.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the absence list, the page with the error message, or 404 if the absence does not exist.</returns>
    public async Task<IActionResult> OnPostAsync(Guid employeeId, Guid id, CancellationToken cancellationToken)
    {
        DiscardBindingErrors();
        var result = await absenceService.UpdateAsync(employeeId, id, From, To, Kind, cancellationToken);
        if (result.Error == AbsenceErrors.NotFound)
        {
            return NotFound();
        }

        if (result.IsFailure)
        {
            return await ShowErrorAsync(employeeId, result.Error!, cancellationToken);
        }

        return RedirectToPage("Index", new { employeeId });
    }
}
