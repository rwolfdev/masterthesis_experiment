using DutyRoster.Application.Qualifications;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Qualifications;

/// <summary>
/// Lists the qualification catalog. There is intentionally no delete function (K-10).
/// </summary>
/// <param name="service">The qualification use cases.</param>
public sealed class IndexModel(QualificationService service) : PageModel
{
    /// <summary>
    /// Gets the qualifications sorted by name.
    /// </summary>
    public IReadOnlyList<QualificationDto> Qualifications { get; private set; } = [];

    /// <summary>
    /// Loads the qualifications.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A task that completes when the list is loaded.</returns>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Qualifications = await service.ListAsync(cancellationToken);
    }
}
