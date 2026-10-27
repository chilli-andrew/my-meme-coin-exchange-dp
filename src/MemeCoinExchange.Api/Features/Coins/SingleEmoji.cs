using System.Globalization;

namespace MemeCoinExchange.Features.Coins;

/// <summary>
/// Whether some text is exactly one emoji, as JavaScript's <c>/^\p{RGI_Emoji}$/v</c> decides in the TypeScript
/// app. .NET has no emoji property, so this checks the common shapes by hand: one grapheme that starts with an emoji
/// shown as an emoji by default, or with a symbol that the emoji variation selector (U+FE0F) turns into one, or a
/// keycap. Digits, letters and <c>#</c> alone are not emoji.
/// </summary>
internal static class SingleEmoji
{
    private const int VariationSelector16 = 0xFE0F;
    private const int CombiningKeycap = 0x20E3;
    private const int FirstRegionalIndicator = 0x1F1E6;
    private const int LastRegionalIndicator = 0x1F1FF;

    // Unicode's Emoji_Presentation=Yes ranges: code points that are emoji with nothing after them.
    private static readonly (int First, int Last)[] EmojiPresentation =
    [
        (0x231A, 0x231B), (0x23E9, 0x23EC), (0x23F0, 0x23F0), (0x23F3, 0x23F3), (0x25FD, 0x25FE),
        (0x2614, 0x2615), (0x2648, 0x2653), (0x267F, 0x267F), (0x2693, 0x2693), (0x26A1, 0x26A1),
        (0x26AA, 0x26AB), (0x26BD, 0x26BE), (0x26C4, 0x26C5), (0x26CE, 0x26CE), (0x26D4, 0x26D4),
        (0x26EA, 0x26EA), (0x26F2, 0x26F3), (0x26F5, 0x26F5), (0x26FA, 0x26FA), (0x26FD, 0x26FD),
        (0x2705, 0x2705), (0x270A, 0x270B), (0x2728, 0x2728), (0x274C, 0x274C), (0x274E, 0x274E),
        (0x2753, 0x2755), (0x2757, 0x2757), (0x2795, 0x2797), (0x27B0, 0x27B0), (0x27BF, 0x27BF),
        (0x2B1B, 0x2B1C), (0x2B50, 0x2B50), (0x2B55, 0x2B55), (0x1F004, 0x1F004), (0x1F0CF, 0x1F0CF),
        (0x1F18E, 0x1F18E), (0x1F191, 0x1F19A), (0x1F1E6, 0x1F1FF), (0x1F201, 0x1F201), (0x1F21A, 0x1F21A),
        (0x1F22F, 0x1F22F), (0x1F232, 0x1F236), (0x1F238, 0x1F23A), (0x1F250, 0x1F251), (0x1F300, 0x1F320),
        (0x1F32D, 0x1F335), (0x1F337, 0x1F37C), (0x1F37E, 0x1F393), (0x1F3A0, 0x1F3CA), (0x1F3CF, 0x1F3D3),
        (0x1F3E0, 0x1F3F0), (0x1F3F4, 0x1F3F4), (0x1F3F8, 0x1F43E), (0x1F440, 0x1F440), (0x1F442, 0x1F4FC),
        (0x1F4FF, 0x1F53D), (0x1F54B, 0x1F54E), (0x1F550, 0x1F567), (0x1F57A, 0x1F57A), (0x1F595, 0x1F596),
        (0x1F5A4, 0x1F5A4), (0x1F5FB, 0x1F64F), (0x1F680, 0x1F6C5), (0x1F6CC, 0x1F6CC), (0x1F6D0, 0x1F6D2),
        (0x1F6D5, 0x1F6D7), (0x1F6DC, 0x1F6DF), (0x1F6EB, 0x1F6EC), (0x1F6F4, 0x1F6FC), (0x1F7E0, 0x1F7EB),
        (0x1F7F0, 0x1F7F0), (0x1F90C, 0x1F93A), (0x1F93C, 0x1F945), (0x1F947, 0x1F9FF), (0x1FA70, 0x1FA7C),
        (0x1FA80, 0x1FA89), (0x1FA8F, 0x1FAC6), (0x1FACE, 0x1FADC), (0x1FADF, 0x1FAE9), (0x1FAF0, 0x1FAF8),
    ];

    // Where the symbols live that U+FE0F shows as emoji, such as 🕯️, ❤️ and ☀️ (Emoji=Yes, Emoji_Presentation=No).
    private static readonly (int First, int Last)[] EmojiWithVariationSelector =
    [
        (0x00A9, 0x00A9), (0x00AE, 0x00AE), (0x203C, 0x203C), (0x2049, 0x2049), (0x2122, 0x2122),
        (0x2139, 0x2139), (0x2194, 0x21AA), (0x2300, 0x23FF), (0x24C2, 0x24C2), (0x25AA, 0x27BF),
        (0x2934, 0x2935), (0x2B05, 0x2B07), (0x3030, 0x3030), (0x303D, 0x303D), (0x3297, 0x3297),
        (0x3299, 0x3299), (0x1F000, 0x1FAFF),
    ];

    public static bool IsSingleEmoji(string text)
    {
        if (text.Length == 0 || new StringInfo(text).LengthInTextElements != 1)
        {
            return false;
        }

        var runes = text.EnumerateRunes().Select(rune => rune.Value).ToArray();
        var first = runes[0];
        var second = runes.Length > 1 ? runes[1] : -1;

        if (IsRegionalIndicator(first))
        {
            // A flag is a pair of regional indicators; one alone is not an emoji.
            return runes.Length == 2 && IsRegionalIndicator(second);
        }
        if (IsKeycapBase(first))
        {
            return runes is [_, VariationSelector16, CombiningKeycap];
        }
        return In(EmojiPresentation, first)
            || (second == VariationSelector16 && In(EmojiWithVariationSelector, first));
    }

    private static bool IsRegionalIndicator(int codePoint) =>
        codePoint is >= FirstRegionalIndicator and <= LastRegionalIndicator;

    private static bool IsKeycapBase(int codePoint) => codePoint is '#' or '*' or (>= '0' and <= '9');

    private static bool In((int First, int Last)[] ranges, int codePoint) =>
        ranges.Any(range => codePoint >= range.First && codePoint <= range.Last);
}
