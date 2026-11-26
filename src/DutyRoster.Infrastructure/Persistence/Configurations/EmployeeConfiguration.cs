using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Qualifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DutyRoster.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Employee"/> to the table <c>Employees</c> and its qualification assignments
/// to the table <c>EmployeeQualifications</c>.
/// </summary>
internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    private const string EmployeeIdColumn = "EmployeeId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        builder.HasKey(employee => employee.Id);
        builder.Property(employee => employee.Id).ValueGeneratedNever();
        builder.Property(employee => employee.Name).IsRequired();

        // QualificationIds is derived from Qualifications and must not get its own column.
        builder.Ignore(employee => employee.QualificationIds);

        builder.OwnsMany(employee => employee.Qualifications, assignment =>
        {
            assignment.ToTable("EmployeeQualifications");
            assignment.WithOwner().HasForeignKey(EmployeeIdColumn);
            assignment.HasKey(EmployeeIdColumn, nameof(EmployeeQualification.QualificationId));

            // Qualifications cannot be deleted (K-10); Restrict guards against accidental deletion anyway.
            assignment.HasOne<Qualification>()
                .WithMany()
                .HasForeignKey(qualification => qualification.QualificationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(employee => employee.Qualifications).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
