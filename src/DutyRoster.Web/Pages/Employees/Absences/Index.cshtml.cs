using DutyRoster.Application.Absences;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Employees.Absences;

/// <summary>
/// Lists the absences of an employee and deletes absences (US-7, K-8).
/// </summary>
/// <param name="service">The absence use cases.</param>
public sealed class IndexModel(AbsenceService service) : PageModel
{
    /// <summary>
    /// Gets the employee with the absences in chronological order.
    /// </summary>
    public EmployeeAbsencesDto EmployeeAbsences { get; private set; } = null!;

    /// <summary>
    /// Loads the absences of the employee.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page, or 404 if the employee does not exist.</returns>
    public async Task<IActionResult> OnGetAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var employeeAbsences = await service.ListForEmployeeAsync(employeeId, cancellationToken);
        if (employeeAbsences is null)
        {
            return NotFound();
        }

        EmployeeAbsences = employeeAbsences;
        return Page();
    }

    /// <summary>
    /// Deletes an absence and shows the list again.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="absenceId">The id of the absence.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, or 404 if the absence does not exist or belongs to another employee.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(Guid employeeId, Guid absenceId, CancellationToken cancellationToken)
    {
        var result = await service.DeleteAsync(employeeId, absenceId, cancellationToken);
        return result.IsFailure ? NotFound() : RedirectToPage(new { employeeId });
    }
}
