using eMovies.Modules.Identity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eMovies.Modules.Identity.Persistence.Configurations;

public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("user_profiles");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.KeycloakUserId).HasMaxLength(64).IsRequired();
        builder.Property(p => p.UserName).HasMaxLength(128).IsRequired();
        builder.Property(p => p.Email).HasMaxLength(256);
        builder.Property(p => p.DisplayName).HasMaxLength(200);
        builder.Property(p => p.PreferredLanguage).HasMaxLength(10);
        builder.Property(p => p.AvatarUrl).HasMaxLength(500);
        builder.Property(p => p.CreatedBy).HasMaxLength(64);
        builder.Property(p => p.UpdatedBy).HasMaxLength(64);
        builder.Property(p => p.Version).IsRowVersion();

        builder.HasIndex(p => p.KeycloakUserId).IsUnique();
        builder.HasIndex(p => p.Email);
    }
}
