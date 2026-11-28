using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class TrialBalanceTests
{
    [Fact]
    public void Empty_ledger_lists_every_account_with_zero_and_is_balanced()
    {
        var tb = new Ledger(Chart()).TrialBalance();
        Assert.Equal(6, tb.Lines.Count);
        Assert.All(tb.Lines, l => Assert.True(l.Debits.IsZero && l.Credits.IsZero && l.Balance.IsZero));
        Assert.True(tb.IsBalanced);
    }

    [Fact]
    public void Exact_per_account_and_total_figures()
    {
        var l = new Ledger(Chart());
        l.Post(Entry("1", 1, null, Dr(Cash, 700), Dr(Receivable, 300), Cr(Revenue, 1000)));
        l.Post(Entry("2", 2, null, Dr(Revenue, 100), Cr(Cash, 100)));
        var tb = l.TrialBalance();

        var cash = tb.Lines.Single(x => x.AccountId == Cash);
        Assert.Equal(Usdm(700), cash.Debits);
        Assert.Equal(Usdm(100), cash.Credits);
        Assert.Equal(Usdm(600), cash.Balance);
        Assert.Equal("Cash", cash.Name);
        Assert.Equal(NormalBalance.Debit, cash.NormalBalance);

        var rev = tb.Lines.Single(x => x.AccountId == Revenue);
        Assert.Equal(Usdm(100), rev.Debits);
        Assert.Equal(Usdm(1000), rev.Credits);
        Assert.Equal(Usdm(900), rev.Balance);

        var total = tb.TotalFor("USD");
        Assert.Equal(Usdm(1100), total.Debits);
        Assert.Equal(Usdm(1100), total.Credits);
        Assert.True(total.IsBalanced);
        Assert.True(tb.IsBalanced);
    }

    [Fact]
    public void Totals_are_grouped_per_currency_in_ordinal_order()
    {
        var l = new Ledger(Chart());
        l.Post(Sale("u", 1, 50));
        l.Post(Entry("e", 1, null, Dr(EurCash, 20, Eur), Cr(EurCash, 20, Eur)));
        var tb = l.TrialBalance();
        Assert.Equal(new[] { "EUR", "USD" }, tb.Totals.Select(t => t.Currency));
        Assert.Equal(Usdm(50), tb.TotalFor("USD").Debits);
        Assert.Equal(new Money(20, "EUR"), tb.TotalFor("EUR").Debits);
        Assert.Throws<ArgumentException>(() => tb.TotalFor("GBP"));
    }

    [Fact]
    public void As_of_trial_balance_filters_by_date()
    {
        var l = new Ledger(Chart());
        l.Post(Sale("a", 1, 10));
        l.Post(Sale("b", 5, 90));
        var tb = l.TrialBalance(Day(3));
        Assert.Equal(Usdm(10), tb.TotalFor("USD").Debits);
        Assert.Equal(Usdm(100), l.TrialBalance().TotalFor("USD").Debits);
    }

    [Fact]
    public void Currency_total_flags_imbalance_when_constructed_unbalanced()
    {
        Assert.False(new CurrencyTotal("USD", Usdm(2), Usdm(3)).IsBalanced);
        Assert.True(new CurrencyTotal("USD", Usdm(3), Usdm(3)).IsBalanced);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(42)]
    [InlineData(1337)]
    [InlineData(20260101)]
    public void Fuzz_any_sequence_of_balanced_entries_keeps_debits_equal_to_credits(int seed)
    {
        var rng = new Random(seed);
        string[] accounts = { Cash, Receivable, Revenue, Loan, Equity };
        var ledger = new Ledger(Chart());
        var expectedDebits = new Dictionary<string, long>();
        var expectedCredits = new Dictionary<string, long>();
        long grand = 0;

        for (var i = 0; i < 300; i++)
        {
            var total = rng.Next(1, 1_000_000);
            var debitLegs = Split(rng, total, rng.Next(1, 5));
            var creditLegs = Split(rng, total, rng.Next(1, 5));
            var postings = new List<Posting>();
            foreach (var d in debitLegs)
            {
                var a = accounts[rng.Next(accounts.Length)];
                postings.Add(Dr(a, d));
                expectedDebits[a] = expectedDebits.GetValueOrDefault(a) + d;
            }
            foreach (var c in creditLegs)
            {
                var a = accounts[rng.Next(accounts.Length)];
                postings.Add(Cr(a, c));
                expectedCredits[a] = expectedCredits.GetValueOrDefault(a) + c;
            }
            grand += total;
            ledger.Post(new JournalEntry("e" + i, Day(1 + rng.Next(30)), "fuzz", postings));
            if (i % 7 == 0)
            {
                ledger.Reverse("e" + i, "r" + i, Day(40));
                foreach (var p in postings)
                {
                    var dict = p.Direction == EntryDirection.Debit ? expectedCredits : expectedDebits;
                    dict[p.AccountId] = dict.GetValueOrDefault(p.AccountId) + p.Amount.MinorUnits;
                }
                grand += total;
            }
        }

        var tb = ledger.TrialBalance();
        Assert.True(tb.IsBalanced);
        var t = tb.TotalFor("USD");
        Assert.Equal(t.Debits, t.Credits);
        Assert.Equal(grand, t.Debits.MinorUnits);
        foreach (var line in tb.Lines.Where(x => x.Debits.Currency == "USD"))
        {
            Assert.Equal(expectedDebits.GetValueOrDefault(line.AccountId), line.Debits.MinorUnits);
            Assert.Equal(expectedCredits.GetValueOrDefault(line.AccountId), line.Credits.MinorUnits);
        }

        var usdLines = tb.Lines.Where(x => x.Balance.Currency == "USD").ToList();
        var debitNormal = usdLines.Where(x => x.NormalBalance == NormalBalance.Debit).Sum(x => x.Balance.MinorUnits);
        var creditNormal = usdLines.Where(x => x.NormalBalance == NormalBalance.Credit).Sum(x => x.Balance.MinorUnits);
        Assert.Equal(creditNormal, debitNormal);
    }

    private static List<long> Split(Random rng, long total, int parts)
    {
        parts = (int)Math.Min(parts, total);
        var cuts = new SortedSet<long>();
        while (cuts.Count < parts - 1) cuts.Add(rng.NextInt64(1, total));
        var result = new List<long>();
        long prev = 0;
        foreach (var c in cuts) { result.Add(c - prev); prev = c; }
        result.Add(total - prev);
        return result;
    }
}
