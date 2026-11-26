using DutyRoster.Application.Employees;
using DutyRoster.Application.Qualifications;
using DutyRoster.Domain.Employees;
using Microsoft.AspNetCore.Mvc;

namespace DutyRoster.Web.Pages.Employees;

/// <summary>
/// Changes the name and the qualifications of an employee.
/// </summary>
/// <param name="employeeService">The employee use cases.</param>
/// <param name="qualificationService">The qualification use cases, used to offer the catalog.</param>
public sealed class EditModel(EmployeeService employeeService, QualificationService qualificationService)
    : EmployeeFormModel(qualificationService)
{
    /// <summary>
    /// Shows the form with the current data.
    /// </summary>
    /// <param name="id">The id of the employee.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page, or 404 if the employee does not exist.</returns>
    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var employee = await employeeService.GetAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        Name = employee.Name;
        QualificationIds = employee.Qualifications.Select(qualification => qualification.Id).ToList();
        await LoadCatalogAsync(cancellationToken);
        return Page();
    }

    /// <summary>
    /// Saves the changes and returns to the list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="id">The id of the employee.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, the page with the error message, or 404 if the employee does not exist.</returns>
    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await employeeService.UpdateAsync(id, Name, QualificationIds, cancellationToken);
        if (result.Error == EmployeeErrors.NotFound)
        {
            return NotFound();
        }

        if (result.IsFailure)
        {
            return await ShowErrorAsync(result.Error!, cancellationToken);
        }

        return RedirectToPage("Index");
    }
}
