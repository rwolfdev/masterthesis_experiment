using DutyRoster.Domain.Qualifications;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Tests.Persistence.Repositories;

public sealed class ShiftTypeQualificationRequirementRepositoryTests
{
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_WorkShiftWithRequirements_CanBeLoadedWithRequirements()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var doctor = await AddQualificationAsync(database, "Arzt");
        var emergency = await AddQualificationAsync(database, "Notfall");
        var shiftType = ShiftType.CreateWork(
            "Frühdienst", Six, Fourteen, 3,
            [new QualificationRequirement(doctor.Id, 1), new QualificationRequirement(emergency.Id, 2)]).Value;
        await AddAsync(database, shiftType);

        await using var readContext = database.CreateContext();
        var loaded = await new ShiftTypeRepository(readContext).GetByIdAsync(shiftType.Id, Token);

        Assert.NotNull(loaded);
        Assert.Equal(
            [new QualificationRequirement(doctor.Id, 1), new QualificationRequirement(emergency.Id, 2)],
            loaded.QualificationRequirements.OrderBy(requirement => requirement.MinimumCount));
    }

    [Fact]
    public async Task GetAllAsync_WorkShiftWithRequirements_LoadsRequirements()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var doctor = await AddQualificationAsync(database, "Arzt");
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(doctor.Id, 1)]).Value;
        await AddAsync(database, shiftType);

        await using var readContext = database.CreateContext();
        var all = await new ShiftTypeRepository(readContext).GetAllAsync(Token);

        var loaded = all.Single(item => item.Id == shiftType.Id);
        Assert.Equal([new QualificationRequirement(doctor.Id, 1)], loaded.QualificationRequirements);
    }

    [Fact]
    public async Task SaveChangesAsync_ChangedMinimumCountAndRemovedRequirement_PersistsNewRequirements()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var doctor = await AddQualificationAsync(database, "Arzt");
        var emergency = await AddQualificationAsync(database, "Notfall");
        var shiftType = ShiftType.CreateWork(
            "Frühdienst", Six, Fourteen, 3,
            [new QualificationRequirement(doctor.Id, 1), new QualificationRequirement(emergency.Id, 1)]).Value;
        await AddAsync(database, shiftType);

        await using (var context = database.CreateContext())
        {
            var tracked = await new ShiftTypeRepository(context).GetByIdAsync(shiftType.Id, Token);
            tracked!.Update("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(doctor.Id, 3)]);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await new ShiftTypeRepository(readContext).GetByIdAsync(shiftType.Id, Token);
        Assert.Equal([new QualificationRequirement(doctor.Id, 3)], loaded!.QualificationRequirements);
    }

    [Fact]
    public async Task SaveChangesAsync_UnknownQualification_IsRejectedByForeignKey()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();
        new ShiftTypeRepository(context).Add(
            ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Guid.NewGuid(), 1)]).Value);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
    }

    private static async Task<Qualification> AddQualificationAsync(InMemoryDatabase database, string name)
    {
        var qualification = Qualification.Create(name).Value;
        await using var context = database.CreateContext();
        context.Set<Qualification>().Add(qualification);
        await context.SaveChangesAsync(Token);
        return qualification;
    }

    private static async Task AddAsync(InMemoryDatabase database, ShiftType shiftType)
    {
        await using DutyRosterDbContext context = database.CreateContext();
        new ShiftTypeRepository(context).Add(shiftType);
        await context.SaveChangesAsync(Token);
    }
}
