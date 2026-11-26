using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.ShiftTypes;

public sealed class ShiftTypeTests
{
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);
    private static readonly TimeOnly TwentyTwo = new(22, 0);
    private static readonly DateOnly Monday = new(2026, 11, 23);

    [Fact]
    public void CreateWork_ValidValues_ReturnsWorkShiftWithValues()
    {
        var result = ShiftType.CreateWork("  Frühdienst ", Six, Fourteen, 3);

        Assert.True(result.IsSuccess);
        var shiftType = result.Value;
        Assert.Equal("Frühdienst", shiftType.Name);
        Assert.Equal(ShiftKind.Work, shiftType.Kind);
        Assert.False(shiftType.IsOnCall);
        Assert.Equal(Six, shiftType.Start);
        Assert.Equal(Fourteen, shiftType.End);
        Assert.Equal(3, shiftType.RequiredStaff);
        Assert.NotEqual(Guid.Empty, shiftType.Id);
    }

    [Fact]
    public void CreateWork_SameDayTimes_DoesNotCrossMidnightAndHasDuration()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 1).Value;

        Assert.False(shiftType.CrossesMidnight);
        Assert.Equal(TimeSpan.FromHours(8), shiftType.Duration);
    }

    [Fact]
    public void CreateWork_Start2200End0600_CrossesMidnightWithEightHours()
    {
        var shiftType = ShiftType.CreateWork("Nachtdienst", TwentyTwo, Six, 1).Value;

        Assert.True(shiftType.CrossesMidnight);
        Assert.Equal(TimeSpan.FromHours(8), shiftType.Duration);
    }

    [Fact]
    public void CreateWork_EndAtMidnight_CrossesMidnight()
    {
        var shiftType = ShiftType.CreateWork("Spätdienst", Fourteen, TimeOnly.MinValue, 1).Value;

        Assert.True(shiftType.CrossesMidnight);
        Assert.Equal(TimeSpan.FromHours(10), shiftType.Duration);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateWork_MissingName_ReturnsNameRequired(string? name)
    {
        Assert.Equal(ShiftTypeErrors.NameRequired, ShiftType.CreateWork(name, Six, Fourteen, 1).Error);
    }

    [Fact]
    public void CreateWork_MissingStart_ReturnsStartRequired()
    {
        Assert.Equal(ShiftTypeErrors.StartRequired, ShiftType.CreateWork("Frühdienst", null, Fourteen, 1).Error);
    }

    [Fact]
    public void CreateWork_MissingEnd_ReturnsEndRequired()
    {
        Assert.Equal(ShiftTypeErrors.EndRequired, ShiftType.CreateWork("Frühdienst", Six, null, 1).Error);
    }

    [Fact]
    public void CreateWork_StartEqualsEnd_ReturnsStartEqualsEnd()
    {
        Assert.Equal(ShiftTypeErrors.StartEqualsEnd, ShiftType.CreateWork("Frühdienst", Six, Six, 1).Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateWork_RequiredStaffBelowOne_ReturnsRequiredStaffInvalid(int? requiredStaff)
    {
        Assert.Equal(
            ShiftTypeErrors.RequiredStaffInvalid,
            ShiftType.CreateWork("Frühdienst", Six, Fourteen, requiredStaff).Error);
    }

    [Fact]
    public void CreateOnCall_Name_ReturnsAllDayOnCallWithFixedIdAndNoTimes()
    {
        var onCall = ShiftType.CreateOnCall("Rufdienst");

        Assert.Equal(ShiftType.OnCallId, onCall.Id);
        Assert.Equal(ShiftKind.OnCall, onCall.Kind);
        Assert.True(onCall.IsOnCall);
        Assert.Null(onCall.Start);
        Assert.Null(onCall.End);
        Assert.Null(onCall.RequiredStaff);
        Assert.False(onCall.CrossesMidnight);
        Assert.Equal(TimeSpan.Zero, onCall.Duration);
    }

    [Fact]
    public void CreateOnCall_MissingName_Throws()
    {
        Assert.Throws<ArgumentException>(() => ShiftType.CreateOnCall(" "));
    }

    [Fact]
    public void Update_ValidValues_ChangesAllValuesAndKeepsId()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3).Value;
        var id = shiftType.Id;

        var result = shiftType.Update(" Nachtdienst ", TwentyTwo, Six, 2);

        Assert.True(result.IsSuccess);
        Assert.Equal(id, shiftType.Id);
        Assert.Equal("Nachtdienst", shiftType.Name);
        Assert.Equal(TwentyTwo, shiftType.Start);
        Assert.Equal(Six, shiftType.End);
        Assert.Equal(2, shiftType.RequiredStaff);
        Assert.True(shiftType.CrossesMidnight);
    }

    [Fact]
    public void Update_InvalidValue_ReturnsErrorAndChangesNothing()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3).Value;

        var result = shiftType.Update("Nachtdienst", TwentyTwo, TwentyTwo, 2);

        Assert.Equal(ShiftTypeErrors.StartEqualsEnd, result.Error);
        Assert.Equal("Frühdienst", shiftType.Name);
        Assert.Equal(Six, shiftType.Start);
        Assert.Equal(Fourteen, shiftType.End);
        Assert.Equal(3, shiftType.RequiredStaff);
    }

    [Fact]
    public void Update_OnCall_ReturnsOnCallNotEditableAndChangesNothing()
    {
        var onCall = ShiftType.CreateOnCall("Rufdienst");

        var result = onCall.Update("Bereitschaft", Six, Fourteen, 1);

        Assert.Equal(ShiftTypeErrors.OnCallNotEditable, result.Error);
        Assert.Equal("Rufdienst", onCall.Name);
        Assert.Null(onCall.Start);
    }

    [Fact]
    public void GetPeriod_SameDayShift_ReturnsPeriodOnThatDay()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 1).Value;

        var period = shiftType.GetPeriod(Monday);

        Assert.Equal(new DateTime(2026, 11, 23, 6, 0, 0, DateTimeKind.Unspecified), period.Start);
        Assert.Equal(new DateTime(2026, 11, 23, 14, 0, 0, DateTimeKind.Unspecified), period.End);
    }

    [Fact]
    public void GetPeriod_ShiftCrossingMidnight_EndsOnNextDay()
    {
        var shiftType = ShiftType.CreateWork("Nachtdienst", TwentyTwo, Six, 1).Value;

        var period = shiftType.GetPeriod(new DateOnly(2026, 11, 29));

        Assert.Equal(new DateTime(2026, 11, 29, 22, 0, 0, DateTimeKind.Unspecified), period.Start);
        Assert.Equal(new DateTime(2026, 11, 30, 6, 0, 0, DateTimeKind.Unspecified), period.End);
    }

    [Fact]
    public void GetPeriod_OnCall_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => ShiftType.CreateOnCall("Rufdienst").GetPeriod(Monday));
    }

    [Theory]
    [InlineData("Frühdienst")]
    [InlineData("FRÜHDIENST")]
    [InlineData("  frühdienst ")]
    public void HasName_SameNameIgnoringCaseAndWhiteSpace_ReturnsTrue(string name)
    {
        Assert.True(ShiftType.CreateWork("Frühdienst", Six, Fourteen, 1).Value.HasName(name));
    }

    [Theory]
    [InlineData("Spätdienst")]
    [InlineData(null)]
    public void HasName_DifferentName_ReturnsFalse(string? name)
    {
        Assert.False(ShiftType.CreateWork("Frühdienst", Six, Fourteen, 1).Value.HasName(name));
    }
}
