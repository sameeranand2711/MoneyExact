using System.Globalization;
using System.Numerics;
using System.Text;

namespace MoneyExact;

public enum MoneyDisplay
{
    CurrencyCode,
    CurrencySymbol,
    AmountOnly
}

public sealed class MoneyFormatter
{
    public string Format(Money money, CultureInfo culture, MoneyDisplay display = MoneyDisplay.CurrencyCode,
        int? decimalPrecision = null, RoundingMode? roundingMode = null)
    {
        money.EnsureValid();
        ArgumentNullException.ThrowIfNull(culture);
        var targetPrecision = decimalPrecision ?? money.Currency.Definition.Precision;
        if (targetPrecision is < 0 or > 18) throw new ArgumentOutOfRangeException(nameof(decimalPrecision));

        Money rendered = money;
        if (targetPrecision < money.Currency.Definition.Precision)
        {
            var mode = roundingMode ?? RoundingMode.Exact;
            rendered = MoneyRounding.Round(money, targetPrecision, mode);
        }

        var nfi = (NumberFormatInfo)culture.NumberFormat.Clone();
        var negative = rendered.MinorUnits < 0;
        var magnitude = negative ? -(BigInteger)rendered.MinorUnits : (BigInteger)rendered.MinorUnits;
        BigInteger integer;
        BigInteger fraction;
        if (targetPrecision < rendered.Currency.Definition.Precision)
        {
            var scaleDrop = BigInteger.Pow(10, rendered.Currency.Definition.Precision - targetPrecision);
            var targetMinor = magnitude / scaleDrop;
            var targetScale = BigInteger.Pow(10, targetPrecision);
            integer = BigInteger.DivRem(targetMinor, targetScale, out fraction);
        }
        else
        {
            var scale = BigInteger.Pow(10, rendered.Currency.Definition.Precision);
            integer = BigInteger.DivRem(magnitude, scale, out fraction);
            if (targetPrecision > rendered.Currency.Definition.Precision)
                fraction *= BigInteger.Pow(10, targetPrecision - rendered.Currency.Definition.Precision);
        }
        var integerText = integer.ToString("N0", culture);
        var fractionText = targetPrecision == 0
            ? ""
            : fraction.ToString("D" + targetPrecision, CultureInfo.InvariantCulture).PadLeft(targetPrecision, '0');
        var number = integerText;
        if (targetPrecision > 0)
            number += nfi.NumberDecimalSeparator + fractionText;

        if (negative)
        {
            number = nfi.NegativeSign + number;
        }
        if (display == MoneyDisplay.AmountOnly) return number;
        var prefix = display == MoneyDisplay.CurrencySymbol
            ? (money.Currency.Definition.Symbol ?? money.Currency.Definition.Code)
            : money.Currency.Definition.Code;
        return prefix + " " + number;
    }
}
