using DutyRoster.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DutyRoster.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="WeekPlan"/> to the table <c>WeekPlans</c>, with the week stored as year and number.
/// </summary>
internal sealed class WeekPlanConfiguration : IEntityTypeConfiguration<WeekPlan>
{
    /// <summary>
    /// The name of the field that holds the ISO year of the week.
    /// </summary>
    internal const string YearField = "_year";

    /// <summary>
    /// The name of the field that holds the week number.
    /// </summary>
    internal const string NumberField = "_number";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WeekPlan> builder)
    {
        builder.ToTable("WeekPlans");

        builder.HasKey(plan => plan.Id);
        builder.Property(plan => plan.Id).ValueGeneratedNever();
        builder.Ignore(plan => plan.Week);

        // Field-only properties must be named like their fields; the columns get readable names.
        builder.Property<int>(YearField).HasColumnName("Year").IsRequired();
        builder.Property<int>(NumberField).HasColumnName("Number").IsRequired();
        builder.Property(plan => plan.IsApproved).IsRequired();

        // Not persisted yet; the column follows with T-18-2 (R-17).
        builder.Ignore(plan => plan.AllowsQualificationShortfall);

        // One plan per week (K-6).
        builder.HasIndex(YearField, NumberField).IsUnique();
    }
}
