using MemeCoinExchange.Core.Money;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MemeCoinExchange.Core.Database;

/// <summary>Stores Rand as an INTEGER of cents.</summary>
internal sealed class RandConverter() : ValueConverter<Rand, long>(rand => rand.Cents, cents => Rand.FromCents(cents));

/// <summary>Stores Coins as an INTEGER of millionths of a Coin.</summary>
internal sealed class CoinAmountConverter()
    : ValueConverter<CoinAmount, long>(coins => coins.Millionths, millionths => CoinAmount.FromMillionths(millionths));

/// <summary>Stores an instant as an INTEGER of milliseconds since the Unix epoch, read back in UTC.</summary>
internal sealed class EpochMillisecondsConverter()
    : ValueConverter<DateTimeOffset, long>(
        instant => instant.ToUnixTimeMilliseconds(),
        milliseconds => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds));
