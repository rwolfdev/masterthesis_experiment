using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.Employees;

public sealed partial class EmployeePagesTests : IDisposable
{
    private readonly TestApplication _application = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetIndex_NoEmployees_ShowsEmptyListAndCreateLink()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, "/Employees");

        Assert.Contains("Es sind noch keine Mitarbeitenden vorhanden.", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Employees/Create\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetCreate_NoQualifications_ShowsHintToCreateQualification()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, "/Employees/Create");

        Assert.Contains("Es sind noch keine Qualifikationen vorhanden.", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Qualifications/Create\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_NameAndQualifications_RedirectsToListShowingEmployeeWithQualifications()
    {
        using var client = _application.CreateClient();
        var qualifications = await CreateQualificationsAsync(client, "Erste Hilfe", "Staplerschein", "Atemschutz");

        using var response = await PostEmployeeAsync(
            client, "/Employees/Create", "Anna Berger", qualifications["Erste Hilfe"], qualifications["Staplerschein"]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Employees", response.Headers.Location?.OriginalString);
        var row = await GetRowAsync(client, "Anna Berger");
        Assert.Contains(">Erste Hilfe</li>", row, StringComparison.Ordinal);
        Assert.Contains(">Staplerschein</li>", row, StringComparison.Ordinal);
        Assert.DoesNotContain("Atemschutz", row, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_NoQualifications_ListShowsEmployeeWithoutQualifications()
    {
        using var client = _application.CreateClient();

        (await PostEmployeeAsync(client, "/Employees/Create", "Anna Berger")).Dispose();

        var row = await GetRowAsync(client, "Anna Berger");
        Assert.Contains("keine", row, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PostCreate_MissingName_ShowsGermanErrorAndStoresNothing(string name)
    {
        using var client = _application.CreateClient();
        var qualifications = await CreateQualificationsAsync(client, "Erste Hilfe");

        using var response = await PostEmployeeAsync(client, "/Employees/Create", name, qualifications["Erste Hilfe"]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await TestApplication.ReadHtmlAsync(response);
        Assert.Contains("Bitte geben Sie einen Namen ein.", html, StringComparison.Ordinal);
        Assert.Contains("Erste Hilfe", html, StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/Employees");
        Assert.Contains("Es sind noch keine Mitarbeitenden vorhanden.", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_UnknownQualification_ShowsGermanErrorAndStoresNothing()
    {
        using var client = _application.CreateClient();

        using var response = await PostEmployeeAsync(client, "/Employees/Create", "Anna Berger", Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Mindestens eine ausgewählte Qualifikation ist nicht vorhanden.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/Employees");
        Assert.Contains("Es sind noch keine Mitarbeitenden vorhanden.", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_ExistingEmployee_ShowsNameAndCheckedQualifications()
    {
        using var client = _application.CreateClient();
        var qualifications = await CreateQualificationsAsync(client, "Erste Hilfe", "Staplerschein");
        (await PostEmployeeAsync(client, "/Employees/Create", "Anna Berger", qualifications["Staplerschein"])).Dispose();
        var editPath = await GetEditPathAsync(client, "Anna Berger");

        var html = await TestApplication.GetHtmlAsync(client, editPath);

        Assert.Contains("value=\"Anna Berger\"", html, StringComparison.Ordinal);
        Assert.Equal(["Staplerschein"], CheckedQualifications(html));
    }

    [Fact]
    public async Task PostEdit_NewNameAndQualifications_RedirectsToListShowingChangedData()
    {
        using var client = _application.CreateClient();
        var qualifications = await CreateQualificationsAsync(client, "Erste Hilfe", "Staplerschein");
        (await PostEmployeeAsync(client, "/Employees/Create", "Anna Berger", qualifications["Erste Hilfe"])).Dispose();
        var editPath = await GetEditPathAsync(client, "Anna Berger");

        using var response = await PostEmployeeAsync(client, editPath, "Anna Schulz", qualifications["Staplerschein"]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var list = await TestApplication.GetHtmlAsync(client, "/Employees");
        Assert.DoesNotContain("<td>Anna Berger</td>", list, StringComparison.Ordinal);
        var row = await GetRowAsync(client, "Anna Schulz");
        Assert.Contains(">Staplerschein</li>", row, StringComparison.Ordinal);
        Assert.DoesNotContain("Erste Hilfe", row, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_MissingName_ShowsGermanErrorAndKeepsData()
    {
        using var client = _application.CreateClient();
        (await PostEmployeeAsync(client, "/Employees/Create", "Anna Berger")).Dispose();
        var editPath = await GetEditPathAsync(client, "Anna Berger");

        using var response = await PostEmployeeAsync(client, editPath, string.Empty);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Bitte geben Sie einen Namen ein.", await TestApplication.ReadHtmlAsync(response), StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/Employees");
        Assert.Contains("<td>Anna Berger</td>", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_UnknownId_ReturnsNotFound()
    {
        using var client = _application.CreateClient();

        using var response = await client.GetAsync(new Uri($"/Employees/Edit/{Guid.NewGuid()}", UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetIndex_RenamedQualification_ShowsNewQualificationName()
    {
        using var client = _application.CreateClient();
        var qualifications = await CreateQualificationsAsync(client, "Erste Hilfe");
        (await PostEmployeeAsync(client, "/Employees/Create", "Anna Berger", qualifications["Erste Hilfe"])).Dispose();

        (await TestApplication.PostFormAsync(
            client,
            $"/Qualifications/Edit/{qualifications["Erste Hilfe"]}",
            new Dictionary<string, string> { ["Name"] = "Ersthelfer" })).Dispose();

        var row = await GetRowAsync(client, "Anna Berger");
        Assert.Contains(">Ersthelfer</li>", row, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetIndex_WithEmployee_OffersNoDeleteFunction()
    {
        using var client = _application.CreateClient();
        (await PostEmployeeAsync(client, "/Employees/Create", "Anna Berger")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, "/Employees");

        Assert.DoesNotContain("Löschen", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Delete", html, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose() => _application.Dispose();

    /// <summary>
    /// Posts the employee form; unlike <see cref="TestApplication.PostFormAsync"/> it can send several
    /// values for the same field, as the qualification check boxes do.
    /// </summary>
    private static async Task<HttpResponseMessage> PostEmployeeAsync(
        HttpClient client, string formPath, string name, params string[] qualificationIds)
    {
        var form = await client.GetStringAsync(new Uri(formPath, UriKind.Relative), Token);
        var token = AntiforgeryTokenPattern().Match(form).Groups["token"].Value;
        var fields = new List<KeyValuePair<string, string>>
        {
            new("Name", name),
            new("__RequestVerificationToken", token),
        };
        fields.AddRange(qualificationIds.Select(id => new KeyValuePair<string, string>("QualificationIds", id)));
        using var content = new FormUrlEncodedContent(fields);
        return await client.PostAsync(new Uri(formPath, UriKind.Relative), content, Token);
    }

    private static async Task<Dictionary<string, string>> CreateQualificationsAsync(HttpClient client, params string[] names)
    {
        foreach (var name in names)
        {
            (await TestApplication.PostFormAsync(
                client, "/Qualifications/Create", new Dictionary<string, string> { ["Name"] = name })).Dispose();
        }

        var form = await TestApplication.GetHtmlAsync(client, "/Employees/Create");
        return QualificationChoicePattern().Matches(form)
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["id"].Value);
    }

    private static List<string> CheckedQualifications(string html) =>
        QualificationChoicePattern().Matches(html)
            .Where(match => match.Groups["checked"].Success)
            .Select(match => match.Groups["name"].Value)
            .ToList();

    private static async Task<string> GetRowAsync(HttpClient client, string employeeName)
    {
        var list = await TestApplication.GetHtmlAsync(client, "/Employees");
        return RowPattern().Matches(list).Single(match => match.Groups["name"].Value == employeeName).Value;
    }

    private static async Task<string> GetEditPathAsync(HttpClient client, string employeeName)
    {
        var list = await TestApplication.GetHtmlAsync(client, "/Employees");
        return RowPattern().Matches(list).Single(match => match.Groups["name"].Value == employeeName).Groups["path"].Value;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();

    [GeneratedRegex(
        "name=\"QualificationIds\"\\s+value=\"(?<id>[^\"]+)\"(?<checked>\\s+checked=\"checked\")?\\s*/>\\s*(?<name>[^<]+?)\\s*</label>")]
    private static partial Regex QualificationChoicePattern();

    [GeneratedRegex("<tr>\\s*<td>(?<name>[^<]+)</td>.*?href=\"(?<path>/Employees/Edit/[^\"]+)\".*?</tr>", RegexOptions.Singleline)]
    private static partial Regex RowPattern();
}
