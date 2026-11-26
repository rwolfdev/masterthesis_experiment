using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.ShiftTypes;

public sealed partial class ShiftTypePagesTests : IDisposable
{
    private const string OnCallId = "00000000-0000-0000-0000-00000000ca11";

    private readonly TestApplication _application = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetIndex_FreshDatabase_ShowsOnCallAsAllDayWithoutEditLink()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");

        var row = Row(html, "Rufdienst");
        Assert.Contains("ganztägig", row, StringComparison.Ordinal);
        Assert.DoesNotContain("Bearbeiten", row, StringComparison.Ordinal);
        Assert.Contains("href=\"/ShiftTypes/Create\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_ValidValues_RedirectsToListShowingTimesDurationAndStaff()
    {
        using var client = _application.CreateClient();

        using var response = await CreateAsync(client, "Frühdienst", "06:00", "14:30", "3");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/ShiftTypes", response.Headers.Location?.OriginalString);
        var row = Row(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"), "Frühdienst");
        Assert.Contains("<td>06:00</td>", row, StringComparison.Ordinal);
        Assert.Contains("14:30", row, StringComparison.Ordinal);
        Assert.Contains("<td>8 h 30 min</td>", row, StringComparison.Ordinal);
        Assert.Contains("<td>3</td>", row, StringComparison.Ordinal);
        Assert.DoesNotContain("über Mitternacht", row, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_Start2200End0600_ListShowsShiftOverMidnightWithEightHours()
    {
        using var client = _application.CreateClient();

        (await CreateAsync(client, "Nachtdienst", "22:00", "06:00", "1")).Dispose();

        var row = Row(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"), "Nachtdienst");
        Assert.Contains("über Mitternacht", row, StringComparison.Ordinal);
        Assert.Contains("<td>8 h</td>", row, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "06:00", "14:00", "1", "Bitte geben Sie einen Namen ein.")]
    [InlineData("Frühdienst", "", "14:00", "1", "Bitte geben Sie einen Beginn ein.")]
    [InlineData("Frühdienst", "06:00", "", "1", "Bitte geben Sie ein Ende ein.")]
    [InlineData("Frühdienst", "06:00", "06:00", "1", "Beginn und Ende dürfen nicht gleich sein.")]
    [InlineData("Frühdienst", "06:00", "14:00", "0", "Bitte geben Sie als Personalbedarf eine ganze Zahl ab 1 ein.")]
    [InlineData("Frühdienst", "06:00", "14:00", "1,5", "Bitte geben Sie als Personalbedarf eine ganze Zahl ab 1 ein.")]
    [InlineData("Frühdienst", "06:00", "14:00", "abc", "Bitte geben Sie als Personalbedarf eine ganze Zahl ab 1 ein.")]
    [InlineData("Frühdienst", "06:00", "14:00", "", "Bitte geben Sie als Personalbedarf eine ganze Zahl ab 1 ein.")]
    public async Task PostCreate_InvalidInput_ShowsGermanErrorAndStoresNothing(
        string name, string start, string end, string requiredStaff, string expectedMessage)
    {
        using var client = _application.CreateClient();

        using var response = await CreateAsync(client, name, start, end, requiredStaff);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await TestApplication.ReadHtmlAsync(response);
        Assert.Contains(expectedMessage, html, StringComparison.Ordinal);
        Assert.DoesNotContain("is not valid", html, StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");
        Assert.DoesNotContain("<td>Frühdienst</td>", list, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("frühdienst")]
    [InlineData("RUFDIENST")]
    public async Task PostCreate_ExistingName_ShowsGermanError(string name)
    {
        using var client = _application.CreateClient();
        (await CreateAsync(client, "Frühdienst", "06:00", "14:00", "1")).Dispose();

        using var response = await CreateAsync(client, name, "06:00", "14:00", "1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Ein Schichttyp mit diesem Namen ist bereits vorhanden.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_ExistingShiftType_ShowsCurrentValues()
    {
        using var client = _application.CreateClient();
        var editPath = await CreateAndGetEditPathAsync(client, "Frühdienst", "06:00", "14:00", "3");

        var html = await TestApplication.GetHtmlAsync(client, editPath);

        Assert.Contains("value=\"Frühdienst\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"06:00\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"14:00\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"3\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_NewValues_RedirectsToListShowingChangedData()
    {
        using var client = _application.CreateClient();
        var editPath = await CreateAndGetEditPathAsync(client, "Frühdienst", "06:00", "14:00", "3");

        using var response = await PostAsync(client, editPath, "Nachtdienst", "22:00", "07:00", "2");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");
        Assert.DoesNotContain("<td>Frühdienst</td>", html, StringComparison.Ordinal);
        var row = Row(html, "Nachtdienst");
        Assert.Contains("<td>22:00</td>", row, StringComparison.Ordinal);
        Assert.Contains("<td>9 h</td>", row, StringComparison.Ordinal);
        Assert.Contains("<td>2</td>", row, StringComparison.Ordinal);
        Assert.Contains("über Mitternacht", row, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_InvalidStaff_ShowsGermanErrorAndKeepsData()
    {
        using var client = _application.CreateClient();
        var editPath = await CreateAndGetEditPathAsync(client, "Frühdienst", "06:00", "14:00", "3");

        using var response = await PostAsync(client, editPath, "Frühdienst", "06:00", "14:00", "0");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Bitte geben Sie als Personalbedarf eine ganze Zahl ab 1 ein.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
        var row = Row(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"), "Frühdienst");
        Assert.Contains("<td>3</td>", row, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_OnCall_ReturnsNotFound()
    {
        using var client = _application.CreateClient();

        using var response = await client.GetAsync(new Uri($"/ShiftTypes/Edit/{OnCallId}", UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostEdit_OnCall_ReturnsNotFoundAndKeepsOnCall()
    {
        using var client = _application.CreateClient();
        var editPath = await CreateAndGetEditPathAsync(client, "Frühdienst", "06:00", "14:00", "3");
        var form = await client.GetStringAsync(new Uri(editPath, UriKind.Relative), Token);
        var token = AntiforgeryTokenPattern().Match(form).Groups["token"].Value;
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Name"] = "Bereitschaft",
            ["Start"] = "06:00",
            ["End"] = "14:00",
            ["RequiredStaff"] = "1",
            ["__RequestVerificationToken"] = token,
        });

        using var response = await client.PostAsync(new Uri($"/ShiftTypes/Edit/{OnCallId}", UriKind.Relative), content, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");
        Assert.Contains("<td>Rufdienst</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_UnknownId_ReturnsNotFound()
    {
        using var client = _application.CreateClient();

        using var response = await client.GetAsync(new Uri($"/ShiftTypes/Edit/{Guid.NewGuid()}", UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetIndex_WithShiftTypes_OffersNoDeleteFunction()
    {
        using var client = _application.CreateClient();
        (await CreateAsync(client, "Frühdienst", "06:00", "14:00", "1")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");

        Assert.DoesNotContain("Löschen", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Delete", html, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose() => _application.Dispose();

    private static Task<HttpResponseMessage> CreateAsync(
        HttpClient client, string name, string start, string end, string requiredStaff) =>
        PostAsync(client, "/ShiftTypes/Create", name, start, end, requiredStaff);

    private static Task<HttpResponseMessage> PostAsync(
        HttpClient client, string path, string name, string start, string end, string requiredStaff) =>
        TestApplication.PostFormAsync(client, path, new Dictionary<string, string>
        {
            ["Name"] = name,
            ["Start"] = start,
            ["End"] = end,
            ["RequiredStaff"] = requiredStaff,
        });

    private static async Task<string> CreateAndGetEditPathAsync(
        HttpClient client, string name, string start, string end, string requiredStaff)
    {
        (await CreateAsync(client, name, start, end, requiredStaff)).Dispose();
        var row = Row(await TestApplication.GetHtmlAsync(client, "/ShiftTypes"), name);
        return EditLinkPattern().Match(row).Groups["path"].Value;
    }

    private static string Row(string html, string name) =>
        RowPattern().Matches(html).Single(match => match.Groups["name"].Value == name).Value;

    [GeneratedRegex("<tr>\\s*<td>(?<name>[^<]+)</td>.*?</tr>", RegexOptions.Singleline)]
    private static partial Regex RowPattern();

    [GeneratedRegex("href=\"(?<path>/ShiftTypes/Edit/[^\"]+)\"")]
    private static partial Regex EditLinkPattern();

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();
}
