using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class LedgerPostingTests
{
    [Fact]
    public void Post_appends_and_updates_balances_exactly()
    {
        var ledger = new Ledger(Chart());
        var posted = ledger.Post(Sale("e1", 1, 1250));
        Assert.Equal("e1", posted.EntryId);
        Assert.Single(ledger.Entries);
        Assert.Equal(Usdm(1250), ledger.BalanceOf(Cash));
        Assert.Equal(Usdm(1250), ledger.BalanceOf(Revenue));
        Assert.Equal(Usdm(0), ledger.BalanceOf(Loan));
    }

    [Fact]
    public void Unknown_account_is_rejected_and_nothing_is_posted()
    {
        var ledger = new Ledger(Chart());
        var bad = Entry("e1", 1, null, Dr(Cash, 5), Cr("ghost", 5));
        var ex = Assert.Throws<UnknownAccountException>(() => ledger.Post(bad));
        Assert.Equal("ghost", ex.AccountId);
        Assert.Empty(ledger.Entries);
        Assert.Equal(Usdm(0), ledger.BalanceOf(Cash));
    }

    [Fact]
    public void Posting_currency_must_match_account_currency()
    {
        var ledger = new Ledger(Chart());
        var bad = Entry("e1", 1, null, Dr(EurCash, 5), Cr(Revenue, 5));
        var ex = Assert.Throws<CurrencyMismatchException>(() => ledger.Post(bad));
        Assert.Equal("EUR", ex.Expected);
        Assert.Equal("USD", ex.Actual);
        Assert.Empty(ledger.Entries);
        var good = Entry("e3", 1, null, Dr(EurCash, 5, Eur), Cr(EurCash, 5, Eur));
        ledger.Post(good);
        Assert.Equal(Money.Zero(Eur), ledger.BalanceOf(EurCash));
    }

    [Fact]
    public void Duplicate_entry_id_without_key_is_rejected()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 100));
        var ex = Assert.Throws<DuplicateEntryException>(() => ledger.Post(Sale("e1", 2, 100)));
        Assert.Equal("e1", ex.EntryId);
        Assert.Equal(Usdm(100), ledger.BalanceOf(Cash));
        Assert.Single(ledger.Entries);
    }

    [Fact]
    public void Same_idempotency_key_twice_posts_once_and_returns_the_original()
    {
        var ledger = new Ledger(Chart());
        var first = ledger.Post(Sale("e1", 1, 500, "key-1"));
        var replay = ledger.Post(Sale("e2-retry", 2, 500, "key-1"));
        Assert.Same(first, replay);
        Assert.Single(ledger.Entries);
        Assert.Equal(Usdm(500), ledger.BalanceOf(Cash));
        Assert.Equal(Usdm(500), ledger.BalanceOf(Revenue));
        Assert.Null(ledger.Store.Find("e2-retry"));
    }

    [Fact]
    public void Same_key_with_different_postings_is_a_conflict()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 500, "key-1"));
        var ex = Assert.Throws<IdempotencyConflictException>(() => ledger.Post(Sale("e2", 1, 501, "key-1")));
        Assert.Equal("key-1", ex.IdempotencyKey);
        Assert.Equal(Usdm(500), ledger.BalanceOf(Cash));
        Assert.Throws<IdempotencyConflictException>(() =>
            ledger.Post(Entry("e3", 1, "key-1", Dr(Receivable, 500), Cr(Revenue, 500))));
    }

    [Fact]
    public void Distinct_keys_post_independently()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 500, "a"));
        ledger.Post(Sale("e2", 1, 500, "b"));
        Assert.Equal(2, ledger.Entries.Count());
        Assert.Equal(Usdm(1000), ledger.BalanceOf(Cash));
    }

    [Fact]
    public void Posting_order_of_legs_does_not_defeat_idempotency()
    {
        var ledger = new Ledger(Chart());
        var a = Entry("e1", 1, "k", Dr(Cash, 5), Cr(Revenue, 5));
        var b = Entry("e2", 1, "k", Cr(Revenue, 5), Dr(Cash, 5));
        Assert.Same(a, ledger.Post(a));
        Assert.Same(a, ledger.Post(b));
    }

    [Fact]
    public void Post_null_throws() =>
        Assert.Throws<ArgumentNullException>(() => new Ledger(Chart()).Post(null!));

    [Fact]
    public void Ledger_rejects_null_dependencies()
    {
        Assert.Throws<ArgumentNullException>(() => new Ledger(null!));
        Assert.Throws<ArgumentNullException>(() => new Ledger(Chart(), null!));
    }

    [Fact]
    public void Ledger_uses_the_supplied_store_through_the_seam()
    {
        var store = new InMemoryJournalStore();
        var ledger = new Ledger(Chart(), store);
        ledger.Post(Sale("e1", 1, 10, "k"));
        Assert.NotNull(store.Find("e1"));
        Assert.NotNull(store.FindByIdempotencyKey("k"));
        var rehydrated = new Ledger(Chart(), store);
        Assert.Equal(Usdm(10), rehydrated.BalanceOf(Cash));
    }
}
