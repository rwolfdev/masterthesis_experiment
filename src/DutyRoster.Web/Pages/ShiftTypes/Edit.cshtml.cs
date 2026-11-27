using DutyRoster.Application.Qualifications;
using DutyRoster.Application.ShiftTypes;
using DutyRoster.Domain.ShiftTypes;
using Microsoft.AspNetCore.Mvc;

namespace DutyRoster.Web.Pages.ShiftTypes;

/// <summary>
/// Changes a work shift type including its qualification requirements. The on-call duty is not editable (AN-4);
/// its edit page does not exist.
/// </summary>
/// <param name="service">The shift type use cases.</param>
/// <param name="qualificationService">The qualification use cases, used to offer the catalog.</param>
public sealed class EditModel(ShiftTypeService service, QualificationService qualificationService)
    : ShiftTypeFormModel(qualificationService)
{
    /// <summary>
    /// Shows the form with the current values; the stored requirements are preselected (US-16 AK 2).
    /// </summary>
    /// <param name="id">The id of the shift type.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page, or 404 if the shift type does not exist or is the on-call duty.</returns>
    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var shiftType = await service.GetAsync(id, cancellationToken);
        if (shiftType is null || shiftType.IsOnCall)
        {
            return NotFound();
        }

        Name = shiftType.Name;
        Start = shiftType.Start;
        End = shiftType.End;
        RequiredStaff = shiftType.RequiredStaff;
        await LoadRequirementsAsync(shiftType.QualificationRequirements, cancellationToken);
        return Page();
    }

    /// <summary>
    /// Saves the changes and returns to the list, or shows the form again with a German error message.
    /// The posted requirements replace the stored ones.
    /// </summary>
    /// <param name="id">The id of the shift type.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, the page with the error message, or 404 if the shift type does not exist or is the on-call duty.</returns>
    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        DiscardBindingErrors();
        var result = await service.UpdateAsync(id, Name, Start, End, RequiredStaff, SelectedRequirements(), cancellationToken);
        if (result.Error == ShiftTypeErrors.NotFound || result.Error == ShiftTypeErrors.OnCallNotEditable)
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
