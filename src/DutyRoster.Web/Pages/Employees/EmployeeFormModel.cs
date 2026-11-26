using DutyRoster.Application.Qualifications;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Employees;
using DutyRoster.Web.Display;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Employees;

/// <summary>
/// The common input of the create and edit forms for employees: name and qualifications from the catalog.
/// </summary>
/// <param name="qualificationService">The qualification use cases, used to offer the catalog.</param>
public abstract class EmployeeFormModel(QualificationService qualificationService) : PageModel
{
    /// <summary>
    /// Gets or sets the entered name.
    /// </summary>
    [BindProperty]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the ids of the selected qualifications.
    /// </summary>
    [BindProperty]
    public IReadOnlyCollection<Guid> QualificationIds { get; set; } = [];

    /// <summary>
    /// Gets the qualification catalog to choose from, sorted by name.
    /// </summary>
    public IReadOnlyList<QualificationDto> Catalog { get; private set; } = [];

    /// <summary>
    /// Loads the qualification catalog for the selection.
    /// </summary>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A task that completes when the catalog is loaded.</returns>
    protected async Task LoadCatalogAsync(CancellationToken cancellationToken)
    {
        Catalog = await qualificationService.ListAsync(cancellationToken);
    }

    /// <summary>
    /// Shows the form again with a German error message at the field the error refers to.
    /// </summary>
    /// <param name="error">The error returned by the use case.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page with the error message.</returns>
    protected async Task<IActionResult> ShowErrorAsync(DomainError error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(error);

        var field = error == EmployeeErrors.QualificationNotFound ? nameof(QualificationIds) : nameof(Name);
        ModelState.AddModelError(field, ErrorTexts.For(error));
        await LoadCatalogAsync(cancellationToken);
        return Page();
    }
}
