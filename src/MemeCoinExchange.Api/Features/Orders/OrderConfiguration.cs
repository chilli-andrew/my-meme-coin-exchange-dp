using MemeCoinExchange.Features.Coins;
using MemeCoinExchange.Features.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MemeCoinExchange.Features.Orders;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> order)
    {
        order.ToTable("orders");
        order.HasKey(o => o.Id);
        order.Property(o => o.Id).HasColumnName("id");
        order.Property(o => o.UserId).HasColumnName("user_id");
        order.Property(o => o.CoinId).HasColumnName("coin_id");
        order.Property(o => o.Side)
            .HasColumnName("side")
            .HasConversion(side => side == OrderSide.Buy ? "buy" : "sell", text => text == "buy" ? OrderSide.Buy : OrderSide.Sell);
        order.Property(o => o.RandAmount).HasColumnName("rand_amount");
        order.Property(o => o.CoinAmount).HasColumnName("coin_amount");
        order.Property(o => o.ReserveRand).HasColumnName("reserve_rand");
        order.Property(o => o.ReserveCoins).HasColumnName("reserve_coins");
        order.Property(o => o.CreatedAt).HasColumnName("created_at");
        order.Ignore(o => o.RecordedReserve);
        order.Ignore(o => o.RecordedPrice);
        order.HasOne<User>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.NoAction);
        order.HasOne<Coin>().WithMany().HasForeignKey(o => o.CoinId).OnDelete(DeleteBehavior.NoAction);
        order.HasIndex(o => new { o.CoinId, o.CreatedAt }).HasDatabaseName("orders_coin_created_idx");
        order.HasIndex(o => new { o.UserId, o.CreatedAt }).HasDatabaseName("orders_user_created_idx");
    }
}
