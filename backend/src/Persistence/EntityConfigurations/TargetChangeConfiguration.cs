using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

/// <summary>
/// Append-only (D9, D10): the Targets migration adds a trigger that rejects UPDATE, DELETE and
/// TRUNCATE on this table; <see cref="Contexts.BaseDbContext"/> refuses to save a modified or deleted one.
/// </summary>
public class TargetChangeConfiguration : IEntityTypeConfiguration<TargetChange>
{
    public void Configure(EntityTypeBuilder<TargetChange> builder)
    {
        builder.ToTable("TargetChanges").HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("Id").ValueGeneratedNever().IsRequired();
        builder.Property(c => c.OrganizationId).HasColumnName("OrganizationId").IsRequired();
        builder.Property(c => c.FiscalYear).HasColumnName("FiscalYear").IsRequired();
        builder.Property(c => c.Kind).HasColumnName("Kind").IsRequired();
        builder.Property(c => c.Month).HasColumnName("Month");
        builder.Property(c => c.Quarter).HasColumnName("Quarter");
        builder.Property(c => c.OldAmount).HasColumnName("OldAmount").HasPrecision(18, 2);
        builder.Property(c => c.NewAmount).HasColumnName("NewAmount").HasPrecision(18, 2);
        builder.Property(c => c.ChangedByUserId).HasColumnName("ChangedByUserId").IsRequired();
        builder.Property(c => c.ChangedByName).HasColumnName("ChangedByName").HasMaxLength(200).IsRequired();
        builder.Property(c => c.ChangedAt).HasColumnName("ChangedAt").IsRequired();
        builder.Property(c => c.ChangeSetId).HasColumnName("ChangeSetId").IsRequired();
        builder.Property(c => c.CreatedDate).HasColumnName("CreatedDate").IsRequired();
        builder.Ignore(c => c.UpdatedDate);
        builder.Ignore(c => c.DeletedDate);

        builder.HasIndex(c => new
        {
            c.OrganizationId,
            c.FiscalYear,
            c.ChangedAt,
        });

        builder.HasOne<Organization>().WithMany().HasForeignKey(c => c.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
