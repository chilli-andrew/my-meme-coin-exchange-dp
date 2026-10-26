using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MemeCoinExchange.Features.Portfolio;

internal sealed class HoldingConfiguration : IEntityTypeConfiguration<Holding>
{
    public void Configure(EntityTypeBuilder<Holding> holding)
    {
        holding.ToTable("holdings");
        holding.HasKey(h => h.Id);
        holding.Property(h => h.Id).HasColumnName("id");
        holding.Property(h => h.UserId).HasColumnName("user_id");
        holding.Property(h => h.CoinId).HasColumnName("coin_id");
        // Private on Holding, which exposes it only as Rand or Coins.
        holding.Property<long>("Amount").HasColumnName("amount");
        holding.Ignore(h => h.IsRand);
        holding.Ignore(h => h.Rand);
        holding.Ignore(h => h.Coins);
        holding.HasOne<User>().WithMany().HasForeignKey(h => h.UserId).OnDelete(DeleteBehavior.NoAction);
        holding.HasOne<Coin>().WithMany().HasForeignKey(h => h.CoinId).OnDelete(DeleteBehavior.NoAction);
        // Not unique: SQLite treats null coin ids (Rand) as distinct, so it couldn't enforce one Holding per Asset.
        holding.HasIndex(h => new { h.UserId, h.CoinId }).HasDatabaseName("holdings_user_coin_idx");
    }
}
