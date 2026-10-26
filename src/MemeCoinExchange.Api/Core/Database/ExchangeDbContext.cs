using Microsoft.EntityFrameworkCore;

namespace MemeCoinExchange.Core.Database;

/// <summary>
/// The exchange's one database. It knows no tables itself: each feature maps the tables it owns
/// with an <see cref="IEntityTypeConfiguration{TEntity}"/> beside its entities, and reads them
/// through <see cref="DbContext.Set{TEntity}()"/>.
/// </summary>
public sealed class ExchangeDbContext(DbContextOptions<ExchangeDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ExchangeDbContext).Assembly);
}
