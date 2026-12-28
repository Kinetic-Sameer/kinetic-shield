using KineticShield.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KineticShield.Infrastructure.Identity;

/// <summary>
/// Adds the roles through a migration, so every environment has them. The ids are fixed,
/// because EF Core would see a new value as a change that needs another migration.
/// </summary>
internal sealed class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder) => builder.HasData(
        Role("0199d3a0-0000-7000-8000-000000000001", Roles.Admin),
        Role("0199d3a0-0000-7000-8000-000000000002", Roles.Auditor),
        Role("0199d3a0-0000-7000-8000-000000000003", Roles.Owner));

    private static IdentityRole<Guid> Role(string id, string name) => new(name)
    {
        Id = Guid.Parse(id),
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id,
    };
}
