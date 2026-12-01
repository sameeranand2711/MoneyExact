using System.Globalization;
using System.Numerics;

namespace MoneyExact;

public static class MoneyParser
{
    public static Money ParseMinorUnits(string text, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);
        ArgumentException.ThrowIfNullOrEmpty(text);
        if (text != text.Trim()) throw new FormatException("Minor-unit text cannot contain whitespace.");
        if (text.Length > 1 && text[0] == '+') throw new FormatException("Positive signs are not accepted in serialized minor-unit text.");
        if (text.Length > 1 && text[0] == '0') throw new FormatException("Noncanonical minor-unit text contains leading zeros.");
        if (text == "-0") throw new FormatException("Negative zero is not accepted.");
        if (!text.All(c => c is >= '0' and <= '9' or '-' or '+' ) || text.IndexOfAny(new[] { '.', ' ', '\t', '\r', '\n' }) >= 0)
            throw new FormatException("Malformed minor-unit text.");
        if (!Int128.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var minor))
            throw new FormatException("Minor-unit text is outside the Int128 range.");
        return new Money(minor, currency);
    }

    public static bool TryParseMinorUnits(string? text, Currency? currency, out Money money)
    {
        money = default;
        if (currency is null || text is null) return false;
        try { money = ParseMinorUnits(text, currency); return true; }
        catch (Exception ex) when (ex is FormatException or OverflowException) { return false; }
    }

    public static bool TryParseMajorUnits(string? text, Currency? currency, RoundingMode roundingMode, out Money money)
    {
        money = default;
        if (currency is null || text is null) return false;
        try { money = Money.ParseMajor(text, currency, roundingMode); return true; }
        catch (Exception ex) when (ex is FormatException or OverflowException or ArithmeticException or ArgumentOutOfRangeException) { return false; }
    }
}
