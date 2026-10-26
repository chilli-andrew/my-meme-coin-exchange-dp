using MemeCoinExchange.Core.Money;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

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

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Every stored amount is an SQLite INTEGER of its smallest unit, and every instant an INTEGER of Unix epoch
        // milliseconds, as in the TypeScript schema. Price and Percent are never stored: they are worked out from
        // a Reserve or from other amounts.
        configurationBuilder.Properties<Rand>().HaveConversion<RandConverter>();
        configurationBuilder.Properties<CoinAmount>().HaveConversion<CoinAmountConverter>();
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<EpochMillisecondsConverter>();

        // Each table has exactly the indexes its configuration names, as in the TypeScript schema, rather than
        // one EF adds for every foreign key.
        configurationBuilder.Conventions.Remove<ForeignKeyIndexConvention>();
    }
}
