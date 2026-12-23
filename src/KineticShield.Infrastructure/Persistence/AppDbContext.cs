using Microsoft.EntityFrameworkCore;

namespace KineticShield.Infrastructure.Persistence;

/// <summary>
/// The EF Core session with PostgreSQL. It has no entities yet: the first ones arrive with users on Day 7.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
