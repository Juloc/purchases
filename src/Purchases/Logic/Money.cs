using System.Globalization;

namespace Purchases.Logic;

/// <summary>Money as whole cents in a bigint. Pure: no database, no page.</summary>
public static class Money
{
    private const long Max = 9_999_999_999_00;     // ten billion: far above any purchase, far below the range of a bigint

    /// <summary>
    /// Reads what a person types: "1.290,50", "1290.50", "1290", "12,5", "1.290", "1,290.50", with or without a euro sign and spaces. The last separator of a text with both is the decimal one; a single separator
    /// followed by exactly three digits (and not after a leading 0) is a thousands mark ("1.290" is 1290 euro), else it is the decimal one. Empty or wrong text is false; a negative amount is wrong.
    /// </summary>
    public static bool TryParse(string? text, out long cents)
    {
        cents = 0;
        if (text is null) return false;
        var s = string.Concat(text.Replace("€", "").Replace("EUR", "", StringComparison.OrdinalIgnoreCase).Where(ch => !char.IsWhiteSpace(ch)));
        if (s.Length == 0) return false;
        foreach (var ch in s) if (!(char.IsAsciiDigit(ch) || ch is '.' or ',')) return false;
        var lastDot = s.LastIndexOf('.');
        var lastComma = s.LastIndexOf(',');
        var decimalAt = -1;
        if (lastDot >= 0 && lastComma >= 0) decimalAt = Math.Max(lastDot, lastComma);
        else if (lastDot >= 0 || lastComma >= 0)
        {
            var sep = lastDot >= 0 ? '.' : ',';
            var at = Math.Max(lastDot, lastComma);
            var count = s.Count(c => c == sep);
            var after = s.Length - at - 1;
            var thousands = count > 1 || (after == 3 && !s.StartsWith('0'));
            if (!thousands) decimalAt = at;
        }
        string whole, frac;
        if (decimalAt >= 0) { whole = s[..decimalAt]; frac = s[(decimalAt + 1)..]; }
        else { whole = s; frac = ""; }
        // what is left of the decimal mark may hold thousands marks of the other kind only
        whole = whole.Replace(".", "").Replace(",", "");
        if (frac.Contains('.') || frac.Contains(',') || frac.Length > 2) return false;
        if (whole.Length == 0 && frac.Length == 0) return false;
        if (whole.Length == 0) whole = "0";
        if (!long.TryParse(whole, NumberStyles.None, CultureInfo.InvariantCulture, out var euros)) return false;
        var f = frac.Length == 0 ? 0 : int.Parse(frac.PadRight(2, '0'), CultureInfo.InvariantCulture);
        if (euros > Max / 100) return false;
        cents = euros * 100 + f;
        return true;
    }

    /// <summary>The text for a form field: "1290,50" or "1290" (no thousands mark, so it reads back the same way).</summary>
    public static string ForField(long cents) => (cents % 100 == 0 ? (cents / 100).ToString(CultureInfo.InvariantCulture) : (cents / 100).ToString(CultureInfo.InvariantCulture) + "," + (cents % 100).ToString("00", CultureInfo.InvariantCulture));
}
