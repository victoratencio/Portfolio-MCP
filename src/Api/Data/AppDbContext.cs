using Microsoft.EntityFrameworkCore;

namespace Portfolio.Api.Data;

/// <summary>Sin entidades todavía: se agregan al definir el dominio.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
