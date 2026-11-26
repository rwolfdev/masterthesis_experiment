using DutyRoster.Domain.Absences;

namespace DutyRoster.Domain.Tests.Absences;

public sealed class AbsenceTests
{
    private static readonly Guid EmployeeId = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Friday = new(2026, 11, 27);

    [Theory]
    [InlineData(AbsenceKind.Vacation)]
    [InlineData(AbsenceKind.Sickness)]
    [InlineData(AbsenceKind.Other)]
    public void Create_ValidValues_ReturnsAbsenceWithValues(AbsenceKind kind)
    {
        var result = Absence.Create(EmployeeId, Monday, Friday, kind);

        Assert.True(result.IsSuccess);
        var absence = result.Value;
        Assert.NotEqual(Guid.Empty, absence.Id);
        Assert.Equal(EmployeeId, absence.EmployeeId);
        Assert.Equal(Monday, absence.From);
        Assert.Equal(Friday, absence.To);
        Assert.Equal(kind, absence.Kind);
    }

    [Fact]
    public void Create_SingleDay_Succeeds()
    {
        Assert.True(Absence.Create(EmployeeId, Wednesday, Wednesday, AbsenceKind.Sickness).IsSuccess);
    }

    [Fact]
    public void Create_AcrossWeekAndYearBoundary_Succeeds()
    {
        var result = Absence.Create(EmployeeId, new DateOnly(2026, 12, 21), new DateOnly(2027, 1, 8), AbsenceKind.Vacation);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_ToBeforeFrom_ReturnsToBeforeFrom()
    {
        Assert.Equal(AbsenceErrors.ToBeforeFrom, Absence.Create(EmployeeId, Friday, Monday, AbsenceKind.Vacation).Error);
    }

    [Fact]
    public void Create_MissingFrom_ReturnsFromRequired()
    {
        Assert.Equal(AbsenceErrors.FromRequired, Absence.Create(EmployeeId, null, Friday, AbsenceKind.Vacation).Error);
    }

    [Fact]
    public void Create_MissingTo_ReturnsToRequired()
    {
        Assert.Equal(AbsenceErrors.ToRequired, Absence.Create(EmployeeId, Monday, null, AbsenceKind.Vacation).Error);
    }

    [Fact]
    public void Create_MissingKind_ReturnsKindRequired()
    {
        Assert.Equal(AbsenceErrors.KindRequired, Absence.Create(EmployeeId, Monday, Friday, null).Error);
    }

    [Fact]
    public void Create_UndefinedKind_ReturnsKindRequired()
    {
        Assert.Equal(AbsenceErrors.KindRequired, Absence.Create(EmployeeId, Monday, Friday, (AbsenceKind)42).Error);
    }

    [Fact]
    public void Create_EmptyEmployeeId_Throws()
    {
        Assert.Throws<ArgumentException>(() => Absence.Create(Guid.Empty, Monday, Friday, AbsenceKind.Vacation));
    }

    [Fact]
    public void Update_ValidValues_ChangesPeriodAndKindAndKeepsIdAndEmployee()
    {
        var absence = Absence.Create(EmployeeId, Monday, Friday, AbsenceKind.Vacation).Value;
        var id = absence.Id;

        var result = absence.Update(Wednesday, Wednesday, AbsenceKind.Sickness);

        Assert.True(result.IsSuccess);
        Assert.Equal(id, absence.Id);
        Assert.Equal(EmployeeId, absence.EmployeeId);
        Assert.Equal(Wednesday, absence.From);
        Assert.Equal(Wednesday, absence.To);
        Assert.Equal(AbsenceKind.Sickness, absence.Kind);
    }

    [Fact]
    public void Update_InvalidValues_ReturnsErrorAndChangesNothing()
    {
        var absence = Absence.Create(EmployeeId, Monday, Friday, AbsenceKind.Vacation).Value;

        var result = absence.Update(Friday, Monday, AbsenceKind.Sickness);

        Assert.Equal(AbsenceErrors.ToBeforeFrom, result.Error);
        Assert.Equal(Monday, absence.From);
        Assert.Equal(Friday, absence.To);
        Assert.Equal(AbsenceKind.Vacation, absence.Kind);
    }

    [Fact]
    public void Update_MissingKind_ReturnsKindRequired()
    {
        var absence = Absence.Create(EmployeeId, Monday, Friday, AbsenceKind.Vacation).Value;

        Assert.Equal(AbsenceErrors.KindRequired, absence.Update(Monday, Friday, null).Error);
    }

    [Theory]
    [InlineData(23, true)]
    [InlineData(25, true)]
    [InlineData(27, true)]
    [InlineData(22, false)]
    [InlineData(28, false)]
    public void Covers_Day_IncludesFirstAndLastDay(int dayOfNovember, bool expected)
    {
        var absence = Absence.Create(EmployeeId, Monday, Friday, AbsenceKind.Vacation).Value;

        Assert.Equal(expected, absence.Covers(new DateOnly(2026, 11, dayOfNovember)));
    }

    [Theory]
    [InlineData(16, 22, false)]
    [InlineData(16, 23, true)]
    [InlineData(24, 26, true)]
    [InlineData(27, 30, true)]
    [InlineData(28, 30, false)]
    [InlineData(1, 30, true)]
    public void Overlaps_Range_ReturnsWhetherAbsenceSharesADay(int firstDayOfNovember, int lastDayOfNovember, bool expected)
    {
        var absence = Absence.Create(EmployeeId, Monday, Friday, AbsenceKind.Vacation).Value;

        var overlaps = absence.Overlaps(new DateOnly(2026, 11, firstDayOfNovember), new DateOnly(2026, 11, lastDayOfNovember));

        Assert.Equal(expected, overlaps);
    }
}
