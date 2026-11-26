using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Approval;

/// <summary>
/// Tests that an approved plan loses its approval when a change causes a violation (US-15 AK 5, K-9, R-1).
/// Week 48 is covered by Anna's on-call duty and approved before each test.
/// </summary>
public sealed class ApprovalRevalidationTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Tuesday = new(2026, 11, 24);
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Sunday = new(2026, 11, 29);
    private static readonly DateOnly NextMonday = new(2026, 11, 30);

    private readonly ApprovalTestContext _context = new();
    private readonly Guid _anna;
    private readonly Guid _paul;
    private readonly ShiftType _early;
    private readonly ShiftType _late;

    public ApprovalRevalidationTests()
    {
        _anna = _context.Employees.Seed("Anna Berger").Id;
        _paul = _context.Employees.Seed("Paul Otto").Id;
        _early = _context.ShiftTypes.SeedWork("Frühdienst", new TimeOnly(8, 0), new TimeOnly(16, 0), 1);
        _late = _context.ShiftTypes.SeedWork("Spätdienst", new TimeOnly(12, 0), new TimeOnly(20, 0), 1);
        _context.CoverOnCall(Week48, _anna);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AssignOnCallAsync_SecondPersonOnCall_RevokesApproval()
    {
        await ApproveAsync();

        await _context.Schedule.AssignOnCallAsync(_paul, Wednesday, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task AssignAsync_OverlappingShift_RevokesApproval()
    {
        _context.Assignments.Seed(_paul, _early.Id, Wednesday);
        await ApproveAsync();

        await _context.Schedule.AssignAsync(_paul, _late.Id, Wednesday, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task AssignAsync_WithoutViolation_KeepsApprovalAndSavesOnceInTransaction()
    {
        await ApproveAsync();
        var savesBefore = _context.UnitOfWork.SaveCount;

        await _context.Schedule.AssignAsync(_paul, _early.Id, Wednesday, Token);

        Assert.True(await _context.IsApprovedAsync(Week48));
        Assert.Equal(savesBefore + 1, _context.UnitOfWork.SaveCount);
        Assert.Equal(1, _context.UnitOfWork.TransactionCount);
    }

    [Fact]
    public async Task RemoveAsync_OnlyOnCallOfDay_RevokesApproval()
    {
        await ApproveAsync();
        var onCall = _context.Assignments.Stored.First(assignment => assignment.Date == Wednesday);

        await _context.Schedule.RemoveAsync(onCall.Id, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task UpdateAsync_ShiftTimesNowShortenRest_RevokesApproval()
    {
        _context.Assignments.Seed(_paul, _late.Id, Tuesday);
        _context.Assignments.Seed(_paul, _early.Id, Wednesday);
        await ApproveAsync();

        // 14:00–22:00 leaves 10 h until 08:00 on the next day (A-9).
        await _context.ShiftTypeService.UpdateAsync(_late.Id, "Spätdienst", new TimeOnly(14, 0), new TimeOnly(22, 0), 1, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task CreateAsync_AbsenceDuringOnCall_RevokesApproval()
    {
        await ApproveAsync();

        await _context.AbsenceService.CreateAsync(_anna, Wednesday, Wednesday, AbsenceKind.Sickness, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task UpdateAsync_AbsenceExtendedToOnCall_RevokesApproval()
    {
        var absence = _context.Absences.Seed(_anna, NextMonday, NextMonday, AbsenceKind.Vacation);
        await ApproveAsync();

        await _context.AbsenceService.UpdateAsync(_anna, absence.Id, Sunday, NextMonday, AbsenceKind.Vacation, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task CreateAsync_AbsenceWithoutAssignments_KeepsApproval()
    {
        await ApproveAsync();

        await _context.AbsenceService.CreateAsync(_paul, Tuesday, Wednesday, AbsenceKind.Vacation, Token);

        Assert.True(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task AssignAsync_ShortRestIntoNextWeek_RevokesApprovalOfWeek()
    {
        _context.Assignments.Seed(_paul, _late.Id, Sunday);
        await ApproveAsync();
        var shortEarly = _context.ShiftTypes.SeedWork("Frühdienst kurz", new TimeOnly(6, 0), new TimeOnly(10, 0), 1);

        // Sunday ends at 20:00, Monday of the next week begins at 06:00: 10 h rest (A-4).
        await _context.Schedule.AssignAsync(_paul, shortEarly.Id, NextMonday, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task AssignAsync_ShortRestFromPreviousWeek_RevokesApprovalOfWeek()
    {
        var monday = new DateOnly(2026, 11, 23);
        var previousSunday = new DateOnly(2026, 11, 22);
        _context.Assignments.Seed(_paul, _early.Id, monday);
        await ApproveAsync();
        var longLate = _context.ShiftTypes.SeedWork("Spätdienst lang", new TimeOnly(14, 0), new TimeOnly(22, 0), 1);

        // Sunday of the previous week ends at 22:00, Monday begins at 08:00: 10 h rest (A-4).
        await _context.Schedule.AssignAsync(_paul, longLate.Id, previousSunday, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task RemoveAsync_ViolationResolvedAfterRevocation_StaysNotApproved()
    {
        await ApproveAsync();
        var extra = await _context.Schedule.AssignOnCallAsync(_paul, Wednesday, Token);

        await _context.Schedule.RemoveAsync(extra.Value, Token);

        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    private async Task ApproveAsync() => Assert.True((await _context.Approval.ApproveAsync(Week48, Token)).IsSuccess);
}
