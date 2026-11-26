using DutyRoster.Domain.Qualifications;

namespace DutyRoster.Domain.Tests.Qualifications;

public sealed class QualificationTests
{
    [Fact]
    public void Create_ValidName_ReturnsQualificationWithName()
    {
        var result = Qualification.Create("Erste Hilfe");

        Assert.True(result.IsSuccess);
        Assert.Equal("Erste Hilfe", result.Value.Name);
    }

    [Fact]
    public void Create_NameWithSurroundingWhiteSpace_StoresTrimmedName()
    {
        var result = Qualification.Create("  Erste Hilfe  ");

        Assert.Equal("Erste Hilfe", result.Value.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingName_ReturnsNameRequired(string? name)
    {
        var result = Qualification.Create(name);

        Assert.True(result.IsFailure);
        Assert.Equal(QualificationErrors.NameRequired, result.Error);
    }

    [Fact]
    public void Create_TwoQualifications_AssignsDistinctIds()
    {
        var first = Qualification.Create("Erste Hilfe").Value;
        var second = Qualification.Create("Staplerschein").Value;

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Rename_ValidName_ChangesNameAndKeepsId()
    {
        var qualification = Qualification.Create("Erste Hilfe").Value;
        var id = qualification.Id;

        var result = qualification.Rename("  Ersthelfer  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Ersthelfer", qualification.Name);
        Assert.Equal(id, qualification.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_MissingName_ReturnsNameRequiredAndKeepsName(string? name)
    {
        var qualification = Qualification.Create("Erste Hilfe").Value;

        var result = qualification.Rename(name);

        Assert.True(result.IsFailure);
        Assert.Equal(QualificationErrors.NameRequired, result.Error);
        Assert.Equal("Erste Hilfe", qualification.Name);
    }

    [Theory]
    [InlineData("Erste Hilfe")]
    [InlineData("erste hilfe")]
    [InlineData("ERSTE HILFE")]
    [InlineData("  Erste Hilfe ")]
    public void HasName_SameNameIgnoringCaseAndWhiteSpace_ReturnsTrue(string name)
    {
        var qualification = Qualification.Create("Erste Hilfe").Value;

        Assert.True(qualification.HasName(name));
    }

    [Theory]
    [InlineData("Erste-Hilfe")]
    [InlineData("Erste Hilfe 2")]
    [InlineData("")]
    [InlineData(null)]
    public void HasName_DifferentName_ReturnsFalse(string? name)
    {
        var qualification = Qualification.Create("Erste Hilfe").Value;

        Assert.False(qualification.HasName(name));
    }

    [Fact]
    public void HasName_UmlautInDifferentCase_ReturnsTrue()
    {
        var qualification = Qualification.Create("Ärztliche Aufsicht").Value;

        Assert.True(qualification.HasName("ärztliche aufsicht"));
    }
}
