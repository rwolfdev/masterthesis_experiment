using DutyRoster.Domain.Employees;

namespace DutyRoster.Domain.Tests.Employees;

public sealed class EmployeeTests
{
    private static readonly Guid FirstAid = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid ForkliftLicense = Guid.Parse("0193a000-0000-7000-8000-000000000002");
    private static readonly Guid Supervision = Guid.Parse("0193a000-0000-7000-8000-000000000003");

    [Fact]
    public void Create_ValidNameWithoutQualifications_ReturnsEmployeeWithNameAndNoQualifications()
    {
        var result = Employee.Create("Anna Berger", []);

        Assert.True(result.IsSuccess);
        Assert.Equal("Anna Berger", result.Value.Name);
        Assert.Empty(result.Value.QualificationIds);
    }

    [Fact]
    public void Create_SeveralQualifications_AssignsAllQualifications()
    {
        var result = Employee.Create("Anna Berger", [FirstAid, ForkliftLicense]);

        Assert.Equal([FirstAid, ForkliftLicense], result.Value.QualificationIds);
    }

    [Fact]
    public void Create_DuplicateQualification_AssignsItOnce()
    {
        var result = Employee.Create("Anna Berger", [FirstAid, FirstAid]);

        Assert.Equal([FirstAid], result.Value.QualificationIds);
    }

    [Fact]
    public void Create_NameWithSurroundingWhiteSpace_StoresTrimmedName()
    {
        var result = Employee.Create("  Anna Berger  ", []);

        Assert.Equal("Anna Berger", result.Value.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingName_ReturnsNameRequired(string? name)
    {
        var result = Employee.Create(name, [FirstAid]);

        Assert.True(result.IsFailure);
        Assert.Equal(EmployeeErrors.NameRequired, result.Error);
    }

    [Fact]
    public void Create_NullQualifications_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Employee.Create("Anna Berger", null!));
    }

    [Fact]
    public void Create_TwoEmployees_AssignsDistinctIds()
    {
        var first = Employee.Create("Anna Berger", []).Value;
        var second = Employee.Create("Anna Berger", []).Value;

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Rename_ValidName_ChangesNameAndKeepsIdAndQualifications()
    {
        var employee = Employee.Create("Anna Berger", [FirstAid]).Value;
        var id = employee.Id;

        var result = employee.Rename("  Anna Schulz  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Anna Schulz", employee.Name);
        Assert.Equal(id, employee.Id);
        Assert.Equal([FirstAid], employee.QualificationIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_MissingName_ReturnsNameRequiredAndKeepsName(string? name)
    {
        var employee = Employee.Create("Anna Berger", []).Value;

        var result = employee.Rename(name);

        Assert.Equal(EmployeeErrors.NameRequired, result.Error);
        Assert.Equal("Anna Berger", employee.Name);
    }

    [Fact]
    public void SetQualifications_OtherQualifications_ReplacesAssignment()
    {
        var employee = Employee.Create("Anna Berger", [FirstAid, ForkliftLicense]).Value;

        employee.SetQualifications([ForkliftLicense, Supervision]);

        Assert.Equal([ForkliftLicense, Supervision], employee.QualificationIds);
    }

    [Fact]
    public void SetQualifications_Empty_RemovesAllQualifications()
    {
        var employee = Employee.Create("Anna Berger", [FirstAid]).Value;

        employee.SetQualifications([]);

        Assert.Empty(employee.QualificationIds);
    }

    [Fact]
    public void SetQualifications_Duplicates_AssignsEachOnce()
    {
        var employee = Employee.Create("Anna Berger", []).Value;

        employee.SetQualifications([Supervision, FirstAid, Supervision]);

        Assert.Equal([Supervision, FirstAid], employee.QualificationIds);
    }

    [Fact]
    public void SetQualifications_Null_Throws()
    {
        var employee = Employee.Create("Anna Berger", []).Value;

        Assert.Throws<ArgumentNullException>(() => employee.SetQualifications(null!));
    }

    [Fact]
    public void Qualifications_AfterCreate_ReferToAssignedQualificationIds()
    {
        var employee = Employee.Create("Anna Berger", [FirstAid]).Value;

        Assert.Equal([new EmployeeQualification(FirstAid)], employee.Qualifications);
    }
}
