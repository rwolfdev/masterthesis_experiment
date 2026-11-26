using DutyRoster.Application.ShiftTypes;
using Microsoft.AspNetCore.Mvc;

namespace DutyRoster.Web.Pages.ShiftTypes;

/// <summary>
/// Creates a work shift type.
/// </summary>
/// <param name="service">The shift type use cases.</param>
public sealed class CreateModel(ShiftTypeService service) : ShiftTypeFormModel
{
    /// <summary>
    /// Creates the shift type and returns to the list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, or the page with the error message.</returns>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        DiscardBindingErrors();
        var result = await service.CreateAsync(Name, Start, End, RequiredStaff, cancellationToken);
        if (result.IsFailure)
        {
            return ShowError(result.Error!);
        }

        return RedirectToPage("Index");
    }
}
