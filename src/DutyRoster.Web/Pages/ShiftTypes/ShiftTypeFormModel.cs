using DutyRoster.Application.Qualifications;
using DutyRoster.Application.ShiftTypes;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Web.Display;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.ShiftTypes;

/// <summary>
/// The common input of the create and edit forms for work shift types, including the qualification requirements
/// with one entry per catalog qualification (US-16).
/// </summary>
/// <param name="qualificationService">The qualification use cases, used to offer the catalog.</param>
public abstract class ShiftTypeFormModel(QualificationService qualificationService) : PageModel
{
    // A new requirement starts with the smallest valid minimum number.
    private const int DefaultMinimumCount = 1;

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
    /// Gets or sets the entered qualification requirements, one entry per catalog qualification.
    /// </summary>
    [BindProperty]
    public IList<RequirementInput> Requirements { get; set; } = [];

    /// <summary>
    /// Discards the framework's English binding errors for unparsable input such as <c>1,5</c>. The affected value
    /// stays empty, so the use case reports the German domain error for the field instead.
    /// </summary>
    protected void DiscardBindingErrors() => ModelState.Clear();

    /// <summary>
    /// Gets the selected qualification requirements for the use case. A required qualification without a readable
    /// minimum number is passed with zero, so the use case reports the German domain error.
    /// </summary>
    /// <returns>The selected requirements.</returns>
    protected IReadOnlyCollection<QualificationRequirement> SelectedRequirements() =>
        Requirements
            .Where(input => input.IsRequired)
            .Select(input => new QualificationRequirement(input.QualificationId, input.MinimumCount ?? 0))
            .ToList();

    /// <summary>
    /// Fills <see cref="Requirements"/> with one entry per catalog qualification, taking the values from the given
    /// requirements of a stored shift type.
    /// </summary>
    /// <param name="stored">The stored requirements of the shift type; empty for a new shift type.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A task that completes when the entries are filled.</returns>
    protected async Task LoadRequirementsAsync(
        IReadOnlyList<QualificationRequirementDto> stored, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stored);

        await FillRequirementsAsync(
            qualificationId =>
            {
                var requirement = stored.FirstOrDefault(item => item.QualificationId == qualificationId);
                return requirement is null ? (false, DefaultMinimumCount) : (true, requirement.MinimumCount);
            },
            cancellationToken);
    }

    /// <summary>
    /// Shows the form again with a German error message at the field the error refers to. The entered requirements
    /// are kept; names are taken from the catalog again.
    /// </summary>
    /// <param name="error">The error returned by the use case.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page with the error message.</returns>
    protected async Task<IActionResult> ShowErrorAsync(DomainError error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(error);

        var entered = Requirements;
        await FillRequirementsAsync(
            qualificationId =>
            {
                var input = entered.FirstOrDefault(item => item.QualificationId == qualificationId);
                return input is null ? (false, DefaultMinimumCount) : (input.IsRequired, input.MinimumCount);
            },
            cancellationToken);

        ModelState.AddModelError(FieldOf(error), ErrorTexts.For(error));
        return Page();
    }

    private async Task FillRequirementsAsync(
        Func<Guid, (bool IsRequired, int? MinimumCount)> valuesOf, CancellationToken cancellationToken)
    {
        // Names always come from the catalog, never from the posted form.
        var catalog = await qualificationService.ListAsync(cancellationToken);
        Requirements = catalog
            .Select(qualification =>
            {
                var (isRequired, minimumCount) = valuesOf(qualification.Id);
                return new RequirementInput
                {
                    QualificationId = qualification.Id,
                    QualificationName = qualification.Name,
                    IsRequired = isRequired,
                    MinimumCount = minimumCount,
                };
            })
            .ToList();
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

        if (error == ShiftTypeErrors.RequiredStaffInvalid)
        {
            return nameof(RequiredStaff);
        }

        return IsRequirementError(error) ? nameof(Requirements) : nameof(Name);
    }

    private static bool IsRequirementError(DomainError error) =>
        error == ShiftTypeErrors.RequirementMinimumCountInvalid
        || error == ShiftTypeErrors.RequirementExceedsRequiredStaff
        || error == ShiftTypeErrors.RequirementDuplicate
        || error == ShiftTypeErrors.RequirementQualificationNotFound;
}
