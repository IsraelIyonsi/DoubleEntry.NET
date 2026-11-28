using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class HardeningTests
{
    private const string Key = "K";
    private const int MaxIdLength = 128;

    [Fact]
    public void Reversal_dated_before_the_original_throws_with_both_dates_and_changes_nothing()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 5, 400));
        var ex = Assert.Throws<BackdatedReversalException>(() => ledger.Reverse("e1", "r1", Day(4)));
        Assert.Equal(Day(5), ex.OriginalDate);
        Assert.Equal(Day(4), ex.ReversalDate);
        Assert.IsAssignableFrom<DoubleEntryException>(ex);
        Assert.Single(ledger.Entries);
        Assert.Equal(Usdm(400), ledger.BalanceOf(Cash));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(30)]
    public void Reversal_on_or_after_the_original_date_nets_to_zero(int reversalDay)
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 5, 400));
        var rev = ledger.Reverse("e1", "r1", Day(reversalDay));
        Assert.Equal(Day(reversalDay), rev.Date);
        Assert.Equal(2, ledger.Entries.Count());
        Assert.Equal(Usdm(0), ledger.BalanceOf(Cash));
        Assert.Equal(Usdm(0), ledger.BalanceOf(Revenue));
    }

    [Fact]
    public void Idempotent_replay_compares_postings_only_and_returns_the_stored_entry()
    {
        var ledger = new Ledger(Chart());
        var original = ledger.Post(
            new JournalEntry("e1", Day(1), "first", new[] { Dr(Cash, 400), Cr(Revenue, 400) }, Key));
        var replay = ledger.Post(
            new JournalEntry("e2", Day(9), "second", new[] { Cr(Revenue, 400), Dr(Cash, 400) }, Key));

        Assert.Same(original, replay);
        Assert.Single(ledger.Entries);
        Assert.Equal("e1", replay.EntryId);
        Assert.Equal(Day(1), replay.Date);
        Assert.Equal("first", replay.Description);
        Assert.Null(ledger.Store.Find("e2"));
        Assert.Equal(Usdm(400), ledger.BalanceOf(Cash));
    }

    [Fact]
    public void Idempotent_replay_with_different_amount_still_conflicts()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 400, Key));
        Assert.Throws<IdempotencyConflictException>(() => ledger.Post(Sale("e2", 1, 401, Key)));
        Assert.Single(ledger.Entries);
    }

    [Fact]
    public void Constructing_over_a_store_with_an_unknown_account_throws()
    {
        var store = new InMemoryJournalStore();
        store.Append(Entry("e1", 1, null, Dr("ghost", 100), Cr(Revenue, 100)));
        var ex = Assert.Throws<UnknownAccountException>(() => new Ledger(Chart(), store));
        Assert.Equal("ghost", ex.AccountId);
    }

    [Fact]
    public void Constructing_over_a_store_with_a_currency_mismatch_throws()
    {
        var store = new InMemoryJournalStore();
        store.Append(Entry("e1", 1, null, Dr(Cash, 100, Eur), Cr(EurCash, 100, Eur)));
        var ex = Assert.Throws<CurrencyMismatchException>(() => new Ledger(Chart(), store));
        Assert.Equal(Usd, ex.Expected);
        Assert.Equal(Eur, ex.Actual);
    }

    [Fact]
    public void Constructing_over_a_consistent_store_succeeds_and_keeps_balances()
    {
        var store = new InMemoryJournalStore();
        store.Append(Sale("e1", 1, 250));
        var ledger = new Ledger(Chart(), store);
        Assert.Equal(Usdm(250), ledger.BalanceOf(Cash));
        Assert.Equal(new Ledger(Chart(), new InMemoryJournalStore()).Entries, Enumerable.Empty<JournalEntry>());
    }

    [Theory]
    [InlineData("a\nb")]
    [InlineData("a\tb")]
    [InlineData("a\0b")]
    [InlineData("a\u007Fb")]
    public void Ids_with_control_characters_are_rejected(string id)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Account(id, "Name", NormalBalance.Debit, Usd));
        Assert.ThrowsAny<ArgumentException>(() => Posting.Debit(id, Usdm(1)));
        Assert.ThrowsAny<ArgumentException>(() => new JournalEntry(id, Day(1), "d", new[] { Dr(Cash, 1), Cr(Revenue, 1) }));
        Assert.ThrowsAny<ArgumentException>(
            () => new JournalEntry("e1", Day(1), "d", new[] { Dr(Cash, 1), Cr(Revenue, 1) }, id));
    }

    [Fact]
    public void Ids_over_the_maximum_length_are_rejected_and_the_maximum_is_accepted()
    {
        var atMax = new string('x', MaxIdLength);
        var overMax = new string('x', MaxIdLength + 1);
        Assert.Equal(atMax, new Account(atMax, "Name", NormalBalance.Debit, Usd).AccountId);
        Assert.Equal(atMax, Posting.Debit(atMax, Usdm(1)).AccountId);
        Assert.ThrowsAny<ArgumentException>(() => new Account(overMax, "Name", NormalBalance.Debit, Usd));
        Assert.ThrowsAny<ArgumentException>(() => Posting.Credit(overMax, Usdm(1)));
        Assert.ThrowsAny<ArgumentException>(
            () => new JournalEntry(overMax, Day(1), "d", new[] { Dr(Cash, 1), Cr(Revenue, 1) }));
        Assert.ThrowsAny<ArgumentException>(
            () => new JournalEntry("e1", Day(1), "d", new[] { Dr(Cash, 1), Cr(Revenue, 1) }, overMax));
    }

    [Fact]
    public void Normal_ids_and_long_punctuated_descriptions_and_names_are_accepted()
    {
        var description = new string('d', MaxIdLength * 4) + ", with: punctuation; and\nnewline";
        var entry = new JournalEntry("e-1.2_3", Day(1), description, new[] { Dr(Cash, 1), Cr(Revenue, 1) }, "key/1:2");
        Assert.Equal(description, entry.Description);
        Assert.Equal("key/1:2", entry.IdempotencyKey);
        var name = new string('n', MaxIdLength * 2) + " (Ltd.)";
        Assert.Equal(name, new Account("acc", name, NormalBalance.Debit, Usd).Name);
    }

    [Fact]
    public void Default_money_renders_without_a_trailing_space()
    {
        Assert.Equal("0", default(Money).ToString());
        Assert.Equal("-1234 USD", new Money(-1234, "usd").ToString());
        Assert.Equal("0 USD", Money.Zero("USD").ToString());
    }
}
