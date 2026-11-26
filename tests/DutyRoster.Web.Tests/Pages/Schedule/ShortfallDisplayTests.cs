namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests the display of understaffing in the week view (US-14).
/// </summary>
public sealed class ShortfallDisplayTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";

    private readonly TestApplication _application = new();

    [Fact]
    public async Task GetWeek_TwoOfThreeAssigned_ShowsShortfallWithActualAndRequiredAsWarning()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await CreateShiftTypeAsync(client, "Frühdienst", requiredStaff: 3);
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var paulId = await WeekPageTests.CreateEmployeeAsync(client, "Paul Otto");
        (await WeekPageTests.AssignAsync(client, Week48, annaId, shiftTypeId, "2026-11-25")).Dispose();
        (await WeekPageTests.AssignAsync(client, Week48, paulId, shiftTypeId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        var cell = WeekPageTests.Cell(html, shiftTypeId, "2026-11-25");
        Assert.Contains("badge-warning", cell, StringComparison.Ordinal);
        Assert.Contains("▽ Unterbesetzt: 2 von 3", cell, StringComparison.Ordinal);
        Assert.DoesNotContain("⚠", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_DayWithoutAssignment_ShowsShortfallForEachDay()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await CreateShiftTypeAsync(client, "Frühdienst", requiredStaff: 1);

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        foreach (var day in Enumerable.Range(23, 7))
        {
            Assert.Contains("Unterbesetzt: 0 von 1", WeekPageTests.Cell(html, shiftTypeId, $"2026-11-{day}"), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task GetWeek_AssignedAtLeastRequired_ShowsNoShortfall()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await CreateShiftTypeAsync(client, "Frühdienst", requiredStaff: 1);
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var paulId = await WeekPageTests.CreateEmployeeAsync(client, "Paul Otto");
        (await WeekPageTests.AssignAsync(client, Week48, annaId, shiftTypeId, "2026-11-24")).Dispose();
        (await WeekPageTests.AssignAsync(client, Week48, annaId, shiftTypeId, "2026-11-25")).Dispose();
        (await WeekPageTests.AssignAsync(client, Week48, paulId, shiftTypeId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.DoesNotContain("data-shortfall", WeekPageTests.Cell(html, shiftTypeId, "2026-11-24"), StringComparison.Ordinal);
        Assert.DoesNotContain("data-shortfall", WeekPageTests.Cell(html, shiftTypeId, "2026-11-25"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_NoOnCall_ShowsNoShortfallInOnCallRow()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.DoesNotContain("data-shortfall", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_OnlyShortfall_IsNotCountedAsViolation()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await CreateShiftTypeAsync(client, "Frühdienst", requiredStaff: 2);
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, annaId, shiftTypeId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        // Only the seven on-call gaps are violations; the understaffing of the work shift is not.
        Assert.Contains("Regelverstöße in dieser Woche: 7", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<td>Unterbesetzt", html, StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    private static async Task<string> CreateShiftTypeAsync(HttpClient client, string name, int requiredStaff)
    {
        var shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, name, "06:00", "14:00");
        if (requiredStaff != 1)
        {
            (await TestApplication.PostFormAsync(client, $"/ShiftTypes/Edit/{shiftTypeId}", new Dictionary<string, string>
            {
                ["Name"] = name,
                ["Start"] = "06:00",
                ["End"] = "14:00",
                ["RequiredStaff"] = requiredStaff.ToString(System.Globalization.CultureInfo.InvariantCulture),
            })).Dispose();
        }

        return shiftTypeId;
    }
}
