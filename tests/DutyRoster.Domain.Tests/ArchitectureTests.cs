using System.Reflection;

namespace DutyRoster.Domain.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void DomainAssembly_ReferencedAssemblies_ContainNoSolutionProjects()
    {
        var domain = Assembly.Load("DutyRoster.Domain");

        var solutionReferences = domain.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null && name.StartsWith("DutyRoster.", StringComparison.Ordinal));

        Assert.Empty(solutionReferences);
    }
}
