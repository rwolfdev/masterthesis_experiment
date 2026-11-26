using DutyRoster.Domain.Qualifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DutyRoster.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Qualification"/> to the table <c>Qualifications</c>.
/// </summary>
internal sealed class QualificationConfiguration : IEntityTypeConfiguration<Qualification>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Qualification> builder)
    {
        builder.ToTable("Qualifications");

        builder.HasKey(qualification => qualification.Id);
        builder.Property(qualification => qualification.Id).ValueGeneratedNever();

        // NOCASE backs up the case-insensitive uniqueness checked by the application service (AN-3).
        builder.Property(qualification => qualification.Name)
            .IsRequired()
            .UseCollation("NOCASE");
        builder.HasIndex(qualification => qualification.Name).IsUnique();
    }
}
