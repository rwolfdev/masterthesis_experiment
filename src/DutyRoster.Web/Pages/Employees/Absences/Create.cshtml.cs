using DutyRoster.Application.Absences;
using DutyRoster.Application.Employees;
using DutyRoster.Domain.Employees;
using Microsoft.AspNetCore.Mvc;

namespace DutyRoster.Web.Pages.Employees.Absences;

/// <summary>
/// Creates an absence of an employee.
/// </summary>
/// <param name="absenceService">The absence use cases.</param>
/// <param name="employeeService">The employee use cases, used to show the name of the employee.</param>
public sealed class CreateModel(AbsenceService absenceService, EmployeeService employeeService)
    : AbsenceFormModel(employeeService)
{
    /// <summary>
    /// Shows the empty form.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page, or 404 if the employee does not exist.</returns>
    public async Task<IActionResult> OnGetAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await LoadEmployeeAsync(employeeId, cancellationToken) ? Page() : NotFound();

    /// <summary>
    /// Creates the absence and returns to the absence list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the absence list, the page with the error message, or 404 if the employee does not exist.</returns>
    public async Task<IActionResult> OnPostAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        DiscardBindingErrors();
        var result = await absenceService.CreateAsync(employeeId, From, To, Kind, cancellationToken);
        if (result.Error == EmployeeErrors.NotFound)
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
