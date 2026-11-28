namespace DoubleEntry.Tests;

public class ChartOfAccountsTests
{
    [Fact]
    public void Registers_and_resolves_accounts_in_insertion_order()
    {
        var chart = Fixtures.Chart();
        Assert.Equal(6, chart.Count);
        Assert.Equal(new[] { "cash", "receivable", "revenue", "loan", "equity", "eur-cash" },
            chart.Accounts.Select(a => a.AccountId));
        Assert.Equal(NormalBalance.Credit, chart.Get("revenue").NormalBalance);
        Assert.Equal("EUR", chart.Get("eur-cash").Currency);
        Assert.True(chart.Contains("cash"));
        Assert.False(chart.Contains("nope"));
        Assert.False(chart.Contains("CASH"));
    }

    [Fact]
    public void Duplicate_account_is_rejected()
    {
        var chart = Fixtures.Chart();
        var ex = Assert.Throws<DuplicateAccountException>(() =>
            chart.Add(new Account("cash", "Other", NormalBalance.Debit, "USD")));
        Assert.Equal("cash", ex.AccountId);
        Assert.Equal(6, chart.Count);
    }

    [Fact]
    public void Unknown_account_lookup_throws_and_TryGet_is_false()
    {
        var chart = Fixtures.Chart();
        var ex = Assert.Throws<UnknownAccountException>(() => chart.Get("nope"));
        Assert.Equal("nope", ex.AccountId);
        Assert.False(chart.TryGet("nope", out var acc));
        Assert.Null(acc);
        Assert.True(chart.TryGet("loan", out var loan));
        Assert.Equal("Loan", loan!.Name);
    }

    [Fact]
    public void Account_validates_its_fields()
    {
        Assert.Throws<ArgumentException>(() => new Account("", "n", NormalBalance.Debit, "USD"));
        Assert.Throws<ArgumentException>(() => new Account("a", " ", NormalBalance.Debit, "USD"));
        Assert.Throws<ArgumentException>(() => new Account("a", "n", NormalBalance.Debit, "US"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Account("a", "n", (NormalBalance)7, "USD"));
        Assert.Equal("USD", new Account("a", "n", NormalBalance.Debit, "usd").Currency);
    }

    [Fact]
    public void Add_null_throws() =>
        Assert.Throws<ArgumentNullException>(() => new ChartOfAccounts().Add(null!));
}
