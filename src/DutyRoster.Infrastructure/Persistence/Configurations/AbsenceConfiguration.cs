using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DutyRoster.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Absence"/> to the table <c>Absences</c>.
/// </summary>
internal sealed class AbsenceConfiguration : IEntityTypeConfiguration<Absence>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Absence> builder)
    {
        builder.ToTable("Absences");

        builder.HasKey(absence => absence.Id);
        builder.Property(absence => absence.Id).ValueGeneratedNever();
        builder.Property(absence => absence.From).IsRequired();
        builder.Property(absence => absence.To).IsRequired();

        // Text keeps the stored value readable and independent of the enum member order.
        builder.Property(absence => absence.Kind)
            .HasConversion<string>()
            .IsRequired();

        // Employees cannot be deleted (K-10); Restrict guards against accidental deletion anyway.
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(absence => absence.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Absences are loaded per employee and by period.
        builder.HasIndex(absence => new { absence.EmployeeId, absence.From, absence.To });
    }
}
