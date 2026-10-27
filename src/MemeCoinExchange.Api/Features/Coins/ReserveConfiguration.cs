using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MemeCoinExchange.Features.Coins;

internal sealed class ReserveConfiguration : IEntityTypeConfiguration<Reserve>
{
    public void Configure(EntityTypeBuilder<Reserve> reserve)
    {
        reserve.ToTable("reserves");
        reserve.HasKey(r => r.CoinId);
        reserve.Property(r => r.CoinId).HasColumnName("coin_id").ValueGeneratedNever();
        reserve.Property(r => r.Rand).HasColumnName("rand");
        reserve.Property(r => r.Coins).HasColumnName("coins");
        reserve.Ignore(r => r.Amounts);
        reserve.Ignore(r => r.Price);
        reserve.HasOne<Coin>().WithOne().HasForeignKey<Reserve>(r => r.CoinId).OnDelete(DeleteBehavior.NoAction);
    }
}
