using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Approval;
using DutyRoster.Application.Qualifications;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Qualifications;

namespace DutyRoster.Application.Employees;

/// <summary>
/// The use cases for maintaining employees: create, change and list (US-3).
/// Employees cannot be deleted (K-10).
/// </summary>
/// <param name="employees">The employee repository.</param>
/// <param name="qualifications">The qualification repository, used to check and resolve assigned qualifications.</param>
/// <param name="unitOfWork">The unit of work that persists a new employee, who has no assignments yet.</param>
/// <param name="revalidator">
/// Saves a changed employee and re-evaluates the approved plans, which can lose their approval by changed
/// qualifications (R-19, CR-8).
/// </param>
public sealed class EmployeeService(
    IEmployeeRepository employees,
    IQualificationRepository qualifications,
    IUnitOfWork unitOfWork,
    ApprovalRevalidator revalidator)
{
    /// <summary>
    /// Lists all employees with their qualifications, sorted by name.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>All employees sorted by name.</returns>
    public async Task<IReadOnlyList<EmployeeDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var all = await employees.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var catalog = await LoadCatalogAsync(cancellationToken).ConfigureAwait(false);

        // Linguistic comparison keeps umlauts next to their base letter, independent of the server culture (R-7).
        return all
            .OrderBy(employee => employee.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(employee => ToDto(employee, catalog))
            .ToList();
    }

    /// <summary>
    /// Gets a single employee.
    /// </summary>
    /// <param name="id">The id of the employee.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The employee, or <see langword="null"/> if none exists with this id.</returns>
    public async Task<EmployeeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (employee is null)
        {
            return null;
        }

        var catalog = await LoadCatalogAsync(cancellationToken).ConfigureAwait(false);
        return ToDto(employee, catalog);
    }

    /// <summary>
    /// Creates an employee.
    /// </summary>
    /// <param name="name">The name of the new employee.</param>
    /// <param name="qualificationIds">The ids of the qualifications to assign; zero or more.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The id of the new employee, or <see cref="EmployeeErrors.NameRequired"/>
    /// or <see cref="EmployeeErrors.QualificationNotFound"/>; then nothing is stored.
    /// </returns>
    public async Task<Result<Guid>> CreateAsync(
        string? name,
        IReadOnlyCollection<Guid> qualificationIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(qualificationIds);

        var created = Employee.Create(name, qualificationIds);
        if (created.IsFailure)
        {
            return Result.Failure<Guid>(created.Error!);
        }

        if (!await AllQualificationsExistAsync(qualificationIds, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure<Guid>(EmployeeErrors.QualificationNotFound);
        }

        employees.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(created.Value.Id);
    }

    /// <summary>
    /// Changes the name and the qualifications of an employee.
    /// </summary>
    /// <param name="id">The id of the employee.</param>
    /// <param name="name">The new name.</param>
    /// <param name="qualificationIds">The ids of the qualifications to assign; they replace the current ones.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Success, or <see cref="EmployeeErrors.NotFound"/>, <see cref="EmployeeErrors.NameRequired"/>
    /// or <see cref="EmployeeErrors.QualificationNotFound"/>; then nothing is stored.
    /// </returns>
    public async Task<Result> UpdateAsync(
        Guid id,
        string? name,
        IReadOnlyCollection<Guid> qualificationIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(qualificationIds);

        var employee = await employees.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (employee is null)
        {
            return Result.Failure(EmployeeErrors.NotFound);
        }

        if (!await AllQualificationsExistAsync(qualificationIds, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure(EmployeeErrors.QualificationNotFound);
        }

        var renamed = employee.Rename(name);
        if (renamed.IsFailure)
        {
            return renamed;
        }

        employee.SetQualifications(qualificationIds);
        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private static EmployeeDto ToDto(Employee employee, Dictionary<Guid, Qualification> catalog)
    {
        var assigned = employee.QualificationIds
            .Where(catalog.ContainsKey)
            .Select(id => new QualificationDto(id, catalog[id].Name))
            .OrderBy(qualification => qualification.Name, StringComparer.InvariantCultureIgnoreCase)
            .ToList();
        return new EmployeeDto(employee.Id, employee.Name, assigned);
    }

    private async Task<Dictionary<Guid, Qualification>> LoadCatalogAsync(CancellationToken cancellationToken)
    {
        var all = await qualifications.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.ToDictionary(qualification => qualification.Id);
    }

    private async Task<bool> AllQualificationsExistAsync(IEnumerable<Guid> qualificationIds, CancellationToken cancellationToken)
    {
        var catalog = await LoadCatalogAsync(cancellationToken).ConfigureAwait(false);
        return qualificationIds.All(catalog.ContainsKey);
    }
}
