using DutyRoster.Application.Absences;
using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Approval;
using DutyRoster.Application.Employees;
using DutyRoster.Application.ShiftTypes;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Application.Tests.Scheduling;

namespace DutyRoster.Application.Tests;

/// <summary>
/// Creates the maintenance services for tests that do not look at approvals: their revalidation works on an empty
/// set of approved plans. New dependencies are wired here in one place.
/// </summary>
internal static class ServiceFactory
{
    public static AbsenceService CreateAbsenceService(
        IAbsenceRepository absences, IEmployeeRepository employees, FakeUnitOfWork unitOfWork) =>
        new(absences, employees, CreateRevalidator(unitOfWork, absences: absences));

    public static ShiftTypeService CreateShiftTypeService(IShiftTypeRepository shiftTypes, FakeUnitOfWork unitOfWork) =>
        CreateShiftTypeService(shiftTypes, new InMemoryQualificationRepository(unitOfWork), unitOfWork);

    public static ShiftTypeService CreateShiftTypeService(
        IShiftTypeRepository shiftTypes, IQualificationRepository qualifications, FakeUnitOfWork unitOfWork) =>
        new(shiftTypes, qualifications, CreateRevalidator(unitOfWork, shiftTypes: shiftTypes));

    public static EmployeeService CreateEmployeeService(
        IEmployeeRepository employees, IQualificationRepository qualifications, FakeUnitOfWork unitOfWork) =>
        new(employees, qualifications, unitOfWork, CreateRevalidator(unitOfWork));

    private static ApprovalRevalidator CreateRevalidator(
        FakeUnitOfWork unitOfWork, IShiftTypeRepository? shiftTypes = null, IAbsenceRepository? absences = null)
    {
        var weekCheck = WeekScheduleServiceFactory.CreateWeekCheck(
            new InMemoryAssignmentRepository(unitOfWork),
            new InMemoryEmployeeRepository(unitOfWork),
            shiftTypes ?? new InMemoryShiftTypeRepository(unitOfWork),
            absences ?? new InMemoryAbsenceRepository(unitOfWork));
        return new ApprovalRevalidator(new InMemoryWeekPlanRepository(unitOfWork), weekCheck, unitOfWork);
    }
}
