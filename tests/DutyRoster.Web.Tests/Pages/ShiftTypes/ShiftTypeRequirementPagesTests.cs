using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.ShiftTypes;

public sealed partial class ShiftTypeRequirementPagesTests : IDisposable
{
    private readonly TestApplication _application = new();

    [Fact]
    public async Task GetCreate_WithQualifications_OffersEachQualificationWithMinimumCount()
    {
        using var client = _application.CreateClient();
        await CreateQualificationsAsync(client, "Arzt", "Notfall");

        var html = await TestApplication.GetHtmlAsync(client, "/ShiftTypes/Create");

        Assert.Contains("Erforderliche Qualifikationen", html, StringComparison.Ordinal);
        Assert.Contains("Arzt", html, StringComparison.Ordinal);
        Assert.Contains("Notfall", html, StringComparison.Ordinal);
        Assert.Equal(2, MinimumCountFieldPattern().Count(html));
    }

    [Fact]
    public async Task GetCreate_NoQualifications_ShowsHintWithLink()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, "/ShiftTypes/Create");

        Assert.Contains("Es sind noch keine Qualifikationen vorhanden.", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Qualifications/Create\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_WithRequirement_ListShowsRequirement()
    {
        using var client = _application.CreateClient();
        var ids = await CreateQualificationsAsync(client, "Arzt", "Notfall");

        using var response = await PostAsync(client, "/ShiftTypes/Create", "3", (ids["Notfall"], true, "2"), (ids["Arzt"], false, "1"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var cell = RequirementCell(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"));
        Assert.Contains("Notfall × 2", cell, StringComparison.Ordinal);
        Assert.DoesNotContain("Arzt", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetIndex_WorkShiftWithoutRequirements_ShowsDash()
    {
        using var client = _application.CreateClient();
        (await PostAsync(client, "/ShiftTypes/Create", "3")).Dispose();

        var cell = RequirementCell(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"));

        Assert.Contains("–", cell, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("4", "Die Mindestanzahl einer Qualifikation darf den Personalbedarf nicht übersteigen.")]
    [InlineData("0", "Bitte geben Sie als Mindestanzahl je gewählter Qualifikation eine ganze Zahl ab 1 ein.")]
    [InlineData("abc", "Bitte geben Sie als Mindestanzahl je gewählter Qualifikation eine ganze Zahl ab 1 ein.")]
    [InlineData("", "Bitte geben Sie als Mindestanzahl je gewählter Qualifikation eine ganze Zahl ab 1 ein.")]
    public async Task PostCreate_InvalidMinimumCount_ShowsGermanErrorKeepsInputAndStoresNothing(
        string minimumCount, string expectedMessage)
    {
        using var client = _application.CreateClient();
        var ids = await CreateQualificationsAsync(client, "Arzt");

        using var response = await PostAsync(client, "/ShiftTypes/Create", "3", (ids["Arzt"], true, minimumCount));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await TestApplication.ReadHtmlAsync(response);
        Assert.Contains(expectedMessage, html, StringComparison.Ordinal);
        Assert.DoesNotContain("is not valid", html, StringComparison.Ordinal);
        Assert.Matches(CheckedBoxPattern(), html);
        var list = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");
        Assert.DoesNotContain("<td>Frühdienst</td>", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_UnknownQualification_ShowsGermanError()
    {
        using var client = _application.CreateClient();

        using var response = await PostAsync(client, "/ShiftTypes/Create", "3", (Guid.NewGuid().ToString(), true, "1"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Mindestens eine der gewählten Qualifikationen ist nicht vorhanden.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_StoredRequirement_IsPreselectedWithMinimumCount()
    {
        using var client = _application.CreateClient();
        var ids = await CreateQualificationsAsync(client, "Arzt");
        (await PostAsync(client, "/ShiftTypes/Create", "3", (ids["Arzt"], true, "2"))).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, await EditPathAsync(client));

        Assert.Matches(CheckedBoxPattern(), html);
        Assert.Contains("name=\"Requirements[0].MinimumCount\" value=\"2\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_RequirementUnselected_ListShowsNoRequirement()
    {
        using var client = _application.CreateClient();
        var ids = await CreateQualificationsAsync(client, "Arzt");
        (await PostAsync(client, "/ShiftTypes/Create", "3", (ids["Arzt"], true, "2"))).Dispose();

        using var response = await PostAsync(client, await EditPathAsync(client), "3", (ids["Arzt"], false, "2"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var cell = RequirementCell(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"));
        Assert.DoesNotContain("Arzt", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_RequiredStaffBelowRequirement_ShowsGermanErrorAndKeepsData()
    {
        using var client = _application.CreateClient();
        var ids = await CreateQualificationsAsync(client, "Arzt");
        (await PostAsync(client, "/ShiftTypes/Create", "3", (ids["Arzt"], true, "3"))).Dispose();

        using var response = await PostAsync(client, await EditPathAsync(client), "2", (ids["Arzt"], true, "3"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Die Mindestanzahl einer Qualifikation darf den Personalbedarf nicht übersteigen.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
        var cell = RequirementCell(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"));
        Assert.Contains("Arzt × 3", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetIndex_RenamedQualification_ShowsNewName()
    {
        using var client = _application.CreateClient();
        var ids = await CreateQualificationsAsync(client, "Arzt");
        (await PostAsync(client, "/ShiftTypes/Create", "3", (ids["Arzt"], true, "1"))).Dispose();

        (await TestApplication.PostFormAsync(
            client, $"/Qualifications/Edit/{ids["Arzt"]}", new Dictionary<string, string> { ["Name"] = "Notarzt" })).Dispose();

        var cell = RequirementCell(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"));
        Assert.Contains("Notarzt × 1", cell, StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    private static Task<HttpResponseMessage> PostAsync(
        HttpClient client, string path, string requiredStaff, params (string Id, bool IsRequired, string MinimumCount)[] requirements)
    {
        var fields = new Dictionary<string, string>
        {
            ["Name"] = "Frühdienst",
            ["Start"] = "06:00",
            ["End"] = "14:00",
            ["RequiredStaff"] = requiredStaff,
        };
        for (var index = 0; index < requirements.Length; index++)
        {
            fields[$"Requirements[{index}].QualificationId"] = requirements[index].Id;
            fields[$"Requirements[{index}].MinimumCount"] = requirements[index].MinimumCount;
            if (requirements[index].IsRequired)
            {
                fields[$"Requirements[{index}].IsRequired"] = "true";
            }
        }

        return TestApplication.PostFormAsync(client, path, fields);
    }

    private static async Task<Dictionary<string, string>> CreateQualificationsAsync(HttpClient client, params string[] names)
    {
        foreach (var name in names)
        {
            (await TestApplication.PostFormAsync(
                client, "/Qualifications/Create", new Dictionary<string, string> { ["Name"] = name })).Dispose();
        }

        var html = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        return QualificationRowPattern().Matches(html)
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["id"].Value);
    }

    private static async Task<string> EditPathAsync(HttpClient client)
    {
        var html = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");
        return EditLinkPattern().Match(html).Groups["path"].Value;
    }

    private static string RequirementCell(string html) =>
        RequirementCellPattern().Match(html).Groups["cell"].Value;

    [GeneratedRegex("name=\"Requirements\\[\\d+\\]\\.MinimumCount\"")]
    private static partial Regex MinimumCountFieldPattern();

    [GeneratedRegex("name=\"Requirements\\[0\\]\\.IsRequired\" value=\"true\"\\s+checked=\"checked\"")]
    private static partial Regex CheckedBoxPattern();

    [GeneratedRegex("<td data-requirements>(?<cell>.*?)</td>", RegexOptions.Singleline)]
    private static partial Regex RequirementCellPattern();

    [GeneratedRegex("<td>(?<name>[^<]+)</td>\\s*<td[^>]*>\\s*<a[^>]*href=\"/Qualifications/Edit/(?<id>[^\"]+)\"", RegexOptions.Singleline)]
    private static partial Regex QualificationRowPattern();

    [GeneratedRegex("href=\"(?<path>/ShiftTypes/Edit/[^\"]+)\"")]
    private static partial Regex EditLinkPattern();
}
