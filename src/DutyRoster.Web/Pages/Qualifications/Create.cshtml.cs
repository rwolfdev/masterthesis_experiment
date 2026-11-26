using DutyRoster.Application.Qualifications;
using DutyRoster.Web.Display;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Qualifications;

/// <summary>
/// Creates a qualification.
/// </summary>
/// <param name="service">The qualification use cases.</param>
public sealed class CreateModel(QualificationService service) : PageModel
{
    /// <summary>
    /// Gets or sets the entered name.
    /// </summary>
    [BindProperty]
    public string? Name { get; set; }

    /// <summary>
    /// Creates the qualification and returns to the list, or shows the form again with a German error message.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the list, or the page with the error message.</returns>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(Name, cancellationToken);
        if (result.IsFailure)
        {
            ModelState.AddModelError(nameof(Name), ErrorTexts.For(result.Error!));
            return Page();
        }

        return RedirectToPage("Index");
    }
}
