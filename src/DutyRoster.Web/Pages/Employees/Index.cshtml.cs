using DutyRoster.Application.Employees;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Employees;

/// <summary>
/// Lists the employees with their qualifications. There is intentionally no delete function (K-10).
/// </summary>
/// <param name="service">The employee use cases.</param>
public sealed class IndexModel(EmployeeService service) : PageModel
{
    /// <summary>
    /// Gets the employees sorted by name.
    /// </summary>
    public IReadOnlyList<EmployeeDto> Employees { get; private set; } = [];

    /// <summary>
    /// Loads the employees.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A task that completes when the list is loaded.</returns>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Employees = await service.ListAsync(cancellationToken);
    }
}
