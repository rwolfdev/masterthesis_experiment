using DutyRoster.Application.Approval;
using DutyRoster.Application.Scheduling;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Web.Display;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DutyRoster.Web.Pages.Schedule;

/// <summary>
/// The week view: shows one ISO week with its rule violations, understaffing and approval status, navigates
/// between weeks, assigns or removes work shifts and the on-call duty, approves the plan and sets whether missing
/// qualifications are allowed (US-5 to US-8, US-14, US-15, US-17, US-18).
/// </summary>
/// <param name="service">The week schedule use cases.</param>
/// <param name="approval">The approval use case.</param>
public sealed class WeekModel(WeekScheduleService service, ApprovalService approval) : PageModel
{
    /// <summary>
    /// Gets the shown week schedule.
    /// </summary>
    public WeekScheduleDto Schedule { get; private set; } = null!;

    /// <summary>
    /// Gets or sets a German error message of the last action, shown once after the redirect.
    /// </summary>
    [TempData]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets a German error message for a requested week that does not exist.
    /// </summary>
    public string? InvalidWeekMessage { get; private set; }

    /// <summary>
    /// Shows the requested week. Without year and week, redirects to the current week; an invalid week shows
    /// the current week with a German error message.
    /// </summary>
    /// <param name="year">The ISO year, from the route or the week selection form.</param>
    /// <param name="week">The week number, from the route or the week selection form.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>The page or a redirect to the canonical address of the week.</returns>
    public async Task<IActionResult> OnGetAsync(int? year, int? week, CancellationToken cancellationToken)
    {
        if (year is null && week is null)
        {
            return RedirectToWeek(service.GetCurrentWeek());
        }

        var requested = IsoWeek.Create(year ?? 0, week ?? 0);
        if (requested.IsFailure)
        {
            InvalidWeekMessage = ErrorTexts.For(requested.Error!);
            Schedule = await service.GetWeekAsync(service.GetCurrentWeek(), cancellationToken);
            return Page();
        }

        // The week selection form sends a query string; the route form is the bookmarkable address.
        if (Request.Query.ContainsKey(nameof(year)))
        {
            return RedirectToWeek(requested.Value);
        }

        Schedule = await service.GetWeekAsync(requested.Value, cancellationToken);
        return Page();
    }

    /// <summary>
    /// Assigns an employee to a work shift on a day and shows the week again.
    /// </summary>
    /// <param name="year">The ISO year of the shown week.</param>
    /// <param name="week">The week number of the shown week.</param>
    /// <param name="employeeId">The selected employee.</param>
    /// <param name="shiftTypeId">The work shift type of the cell.</param>
    /// <param name="date">The day of the cell.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the shown week.</returns>
    public async Task<IActionResult> OnPostAssignAsync(
        int year, int week, Guid employeeId, Guid shiftTypeId, DateOnly date, CancellationToken cancellationToken)
    {
        var result = await service.AssignAsync(employeeId, shiftTypeId, date, cancellationToken);
        return RedirectAfter(result, year, week);
    }

    /// <summary>
    /// Assigns an employee to the on-call duty of a day and shows the week again (US-6).
    /// </summary>
    /// <param name="year">The ISO year of the shown week.</param>
    /// <param name="week">The week number of the shown week.</param>
    /// <param name="employeeId">The selected employee.</param>
    /// <param name="date">The day of the cell.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the shown week.</returns>
    public async Task<IActionResult> OnPostAssignOnCallAsync(
        int year, int week, Guid employeeId, DateOnly date, CancellationToken cancellationToken)
    {
        var result = await service.AssignOnCallAsync(employeeId, date, cancellationToken);
        return RedirectAfter(result, year, week);
    }

    /// <summary>
    /// Removes an assignment of a work shift or of the on-call duty and shows the week again.
    /// </summary>
    /// <param name="year">The ISO year of the shown week.</param>
    /// <param name="week">The week number of the shown week.</param>
    /// <param name="assignmentId">The assignment to remove.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the shown week.</returns>
    public async Task<IActionResult> OnPostRemoveAsync(int year, int week, Guid assignmentId, CancellationToken cancellationToken)
    {
        var result = await service.RemoveAsync(assignmentId, cancellationToken);
        return RedirectAfter(result, year, week);
    }

    /// <summary>
    /// Approves the plan of the shown week and shows the week again; if the plan has violations, the reason is
    /// shown instead (US-15 AK 2).
    /// </summary>
    /// <param name="year">The ISO year of the shown week.</param>
    /// <param name="week">The week number of the shown week.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the shown week.</returns>
    public async Task<IActionResult> OnPostApproveAsync(int year, int week, CancellationToken cancellationToken)
    {
        var requested = IsoWeek.Create(year, week);
        var result = requested.IsSuccess
            ? await approval.ApproveAsync(requested.Value, cancellationToken)
            : requested;
        return RedirectAfter(result, year, week);
    }

    /// <summary>
    /// Sets or clears the setting "allow missing qualifications" of the shown week and shows the week again
    /// (US-18 AK 5). Clearing it can revoke the approval (CR-8).
    /// </summary>
    /// <param name="year">The ISO year of the shown week.</param>
    /// <param name="week">The week number of the shown week.</param>
    /// <param name="allowed">Whether missing qualifications are allowed.</param>
    /// <param name="cancellationToken">A token that is canceled when the request is aborted.</param>
    /// <returns>A redirect to the shown week.</returns>
    public async Task<IActionResult> OnPostAllowQualificationShortfallAsync(
        int year, int week, bool allowed, CancellationToken cancellationToken)
    {
        var requested = IsoWeek.Create(year, week);
        if (requested.IsSuccess)
        {
            await service.SetQualificationShortfallAllowedAsync(requested.Value, allowed, cancellationToken);
        }

        return RedirectAfter(requested, year, week);
    }

    private RedirectToPageResult RedirectAfter(Result result, int year, int week)
    {
        if (result.IsFailure)
        {
            ErrorMessage = ErrorTexts.For(result.Error!);
        }

        return RedirectToPage(new { year, week });
    }

    private RedirectToPageResult RedirectToWeek(IsoWeek week) =>
        RedirectToPage(new { year = week.Year, week = week.Number });
}
