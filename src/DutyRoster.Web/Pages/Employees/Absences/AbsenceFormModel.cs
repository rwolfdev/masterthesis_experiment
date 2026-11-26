using DutyRoster.Application.Employees;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Common;
using DutyRoster.Web.Display;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Employees.Absences;

/// <summary>
/// The common input of the create and edit forms for absences of one employee.
/// </summary>
/// <param name="employeeService">The employee use cases, used to show the name of the employee.</param>
public abstract class AbsenceFormModel(EmployeeService employeeService) : PageModel
{
    /// <summary>
    /// Gets or sets the entered first day.
    /// </summary>
    [BindProperty]
    public DateOnly? From { get; set; }

    /// <summary>
    /// Gets or sets the entered last day.
    /// </summary>
    [BindProperty]
    public DateOnly? To { get; set; }

    /// <summary>
    /// Gets or sets the selected kind.
    /// </summary>
    [BindProperty]
    public AbsenceKind? Kind { get; set; }

    /// <summary>
    /// Gets the id of the employee from the route.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Gets the name of the employee.
    /// </summary>
    public string EmployeeName { get; private set; } = string.Empty;

    /// <summary>
    /// Loads the employee the absence belongs to.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns><see langword="true"/> if the employee exists; otherwise <see langword="false"/>.</returns>
    protected async Task<bool> LoadEmployeeAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var employee = await employeeService.GetAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            return false;
        }

        EmployeeId = employee.Id;
        EmployeeName = employee.Name;
        return true;
    }

    /// <summary>
    /// Discards the framework's English binding errors for unparsable input. The affected value stays empty,
    /// so the use case reports the German domain error for the field instead.
    /// </summary>
    protected void DiscardBindingErrors() => ModelState.Clear();

    /// <summary>
    /// Shows the form again with a German error message at the field the error refers to.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="error">The error returned by the use case.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page with the error message, or 404 if the employee does not exist.</returns>
    protected async Task<IActionResult> ShowErrorAsync(Guid employeeId, DomainError error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (!await LoadEmployeeAsync(employeeId, cancellationToken))
        {
            return NotFound();
        }

        ModelState.AddModelError(FieldOf(error), ErrorTexts.For(error));
        return Page();
    }

    private static string FieldOf(DomainError error)
    {
        if (error == AbsenceErrors.FromRequired)
        {
            return nameof(From);
        }

        return error == AbsenceErrors.KindRequired ? nameof(Kind) : nameof(To);
    }
}
