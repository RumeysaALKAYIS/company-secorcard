using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
{
    public void Configure(EntityTypeBuilder<LoginAttempt> builder)
    {
        builder.ToTable("LoginAttempts").HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("Id").ValueGeneratedNever().IsRequired();
        builder.Property(a => a.NormalizedEmail).HasColumnName("NormalizedEmail").HasMaxLength(320).IsRequired();
        builder.Property(a => a.AttemptedAt).HasColumnName("AttemptedAt").IsRequired();
        builder.Property(a => a.CreatedDate).HasColumnName("CreatedDate").IsRequired();
        builder.Ignore(a => a.UpdatedDate);
        builder.Ignore(a => a.DeletedDate);

        builder.HasIndex(a => new { a.NormalizedEmail, a.AttemptedAt });
    }
}
