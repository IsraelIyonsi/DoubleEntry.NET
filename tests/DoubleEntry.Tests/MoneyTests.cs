using System.Globalization;

namespace DoubleEntry.Tests;

public class MoneyTests
{
    [Theory]
    [InlineData("USD", "USD")]
    [InlineData("usd", "USD")]
    [InlineData("eUr", "EUR")]
    [InlineData("inr", "INR")]
    public void Currency_is_normalized_to_uppercase(string input, string expected) =>
        Assert.Equal(expected, new Money(1, input).Currency);

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("U1D")]
    [InlineData("US ")]
    [InlineData("\u00dcSD")]
    public void Invalid_currency_shape_throws(string input) =>
        Assert.Throws<ArgumentException>(() => new Money(1, input));

    [Fact]
    public void Null_currency_throws() =>
        Assert.Throws<ArgumentNullException>(() => new Money(1, null!));

    [Theory]
    [InlineData(100, 250, 350)]
    [InlineData(-100, 250, 150)]
    [InlineData(0, 0, 0)]
    [InlineData(long.MaxValue - 1, 1, long.MaxValue)]
    public void Addition_is_exact(long a, long b, long expected) =>
        Assert.Equal(new Money(expected, "USD"), new Money(a, "USD") + new Money(b, "USD"));

    [Theory]
    [InlineData(100, 250, -150)]
    [InlineData(250, 100, 150)]
    [InlineData(5, 5, 0)]
    public void Subtraction_is_exact(long a, long b, long expected) =>
        Assert.Equal(new Money(expected, "USD"), new Money(a, "USD") - new Money(b, "USD"));

    [Theory]
    [InlineData(5, -5)]
    [InlineData(-5, 5)]
    [InlineData(0, 0)]
    public void Negation_and_abs(long value, long negated)
    {
        var m = new Money(value, "USD");
        Assert.Equal(negated, (-m).MinorUnits);
        Assert.Equal(Math.Abs(value), m.Abs().MinorUnits);
    }

    [Fact]
    public void Overflow_throws_instead_of_wrapping()
    {
        var max = new Money(long.MaxValue, "USD");
        var min = new Money(long.MinValue, "USD");
        Assert.Throws<OverflowException>(() => max + new Money(1, "USD"));
        Assert.Throws<OverflowException>(() => min - new Money(1, "USD"));
        Assert.Throws<OverflowException>(() => -min);
        Assert.Throws<OverflowException>(() => min.Abs());
    }

    [Fact]
    public void Cross_currency_operations_throw()
    {
        var usd = new Money(1, "USD");
        var eur = new Money(1, "EUR");
        Assert.Throws<CurrencyMismatchException>(() => usd + eur);
        Assert.Throws<CurrencyMismatchException>(() => usd - eur);
        Assert.Throws<CurrencyMismatchException>(() => usd < eur);
        Assert.Throws<CurrencyMismatchException>(() => usd.CompareTo(eur));
        Assert.NotEqual(usd, eur);
    }

    [Fact]
    public void Comparisons_work_within_a_currency()
    {
        var a = new Money(1, "USD");
        var b = new Money(2, "USD");
        Assert.True(a < b);
        Assert.True(a <= b);
        Assert.True(b > a);
        Assert.True(b >= a);
        Assert.True(a <= new Money(1, "USD"));
        Assert.False(a > b);
        Assert.Equal(-1, Math.Sign(a.CompareTo(b)));
        Assert.Equal(0, a.CompareTo(new Money(1, "USD")));
    }

    [Fact]
    public void Zero_and_sign_helpers()
    {
        var z = Money.Zero("jpy");
        Assert.Equal(new Money(0, "JPY"), z);
        Assert.True(z.IsZero);
        Assert.True(new Money(1, "USD").IsPositive);
        Assert.True(new Money(-1, "USD").IsNegative);
        Assert.False(new Money(-1, "USD").IsPositive);
    }

    [Theory]
    [InlineData(123456, 2, "1234.56")]
    [InlineData(-5, 2, "-0.05")]
    [InlineData(1500, 0, "1500")]
    [InlineData(1234, 3, "1.234")]
    [InlineData(long.MaxValue, 2, "92233720368547758.07")]
    public void ToDecimal_is_exact(long minor, int places, string expected) =>
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture),
            new Money(minor, "USD").ToDecimal(places));

    [Theory]
    [InlineData(-1)]
    [InlineData(29)]
    public void ToDecimal_rejects_bad_places(int places) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(1, "USD").ToDecimal(places));

    [Fact]
    public void Equality_is_by_value_and_ToString_is_stable()
    {
        Assert.Equal(new Money(5, "usd"), new Money(5, "USD"));
        Assert.NotEqual(new Money(5, "USD"), new Money(6, "USD"));
        Assert.Equal("-1234 USD", new Money(-1234, "USD").ToString());
    }
}
