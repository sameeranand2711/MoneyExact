namespace MoneyExact;

public sealed class CurrencyMismatchException : InvalidOperationException
{
    public CurrencyIdentity Left { get; }
    public CurrencyIdentity Right { get; }

    public CurrencyMismatchException(CurrencyIdentity left, CurrencyIdentity right)
        : base($"Monetary operation is incompatible between '{left.Id}' denomination version {left.DenominationVersion} and '{right.Id}' denomination version {right.DenominationVersion}.")
    {
        Left = left;
        Right = right;
    }
}
