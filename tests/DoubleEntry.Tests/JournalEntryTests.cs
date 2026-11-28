using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class JournalEntryTests
{
    [Fact]
    public void Balanced_entry_is_constructed_and_exposes_values()
    {
        var e = new JournalEntry("e1", Day(3), "sale", new[] { Dr(Cash, 700), Dr(Receivable, 300), Cr(Revenue, 1000) }, "k1");
        Assert.Equal("e1", e.EntryId);
        Assert.Equal(Day(3), e.Date);
        Assert.Equal("sale", e.Description);
        Assert.Equal("k1", e.IdempotencyKey);
        Assert.Null(e.ReversesEntryId);
        Assert.Equal(3, e.Postings.Count);
        Assert.Equal("USD", e.Currency);
        Assert.Equal(Usdm(1000), e.TotalDebits);
        Assert.Equal(Usdm(1000), e.TotalCredits);
    }

    [Fact]
    public void Postings_are_a_defensive_copy()
    {
        var source = new List<Posting> { Dr(Cash, 5), Cr(Revenue, 5) };
        var e = new JournalEntry("e1", Day1, "d", source);
        source.Add(Dr(Cash, 999));
        Assert.Equal(2, e.Postings.Count);
        Assert.Equal(Usdm(5), e.TotalDebits);
    }

    public static IEnumerable<object[]> UnbalancedCases()
    {
        yield return new object[] { new[] { Dr(Cash, 100), Cr(Revenue, 99) }, 100L, 99L };
        yield return new object[] { new[] { Dr(Cash, 100), Cr(Revenue, 101) }, 100L, 101L };
        yield return new object[] { new[] { Dr(Cash, 1), Dr(Receivable, 1), Cr(Revenue, 3) }, 2L, 3L };
        yield return new object[] { new[] { Dr(Cash, 100), Dr(Receivable, 50) }, 150L, 0L };
    }

    [Theory]
    [MemberData(nameof(UnbalancedCases))]
    public void Unbalanced_entry_is_rejected_with_exact_totals(Posting[] postings, long debits, long credits)
    {
        var ex = Assert.Throws<UnbalancedEntryException>(() => new JournalEntry("e", Day1, "d", postings));
        Assert.Equal(debits, ex.TotalDebits.MinorUnits);
        Assert.Equal(credits, ex.TotalCredits.MinorUnits);
    }

    [Fact]
    public void Tampering_one_amount_flips_a_balanced_entry_to_rejected()
    {
        Assert.NotNull(new JournalEntry("e", Day1, "d", new[] { Dr(Cash, 100), Cr(Revenue, 100) }));
        Assert.Throws<UnbalancedEntryException>(() =>
            new JournalEntry("e", Day1, "d", new[] { Dr(Cash, 100), Cr(Revenue, 101) }));
    }

    [Fact]
    public void Fewer_than_two_postings_is_rejected()
    {
        Assert.Throws<InvalidEntryException>(() => new JournalEntry("e", Day1, "d", Array.Empty<Posting>()));
        Assert.Throws<InvalidEntryException>(() => new JournalEntry("e", Day1, "d", new[] { Dr(Cash, 1) }));
    }

    [Fact]
    public void Mixed_currency_postings_are_rejected()
    {
        var ex = Assert.Throws<CurrencyMismatchException>(() =>
            new JournalEntry("e", Day1, "d", new[] { Dr(Cash, 100), Cr(EurCash, 100, Eur) }));
        Assert.Equal("USD", ex.Expected);
        Assert.Equal("EUR", ex.Actual);
    }

    [Fact]
    public void Same_currency_non_usd_entry_is_fine()
    {
        var e = new JournalEntry("e", Day1, "d", new[] { Dr(EurCash, 100, Eur), Cr(EurCash, 100, Eur) });
        Assert.Equal("EUR", e.Currency);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Non_positive_posting_is_rejected(long amount)
    {
        Assert.Throws<InvalidPostingException>(() => Dr(Cash, amount));
        Assert.Throws<InvalidPostingException>(() => Cr(Cash, amount));
    }

    [Fact]
    public void Structural_argument_validation()
    {
        var ok = new[] { Dr(Cash, 1), Cr(Revenue, 1) };
        Assert.Throws<ArgumentException>(() => new JournalEntry("", Day1, "d", ok));
        Assert.Throws<ArgumentException>(() => new JournalEntry("e", Day1, "d", ok, " "));
        Assert.Throws<ArgumentNullException>(() => new JournalEntry("e", Day1, "d", null!));
        Assert.Throws<ArgumentNullException>(() => new JournalEntry("e", Day1, null!, ok));
        Assert.Throws<ArgumentNullException>(() => new JournalEntry("e", Day1, "d", new Posting[] { null!, null! }));
    }

    [Fact]
    public void Posting_helpers_and_validation()
    {
        var p = Posting.Debit("cash", Usdm(5));
        Assert.Equal(EntryDirection.Debit, p.Direction);
        Assert.Equal(EntryDirection.Credit, Posting.Credit("cash", Usdm(5)).Direction);
        Assert.Throws<ArgumentException>(() => Posting.Debit("", Usdm(5)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Posting("a", (EntryDirection)9, Usdm(5)));
        Assert.Throws<InvalidPostingException>(() => new Posting("a", EntryDirection.Debit, default));
    }

    [Fact]
    public void Overflowing_totals_throw_rather_than_wrap()
    {
        var big = long.MaxValue;
        Assert.Throws<OverflowException>(() =>
            new JournalEntry("e", Day1, "d", new[] { Dr(Cash, big), Dr(Receivable, 1), Cr(Revenue, big), Cr(Loan, 1) }));
    }
}
