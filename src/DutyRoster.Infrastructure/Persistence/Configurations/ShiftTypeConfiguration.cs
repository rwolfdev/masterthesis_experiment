using DutyRoster.Domain.Qualifications;
using DutyRoster.Domain.ShiftTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DutyRoster.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="ShiftType"/> to the table <c>ShiftTypes</c>, its qualification requirements to the table
/// <c>ShiftTypeQualificationRequirements</c> (R-15), and seeds the system-defined on-call duty (K-7).
/// </summary>
internal sealed class ShiftTypeConfiguration : IEntityTypeConfiguration<ShiftType>
{
    /// <summary>
    /// The display name of the seeded on-call shift type.
    /// </summary>
    internal const string OnCallName = "Rufdienst";

    private const string ShiftTypeIdColumn = "ShiftTypeId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ShiftType> builder)
    {
        builder.ToTable("ShiftTypes");

        builder.HasKey(shiftType => shiftType.Id);
        builder.Property(shiftType => shiftType.Id).ValueGeneratedNever();

        // NOCASE backs up the case-insensitive uniqueness checked by the application service (AN-3).
        builder.Property(shiftType => shiftType.Name)
            .IsRequired()
            .UseCollation("NOCASE");
        builder.HasIndex(shiftType => shiftType.Name).IsUnique();

        // Text keeps the stored value readable and independent of the enum member order.
        builder.Property(shiftType => shiftType.Kind)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(shiftType => shiftType.Start);
        builder.Property(shiftType => shiftType.End);
        builder.Property(shiftType => shiftType.RequiredStaff);

        builder.OwnsMany(shiftType => shiftType.QualificationRequirements, requirement =>
        {
            requirement.ToTable("ShiftTypeQualificationRequirements");
            requirement.WithOwner().HasForeignKey(ShiftTypeIdColumn);
            requirement.HasKey(ShiftTypeIdColumn, nameof(QualificationRequirement.QualificationId));
            requirement.Property(item => item.MinimumCount).IsRequired();

            // Qualifications cannot be deleted (K-10); Restrict guards against accidental deletion anyway.
            requirement.HasOne<Qualification>()
                .WithMany()
                .HasForeignKey(item => item.QualificationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(shiftType => shiftType.QualificationRequirements).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasData(new
        {
            Id = ShiftType.OnCallId,
            Name = OnCallName,
            Kind = ShiftKind.OnCall,
            Start = (TimeOnly?)null,
            End = (TimeOnly?)null,
            RequiredStaff = (int?)null,
        });
    }
}
