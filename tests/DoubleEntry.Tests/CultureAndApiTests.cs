using System.Globalization;
using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class CultureIndependenceTests
{
    [Theory]
    [InlineData("tr-TR")]
    [InlineData("de-DE")]
    [InlineData("ar-SA")]
    public void Behaviour_is_identical_under_other_cultures(string culture)
    {
        var saved = CultureInfo.CurrentCulture;
        var savedUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);
            Assert.Equal("INR", new Money(1, "inr").Currency);
            Assert.Equal("-1234 USD", new Money(-1234, "usd").ToString());
            Assert.Equal(12.34m, new Money(1234, "USD").ToDecimal(2));
            var l = new Ledger(Chart());
            l.Post(Sale("e", 1, 1234));
            Assert.Equal(Usdm(1234), l.BalanceOf(Cash));
            Assert.True(l.TrialBalance().IsBalanced);
            var ex = Assert.Throws<UnbalancedEntryException>(() =>
                new JournalEntry("e", Day1, "d", new[] { Dr(Cash, 1234), Cr(Revenue, 1235) }));
            Assert.Contains("1234 USD", ex.Message);
            Assert.Contains("1235 USD", ex.Message);
            Assert.Throws<UnknownAccountException>(() => Chart().Get("CASH"));
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
            CultureInfo.CurrentUICulture = savedUi;
        }
    }
}

public class PublicApiTests
{
    [Fact]
    public void Public_surface_is_exactly_the_documented_set()
    {
        var expected = new[]
        {
            "Account", "AlreadyReversedException", "BackdatedReversalException", "ChartOfAccounts", "CurrencyMismatchException", "CurrencyTotal",
            "DoubleEntryException", "DuplicateAccountException", "DuplicateEntryException", "EntryDirection",
            "EntryNotFoundException", "IJournalStore", "IdempotencyConflictException", "InMemoryJournalStore",
            "InvalidEntryException", "InvalidPostingException", "JournalEntry", "Ledger", "Money", "NormalBalance",
            "Posting", "StatementLine", "TrialBalance", "TrialBalanceLine", "UnbalancedEntryException",
            "UnknownAccountException",
        };
        var actual = typeof(Money).Assembly.GetExportedTypes().Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal);
        Assert.Equal(expected.OrderBy(n => n, StringComparer.Ordinal), actual);
        Assert.All(typeof(Money).Assembly.GetExportedTypes(), t => Assert.Equal("DoubleEntry", t.Namespace));
    }

    [Fact]
    public void All_domain_exceptions_derive_from_the_base()
    {
        Type[] types =
        {
            typeof(AlreadyReversedException), typeof(BackdatedReversalException), typeof(CurrencyMismatchException), typeof(DuplicateAccountException),
            typeof(DuplicateEntryException), typeof(EntryNotFoundException), typeof(IdempotencyConflictException),
            typeof(InvalidEntryException), typeof(InvalidPostingException), typeof(UnbalancedEntryException),
            typeof(UnknownAccountException),
        };
        Assert.All(types, t => Assert.True(typeof(DoubleEntryException).IsAssignableFrom(t)));
    }

    [Fact]
    public void Value_types_and_sealing()
    {
        Assert.True(typeof(Money).IsValueType);
        Assert.True(typeof(Ledger).IsSealed);
        Assert.True(typeof(JournalEntry).IsSealed);
        Assert.True(typeof(IJournalStore).IsInterface);
    }
}
