using DutyRoster.Domain.Common;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Web.Display;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.ShiftTypes;

/// <summary>
/// The common input of the create and edit forms for work shift types.
/// </summary>
public abstract class ShiftTypeFormModel : PageModel
{
    /// <summary>
    /// Gets or sets the entered name.
    /// </summary>
    [BindProperty]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the entered start time.
    /// </summary>
    [BindProperty]
    public TimeOnly? Start { get; set; }

    /// <summary>
    /// Gets or sets the entered end time.
    /// </summary>
    [BindProperty]
    public TimeOnly? End { get; set; }

    /// <summary>
    /// Gets or sets the entered required staff.
    /// </summary>
    [BindProperty]
    public int? RequiredStaff { get; set; }

    /// <summary>
    /// Discards the framework's English binding errors for unparsable input such as <c>1,5</c>. The affected value
    /// stays empty, so the use case reports the German domain error for the field instead.
    /// </summary>
    protected void DiscardBindingErrors() => ModelState.Clear();

    /// <summary>
    /// Shows the form again with a German error message at the field the error refers to.
    /// </summary>
    /// <param name="error">The error returned by the use case.</param>
    /// <returns>The page with the error message.</returns>
    protected IActionResult ShowError(DomainError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        ModelState.AddModelError(FieldOf(error), ErrorTexts.For(error));
        return Page();
    }

    private static string FieldOf(DomainError error)
    {
        if (error == ShiftTypeErrors.StartRequired)
        {
            return nameof(Start);
        }

        if (error == ShiftTypeErrors.EndRequired || error == ShiftTypeErrors.StartEqualsEnd)
        {
            return nameof(End);
        }

        return error == ShiftTypeErrors.RequiredStaffInvalid ? nameof(RequiredStaff) : nameof(Name);
    }
}
