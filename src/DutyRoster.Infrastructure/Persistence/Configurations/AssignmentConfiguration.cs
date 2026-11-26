using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DutyRoster.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Assignment"/> to the table <c>Assignments</c>.
/// </summary>
internal sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("Assignments");

        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).ValueGeneratedNever();
        builder.Property(assignment => assignment.Date).IsRequired();

        // The week is derived from the date and must not get its own column.
        builder.Ignore(assignment => assignment.Week);

        // Employees and shift types cannot be deleted (K-10); Restrict guards against accidental deletion anyway.
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(assignment => assignment.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ShiftType>()
            .WithMany()
            .HasForeignKey(assignment => assignment.ShiftTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // The week view and the rule check load assignments by date range.
        builder.HasIndex(assignment => assignment.Date);
    }
}
