using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class TargetYearConfiguration : IEntityTypeConfiguration<TargetYear>
{
    public void Configure(EntityTypeBuilder<TargetYear> builder)
    {
        builder.ToTable("TargetYears").HasKey(y => y.Id);

        builder.Property(y => y.Id).HasColumnName("Id").ValueGeneratedNever().IsRequired();
        builder.Property(y => y.OrganizationId).HasColumnName("OrganizationId").IsRequired();
        builder.Property(y => y.FiscalYear).HasColumnName("FiscalYear").IsRequired();
        builder.Property(y => y.Version).HasColumnName("Version").IsRequired();
        builder.Property(y => y.CreatedDate).HasColumnName("CreatedDate").IsRequired();
        builder.Property(y => y.UpdatedDate).HasColumnName("UpdatedDate");
        builder.Ignore(y => y.DeletedDate);

        // The first save of a year inserts this row: two racing first saves meet here (spec 0002 R7).
        builder.HasIndex(y => new { y.OrganizationId, y.FiscalYear }).IsUnique();

        builder.HasOne<Organization>().WithMany().HasForeignKey(y => y.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
