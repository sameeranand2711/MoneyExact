using System.Globalization;
using System.Numerics;

namespace MoneyExact;

public static class MoneyParser
{
    public static Money ParseMinorUnits(string text, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0) throw new FormatException("Minor-unit text cannot be empty.");

        var firstDigit = text[0] == '-' ? 1 : 0;
        if (firstDigit == text.Length ||
            text.AsSpan(firstDigit).IndexOfAnyExceptInRange('0', '9') >= 0)
            throw new FormatException("Malformed minor-unit text.");
        if (firstDigit == 1 && text == "-0")
            throw new FormatException("Negative zero is not accepted.");
        if (text[firstDigit] == '0' && text.Length - firstDigit > 1)
            throw new FormatException("Noncanonical minor-unit text contains leading zeros.");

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
