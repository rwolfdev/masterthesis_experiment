using DutyRoster.Application.Qualifications;
using DutyRoster.Domain.Qualifications;
using DutyRoster.Web.Display;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Qualifications;

/// <summary>
/// Renames a qualification.
/// </summary>
/// <param name="service">The qualification use cases.</param>
public sealed class EditModel(QualificationService service) : PageModel
{
    /// <summary>
    /// Gets or sets the entered name.
    /// </summary>
    [BindProperty]
    public string? Name { get; set; }

    /// <summary>
    /// Shows the form with the current name.
    /// </summary>
    /// <param name="id">The id of the qualification.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page, or 404 if the qualification does not exist.</returns>
    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var qualification = await service.GetAsync(id, cancellationToken);
        if (qualification is null)
        {
            return NotFound();
        }

        Name = qualification.Name;
        return Page();
    }

    /// <summary>
    /// Renames the qualification and returns to the list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="id">The id of the qualification.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, the page with the error message, or 404 if the qualification does not exist.</returns>
    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.RenameAsync(id, Name, cancellationToken);
        if (result.Error == QualificationErrors.NotFound)
        {
            return NotFound();
        }

        if (result.IsFailure)
        {
            ModelState.AddModelError(nameof(Name), ErrorTexts.For(result.Error!));
            return Page();
        }

        return RedirectToPage("Index");
    }
}
