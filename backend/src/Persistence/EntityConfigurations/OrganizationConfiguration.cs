using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Contexts;

namespace Persistence.EntityConfigurations;

public class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable(
            "Organizations",
            t => t.HasCheckConstraint("CK_Organizations_FiscalYearStartMonth", "\"FiscalYearStartMonth\" BETWEEN 1 AND 12")
        );
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id).HasColumnName("Id").ValueGeneratedNever().IsRequired();
        builder.Property(o => o.Name).HasColumnName("Name").HasMaxLength(200).IsRequired();
        builder.Property(o => o.Currency).HasColumnName("Currency").HasMaxLength(3).IsFixedLength().IsRequired();
        builder.Property(o => o.FiscalYearStartMonth).HasColumnName("FiscalYearStartMonth").IsRequired();
        builder.Property(o => o.TimeZoneId).HasColumnName("TimeZoneId").HasMaxLength(64).IsRequired();
        builder.Property(o => o.CreatedDate).HasColumnName("CreatedDate").IsRequired();
        builder.Property(o => o.UpdatedDate).HasColumnName("UpdatedDate");
        builder.Property(o => o.DeletedDate).HasColumnName("DeletedDate");

        builder.HasQueryFilter(QueryFilters.SoftDelete, o => !o.DeletedDate.HasValue);
    }
}
