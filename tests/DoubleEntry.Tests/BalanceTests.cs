using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class BalanceTests
{
    private static Ledger Seeded()
    {
        var l = new Ledger(Chart());
        l.Post(Entry("cap", 1, null, Dr(Cash, 10_000), Cr(Equity, 10_000)));
        l.Post(Entry("loan", 2, null, Dr(Cash, 5_000), Cr(Loan, 5_000)));
        l.Post(Entry("inv", 3, null, Dr(Receivable, 2_500), Cr(Revenue, 2_500)));
        l.Post(Entry("pay", 4, null, Dr(Cash, 1_000), Cr(Receivable, 1_000)));
        l.Post(Entry("repay", 5, null, Dr(Loan, 2_000), Cr(Cash, 2_000)));
        return l;
    }

    [Theory]
    [InlineData(Cash, 14_000)]
    [InlineData(Receivable, 1_500)]
    [InlineData(Revenue, 2_500)]
    [InlineData(Loan, 3_000)]
    [InlineData(Equity, 10_000)]
    public void Balances_are_signed_per_normal_balance(string account, long expected) =>
        Assert.Equal(Usdm(expected), Seeded().BalanceOf(account));

    [Theory]
    [InlineData(0, Cash, 0)]
    [InlineData(1, Cash, 10_000)]
    [InlineData(2, Cash, 15_000)]
    [InlineData(3, Receivable, 2_500)]
    [InlineData(4, Receivable, 1_500)]
    [InlineData(4, Cash, 16_000)]
    [InlineData(5, Cash, 14_000)]
    [InlineData(5, Loan, 3_000)]
    [InlineData(4, Loan, 5_000)]
    public void As_of_date_is_inclusive(int day, string account, long expected) =>
        Assert.Equal(Usdm(expected), Seeded().BalanceOf(account, Day(day)));

    [Fact]
    public void Intraday_as_of_boundary()
    {
        var l = Seeded();
        Assert.Equal(Usdm(10_000), l.BalanceOf(Cash, Day(2).AddTicks(-1)));
        Assert.Equal(Usdm(15_000), l.BalanceOf(Cash, Day(2)));
    }

    [Fact]
    public void Negative_balance_is_signed()
    {
        var l = new Ledger(Chart());
        l.Post(Entry("e", 1, null, Dr(Revenue, 70), Cr(Cash, 70)));
        Assert.Equal(Usdm(-70), l.BalanceOf(Cash));
        Assert.Equal(Usdm(-70), l.BalanceOf(Revenue));
    }

    [Fact]
    public void Unknown_account_balance_throws() =>
        Assert.Throws<UnknownAccountException>(() => Seeded().BalanceOf("ghost"));

    [Fact]
    public void Balance_currency_follows_the_account()
    {
        var l = new Ledger(Chart());
        Assert.Equal(Money.Zero("EUR"), l.BalanceOf(EurCash));
    }

    [Fact]
    public void Mutation_check_changing_an_amount_changes_the_balance()
    {
        var a = new Ledger(Chart());
        var b = new Ledger(Chart());
        a.Post(Sale("e", 1, 1000));
        b.Post(Sale("e", 1, 1001));
        Assert.NotEqual(a.BalanceOf(Cash), b.BalanceOf(Cash));
        Assert.NotEqual(a.BalanceOf(Revenue), b.BalanceOf(Revenue));
    }

    [Fact]
    public void Same_day_postings_all_count_for_as_of()
    {
        var l = new Ledger(Chart());
        l.Post(Sale("a", 1, 1));
        l.Post(Sale("b", 1, 2));
        Assert.Equal(Usdm(3), l.BalanceOf(Cash, Day(1)));
    }
}
