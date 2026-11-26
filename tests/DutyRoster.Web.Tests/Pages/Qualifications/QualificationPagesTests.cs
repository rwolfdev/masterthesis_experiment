using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.Qualifications;

public sealed partial class QualificationPagesTests : IDisposable
{
    private readonly TestApplication _application = new();

    [Fact]
    public async Task GetIndex_NoQualifications_ShowsEmptyListAndCreateLink()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, "/Qualifications");

        Assert.Contains("Es sind noch keine Qualifikationen vorhanden.", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Qualifications/Create\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_ValidName_RedirectsToListShowingQualification()
    {
        using var client = _application.CreateClient();

        using var response = await CreateAsync(client, "Ärztliche Aufsicht");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Qualifications", response.Headers.Location?.OriginalString);
        var html = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        Assert.Contains("<td>Ärztliche Aufsicht</td>", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PostCreate_MissingName_ShowsGermanErrorAndStoresNothing(string name)
    {
        using var client = _application.CreateClient();

        using var response = await CreateAsync(client, name);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Bitte geben Sie einen Namen ein.", await TestApplication.ReadHtmlAsync(response), StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        Assert.Contains("Es sind noch keine Qualifikationen vorhanden.", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_ExistingName_ShowsGermanErrorAndStoresNothing()
    {
        using var client = _application.CreateClient();
        (await CreateAsync(client, "Erste Hilfe")).Dispose();

        using var response = await CreateAsync(client, "erste hilfe");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Eine Qualifikation mit diesem Namen ist bereits vorhanden.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        Assert.DoesNotContain("<td>erste hilfe</td>", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_ExistingQualification_ShowsCurrentName()
    {
        using var client = _application.CreateClient();
        var editPath = await CreateAndGetEditPathAsync(client, "Erste Hilfe");

        var html = await TestApplication.GetHtmlAsync(client, editPath);

        Assert.Contains("value=\"Erste Hilfe\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_NewName_RedirectsToListShowingNewName()
    {
        using var client = _application.CreateClient();
        var editPath = await CreateAndGetEditPathAsync(client, "Erste Hilfe");

        using var response = await RenameAsync(client, editPath, "Ersthelfer");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        Assert.Contains("<td>Ersthelfer</td>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<td>Erste Hilfe</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_MissingName_ShowsGermanErrorAndKeepsName()
    {
        using var client = _application.CreateClient();
        var editPath = await CreateAndGetEditPathAsync(client, "Erste Hilfe");

        using var response = await RenameAsync(client, editPath, string.Empty);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Bitte geben Sie einen Namen ein.", await TestApplication.ReadHtmlAsync(response), StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        Assert.Contains("<td>Erste Hilfe</td>", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_NameOfOtherQualification_ShowsGermanErrorAndKeepsName()
    {
        using var client = _application.CreateClient();
        (await CreateAsync(client, "Erste Hilfe")).Dispose();
        var editPath = await CreateAndGetEditPathAsync(client, "Staplerschein");

        using var response = await RenameAsync(client, editPath, "ERSTE HILFE");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Eine Qualifikation mit diesem Namen ist bereits vorhanden.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        Assert.Contains("<td>Staplerschein</td>", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_UnknownId_ReturnsNotFound()
    {
        using var client = _application.CreateClient();

        using var response = await client.GetAsync(
            new Uri($"/Qualifications/Edit/{Guid.NewGuid()}", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetIndex_WithQualification_OffersNoDeleteFunction()
    {
        using var client = _application.CreateClient();
        (await CreateAsync(client, "Erste Hilfe")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, "/Qualifications");

        Assert.DoesNotContain("Löschen", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Delete", html, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose() => _application.Dispose();

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, string name) =>
        TestApplication.PostFormAsync(client, "/Qualifications/Create", new Dictionary<string, string> { ["Name"] = name });

    private static Task<HttpResponseMessage> RenameAsync(HttpClient client, string editPath, string name) =>
        TestApplication.PostFormAsync(client, editPath, new Dictionary<string, string> { ["Name"] = name });

    private static async Task<string> CreateAndGetEditPathAsync(HttpClient client, string name)
    {
        (await CreateAsync(client, name)).Dispose();
        var list = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        var row = RowPattern().Matches(list).Single(match => match.Groups["name"].Value == name);
        return row.Groups["path"].Value;
    }

    [GeneratedRegex("<td>(?<name>[^<]+)</td>\\s*<td[^>]*>\\s*<a[^>]*href=\"(?<path>/Qualifications/Edit/[^\"]+)\"")]
    private static partial Regex RowPattern();
}
