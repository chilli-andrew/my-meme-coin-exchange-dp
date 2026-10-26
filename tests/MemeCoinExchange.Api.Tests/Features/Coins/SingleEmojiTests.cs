using MemeCoinExchange.Features.Coins;

namespace MemeCoinExchange.Tests.Features.Coins;

public sealed class SingleEmojiTests
{
    [Theory]
    [InlineData("🔥")]
    [InlineData("🐕")]
    [InlineData("🦏")]
    [InlineData("🦓")]
    [InlineData("🪙")]
    [InlineData("🪤")]
    [InlineData("🪨")]
    [InlineData("🐸")]
    [InlineData("🕯️")]
    [InlineData("📯")]
    [InlineData("🚐")]
    [InlineData("🧶")]
    [InlineData("🥩")]
    [InlineData("🎉")]
    [InlineData("🌸")]
    [InlineData("🚦")]
    [InlineData("🐈")]
    [InlineData("💎")]
    [InlineData("😎")]
    [InlineData("🍌")]
    [InlineData("🚀")]
    [InlineData("😬")]
    [InlineData("❤️")]
    [InlineData("👍🏽")]
    [InlineData("👩‍🚀")]
    [InlineData("🇿🇦")]
    [InlineData("1️⃣")]
    public void Accepts_one_emoji(string text) => Assert.True(SingleEmoji.IsSingleEmoji(text));

    [Theory]
    [InlineData("")]
    [InlineData("🔥🔥")]
    [InlineData("B")]
    [InlineData("1")]
    [InlineData("#")]
    [InlineData("❤")]
    [InlineData("🇿")]
    [InlineData("🔥B")]
    [InlineData("é")]
    public void Rejects_anything_but_one_emoji(string text) => Assert.False(SingleEmoji.IsSingleEmoji(text));
}
