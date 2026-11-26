using System.Reflection;

namespace DutyRoster.Application.Tests;

public sealed class ArchitectureTests
{
    [Theory]
    [InlineData("DutyRoster.Infrastructure")]
    [InlineData("DutyRoster.Web")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    public void ApplicationAssembly_ReferencedAssemblies_ExcludeOuterLayers(string forbiddenPrefix)
    {
        var application = Assembly.Load("DutyRoster.Application");

        var forbiddenReferences = application.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null && name.StartsWith(forbiddenPrefix, StringComparison.Ordinal));

        Assert.Empty(forbiddenReferences);
    }
}
