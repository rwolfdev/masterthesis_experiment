using DutyRoster.Application.Employees;
using DutyRoster.Application.Qualifications;
using Microsoft.AspNetCore.Mvc;

namespace DutyRoster.Web.Pages.Employees;

/// <summary>
/// Creates an employee with name and qualifications.
/// </summary>
/// <param name="employeeService">The employee use cases.</param>
/// <param name="qualificationService">The qualification use cases, used to offer the catalog.</param>
public sealed class CreateModel(EmployeeService employeeService, QualificationService qualificationService)
    : EmployeeFormModel(qualificationService)
{
    /// <summary>
    /// Shows the empty form.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A task that completes when the catalog is loaded.</returns>
    public Task OnGetAsync(CancellationToken cancellationToken) => LoadCatalogAsync(cancellationToken);

    /// <summary>
    /// Creates the employee and returns to the list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, or the page with the error message.</returns>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await employeeService.CreateAsync(Name, QualificationIds, cancellationToken);
        if (result.IsFailure)
        {
            return await ShowErrorAsync(result.Error!, cancellationToken);
        }

        return RedirectToPage("Index");
    }
}
