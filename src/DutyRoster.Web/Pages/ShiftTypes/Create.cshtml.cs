using DutyRoster.Application.Qualifications;
using DutyRoster.Application.ShiftTypes;
using Microsoft.AspNetCore.Mvc;

namespace DutyRoster.Web.Pages.ShiftTypes;

/// <summary>
/// Creates a work shift type with its qualification requirements.
/// </summary>
/// <param name="service">The shift type use cases.</param>
/// <param name="qualificationService">The qualification use cases, used to offer the catalog.</param>
public sealed class CreateModel(ShiftTypeService service, QualificationService qualificationService)
    : ShiftTypeFormModel(qualificationService)
{
    /// <summary>
    /// Shows the empty form with one entry per catalog qualification.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A task that completes when the form is prepared.</returns>
    public Task OnGetAsync(CancellationToken cancellationToken) => LoadRequirementsAsync([], cancellationToken);

    /// <summary>
    /// Creates the shift type and returns to the list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, or the page with the error message.</returns>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        DiscardBindingErrors();
        var result = await service.CreateAsync(Name, Start, End, RequiredStaff, SelectedRequirements(), cancellationToken);
        if (result.IsFailure)
        {
            return await ShowErrorAsync(result.Error!, cancellationToken);
        }

        return RedirectToPage("Index");
    }
}
