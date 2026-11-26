using DutyRoster.Application.ShiftTypes;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.ShiftTypes;

/// <summary>
/// Lists the shift types including the on-call duty. There is intentionally no delete function (K-10).
/// </summary>
/// <param name="service">The shift type use cases.</param>
public sealed class IndexModel(ShiftTypeService service) : PageModel
{
    /// <summary>
    /// Gets the shift types sorted by name.
    /// </summary>
    public IReadOnlyList<ShiftTypeDto> ShiftTypes { get; private set; } = [];

    /// <summary>
    /// Loads the shift types.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A task that completes when the list is loaded.</returns>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ShiftTypes = await service.ListAsync(cancellationToken);
    }
}
