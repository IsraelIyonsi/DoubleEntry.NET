namespace DoubleEntry.Internal;

internal static class CurrencyCode
{
    private const string ShapeMessage = "Currency must be a 3-letter ASCII ISO 4217 style code.";

    public static string Normalize(string currency)
    {
        ArgumentNullException.ThrowIfNull(currency);
        if (currency.Length != Constants.CurrencyCodeLength)
        {
            throw new ArgumentException(ShapeMessage, nameof(currency));
        }

        Span<char> buffer = stackalloc char[Constants.CurrencyCodeLength];
        for (var i = 0; i < buffer.Length; i++)
        {
            var c = currency[i];
            if (c is not (>= 'A' and <= 'Z') and not (>= 'a' and <= 'z'))
            {
                throw new ArgumentException(ShapeMessage, nameof(currency));
            }

            buffer[i] = char.ToUpperInvariant(c);
        }

        return new string(buffer);
    }
}
