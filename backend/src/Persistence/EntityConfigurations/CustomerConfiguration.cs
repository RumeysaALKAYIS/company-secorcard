using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Contexts;

namespace Persistence.EntityConfigurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers").HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("Id").ValueGeneratedNever().IsRequired();
        builder.Property(c => c.OrganizationId).HasColumnName("OrganizationId").IsRequired();
        builder.Property(c => c.Title).HasColumnName("Title").HasMaxLength(200).IsRequired();
        builder.Property(c => c.Contact).HasColumnName("Contact").HasMaxLength(500);
        builder.Property(c => c.Tags).HasColumnName("Tags").IsRequired();
        builder.Property(c => c.CreatedDate).HasColumnName("CreatedDate").IsRequired();
        builder.Property(c => c.UpdatedDate).HasColumnName("UpdatedDate");
        builder.Property(c => c.DeletedDate).HasColumnName("DeletedDate");

        builder.HasIndex(c => new { c.OrganizationId, c.Title });

        builder.HasOne<Organization>().WithMany().HasForeignKey(c => c.OrganizationId).OnDelete(DeleteBehavior.Restrict);

        // The tenant filter is added for every ITenantEntity in BaseDbContext.
        builder.HasQueryFilter(QueryFilters.SoftDelete, c => !c.DeletedDate.HasValue);
    }
}
