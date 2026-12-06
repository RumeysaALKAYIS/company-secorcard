using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Contexts;

namespace Persistence.EntityConfigurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users").HasKey(u => u.Id);

        builder.Property(u => u.Id).HasColumnName("Id").ValueGeneratedNever().IsRequired();
        builder.Property(u => u.OrganizationId).HasColumnName("OrganizationId").IsRequired();
        builder.Property(u => u.Email).HasColumnName("Email").HasMaxLength(320).IsRequired();
        builder.Property(u => u.NormalizedEmail).HasColumnName("NormalizedEmail").HasMaxLength(320).IsRequired();
        builder.Property(u => u.FullName).HasColumnName("FullName").HasMaxLength(200).IsRequired();
        builder.Property(u => u.Role).HasColumnName("Role").HasConversion<string>().HasMaxLength(20).IsRequired();

        // ADR-0001: a single string column holds the PasswordHasher v3 output; the nArchitecture
        // byte[] hash/salt pair (single-round HMACSHA512) is not stored at all.
        builder.Property(u => u.HashedPassword).HasColumnName("PasswordHash").IsRequired();
        builder.Ignore(u => u.PasswordHash);
        builder.Ignore(u => u.PasswordSalt);

        builder.Property(u => u.AuthenticatorType).HasColumnName("AuthenticatorType").IsRequired();
        builder.Property(u => u.CreatedDate).HasColumnName("CreatedDate").IsRequired();
        builder.Property(u => u.UpdatedDate).HasColumnName("UpdatedDate");
        builder.Property(u => u.DeletedDate).HasColumnName("DeletedDate");

        // A login email identifies exactly one user across all organizations.
        builder.HasIndex(u => u.NormalizedEmail).IsUnique();

        builder.HasQueryFilter(QueryFilters.SoftDelete, u => !u.DeletedDate.HasValue);

        builder
            .HasOne(u => u.Organization)
            .WithMany(o => o.Users)
            .HasForeignKey(u => u.OrganizationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(u => u.RefreshTokens);
        builder.HasMany(u => u.EmailAuthenticators);
        builder.HasMany(u => u.OtpAuthenticators);

        builder.HasBaseType((string)null!);
    }
}
