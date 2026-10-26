using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MemeCoinExchange.Features.Coins;

internal sealed class CoinConfiguration : IEntityTypeConfiguration<Coin>
{
    public void Configure(EntityTypeBuilder<Coin> coin)
    {
        coin.ToTable("coins");
        coin.HasKey(c => c.Id);
        coin.Property(c => c.Id).HasColumnName("id");
        coin.Property(c => c.Name).HasColumnName("name");
        coin.Property(c => c.Ticker).HasColumnName("ticker");
        coin.Property(c => c.Emoji).HasColumnName("emoji");
        coin.Property(c => c.TotalSupply).HasColumnName("total_supply");
        coin.Property(c => c.StartingLiquidity).HasColumnName("starting_liquidity");
        coin.Property(c => c.CreatorId).HasColumnName("creator_id");
        coin.Property(c => c.CreatedAt).HasColumnName("created_at");
        coin.Property(c => c.DelistedAt).HasColumnName("delisted_at");
        coin.HasOne<User>().WithMany().HasForeignKey(c => c.CreatorId).OnDelete(DeleteBehavior.NoAction);
        coin.HasIndex(c => c.Ticker).IsUnique().HasDatabaseName("coins_ticker_unique");
    }
}
