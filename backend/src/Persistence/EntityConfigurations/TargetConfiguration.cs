using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class TargetConfiguration : IEntityTypeConfiguration<Target>
{
    public void Configure(EntityTypeBuilder<Target> builder)
    {
        builder.ToTable("Targets").HasKey(t => t.Id);

        builder.Property(t => t.Id).HasColumnName("Id").ValueGeneratedNever().IsRequired();
        builder.Property(t => t.OrganizationId).HasColumnName("OrganizationId").IsRequired();
        builder.Property(t => t.FiscalYear).HasColumnName("FiscalYear").IsRequired();
        builder.Property(t => t.Kind).HasColumnName("Kind").IsRequired();
        builder.Property(t => t.Month).HasColumnName("Month");
        builder.Property(t => t.Quarter).HasColumnName("Quarter");
        builder.Property(t => t.Amount).HasColumnName("Amount").HasPrecision(18, 2);
        builder.Property(t => t.CreatedDate).HasColumnName("CreatedDate").IsRequired();
        builder.Property(t => t.UpdatedDate).HasColumnName("UpdatedDate");
        builder.Ignore(t => t.DeletedDate);

        // One row per period: a month, or a manual quarter (the other column is null).
        builder
            .HasIndex(t => new
            {
                t.OrganizationId,
                t.FiscalYear,
                t.Kind,
                t.Month,
                t.Quarter,
            })
            .IsUnique()
            .AreNullsDistinct(false);
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "CK_Targets_Period",
                "(\"Kind\" = 1 AND \"Month\" IS NOT NULL AND \"Quarter\" IS NULL) OR (\"Kind\" = 2 AND \"Month\" IS NULL AND \"Quarter\" BETWEEN 1 AND 4)"
            )
        );

        builder.HasOne<Organization>().WithMany().HasForeignKey(t => t.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
