using System.Globalization;
using DoubleEntry.Internal;

namespace DoubleEntry;

/// <summary>
/// An amount in integer minor units (for example cents) tagged with an ISO 4217 style currency code.
/// Deliberately minimal ledger plumbing, not a general money library. Arithmetic is checked: overflow
/// throws <see cref="OverflowException"/> and mixing currencies throws <see cref="CurrencyMismatchException"/>.
/// </summary>
/// <remarks>The default value has no currency and is not a valid amount.</remarks>
public readonly record struct Money : IComparable<Money>
{
    /// <summary>Creates an amount.</summary>
    /// <param name="minorUnits">Amount in minor units.</param>
    /// <param name="currency">Three ASCII letters; normalized to uppercase.</param>
    public Money(long minorUnits, string currency)
    {
        MinorUnits = minorUnits;
        Currency = CurrencyCode.Normalize(currency);
    }

    /// <summary>Amount in minor units.</summary>
    public long MinorUnits { get; }

    /// <summary>Uppercase three-letter currency code.</summary>
    public string Currency { get; }

    /// <summary>True when the amount is zero.</summary>
    public bool IsZero => MinorUnits == 0;

    /// <summary>True when the amount is greater than zero.</summary>
    public bool IsPositive => MinorUnits > 0;

    /// <summary>True when the amount is less than zero.</summary>
    public bool IsNegative => MinorUnits < 0;

    /// <summary>Creates a zero amount in a currency.</summary>
    /// <param name="currency">Currency code.</param>
    /// <returns>Zero minor units.</returns>
    public static Money Zero(string currency) => new(0, currency);

    /// <summary>Returns the absolute value.</summary>
    /// <returns>The absolute amount.</returns>
    /// <exception cref="OverflowException">The amount is <see cref="long.MinValue"/>.</exception>
    public Money Abs() => MinorUnits < 0 ? -this : this;

    /// <summary>Converts to a decimal by placing the decimal point; exact for 0 to 28 places.</summary>
    /// <param name="decimalPlaces">Number of minor-unit digits (2 for USD).</param>
    /// <returns>The amount as a decimal.</returns>
    public decimal ToDecimal(int decimalPlaces)
    {
        if (decimalPlaces is < 0 or > Constants.MaxDecimalPlaces)
        {
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces));
        }

        var negative = MinorUnits < 0;
        var magnitude = negative ? (ulong)(-(MinorUnits + 1)) + 1UL : (ulong)MinorUnits;
        return new decimal((int)(magnitude & uint.MaxValue), (int)(magnitude >> 32), 0, negative, (byte)decimalPlaces);
    }

    /// <inheritdoc />
    public int CompareTo(Money other)
    {
        EnsureSameCurrency(this, other);
        return MinorUnits.CompareTo(other.MinorUnits);
    }

    /// <summary>Formats as minor units and currency, culture-invariant, for example <c>-1234 USD</c>.</summary>
    /// <returns>The formatted amount; just the minor units when the currency is unset (the default value).</returns>
    public override string ToString()
    {
        var units = MinorUnits.ToString(CultureInfo.InvariantCulture);
        return Currency is null ? units : $"{units} {Currency}";
    }

    /// <summary>Adds two same-currency amounts.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>The sum.</returns>
    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(checked(left.MinorUnits + right.MinorUnits), left.Currency);
    }

    /// <summary>Subtracts two same-currency amounts.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>The difference.</returns>
    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(checked(left.MinorUnits - right.MinorUnits), left.Currency);
    }

    /// <summary>Negates an amount.</summary>
    /// <param name="value">The operand.</param>
    /// <returns>The negated amount.</returns>
    public static Money operator -(Money value) => new(checked(-value.MinorUnits), value.Currency);

    /// <summary>Less-than within one currency.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when left is smaller.</returns>
    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;

    /// <summary>Greater-than within one currency.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when left is larger.</returns>
    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;

    /// <summary>Less-than-or-equal within one currency.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when left is not larger.</returns>
    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;

    /// <summary>Greater-than-or-equal within one currency.</summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <returns>True when left is not smaller.</returns>
    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;

    private static void EnsureSameCurrency(Money left, Money right)
    {
        if (!string.Equals(left.Currency, right.Currency, StringComparison.Ordinal))
        {
            throw new CurrencyMismatchException(left.Currency ?? string.Empty, right.Currency ?? string.Empty);
        }
    }
}
