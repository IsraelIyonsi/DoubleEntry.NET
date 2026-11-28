using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class ReversalTests
{
    [Fact]
    public void Reverse_posts_a_mirrored_compensating_entry_and_nets_to_zero()
    {
        var ledger = new Ledger(Chart());
        var original = ledger.Post(Entry("e1", 1, null, Dr(Cash, 700), Dr(Receivable, 300), Cr(Revenue, 1000)));
        var rev = ledger.Reverse("e1", "r1", Day(5));

        Assert.Equal("r1", rev.EntryId);
        Assert.Equal("e1", rev.ReversesEntryId);
        Assert.Equal(Day(5), rev.Date);
        Assert.Equal("Reversal of e1", rev.Description);
        Assert.Equal(
            new[] { (Cash, EntryDirection.Credit, 700L), (Receivable, EntryDirection.Credit, 300L), (Revenue, EntryDirection.Debit, 1000L) },
            rev.Postings.Select(p => (p.AccountId, p.Direction, p.Amount.MinorUnits)));
        Assert.Equal(Usdm(0), ledger.BalanceOf(Cash));
        Assert.Equal(Usdm(0), ledger.BalanceOf(Receivable));
        Assert.Equal(Usdm(0), ledger.BalanceOf(Revenue));
        Assert.Equal(2, ledger.Entries.Count());
        Assert.Equal(Usdm(700), original.Postings[0].Amount);
        Assert.Equal(EntryDirection.Debit, original.Postings[0].Direction);
        Assert.Null(original.ReversesEntryId);
    }

    [Fact]
    public void As_of_before_reversal_still_shows_original_effect()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 400));
        ledger.Reverse("e1", "r1", Day(10));
        Assert.Equal(Usdm(400), ledger.BalanceOf(Cash, Day(9)));
        Assert.Equal(Usdm(0), ledger.BalanceOf(Cash, Day(10)));
    }

    [Fact]
    public void Custom_description_is_used()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 400));
        Assert.Equal("oops", ledger.Reverse("e1", "r1", Day(2), "oops").Description);
    }

    [Fact]
    public void Reversing_twice_is_rejected_and_changes_nothing()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 400));
        ledger.Reverse("e1", "r1", Day(2));
        var ex = Assert.Throws<AlreadyReversedException>(() => ledger.Reverse("e1", "r2", Day(3)));
        Assert.Equal("e1", ex.EntryId);
        Assert.Equal(2, ledger.Entries.Count());
        Assert.Equal(Usdm(0), ledger.BalanceOf(Cash));
    }

    [Fact]
    public void Reverse_replay_with_same_idempotency_key_returns_the_first_reversal()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 400));
        var first = ledger.Reverse("e1", "r1", Day(2), idempotencyKey: "rk");
        var replay = ledger.Reverse("e1", "r1-retry", Day(2), idempotencyKey: "rk");
        Assert.Same(first, replay);
        Assert.Equal(2, ledger.Entries.Count());
        Assert.Equal(Usdm(0), ledger.BalanceOf(Cash));
    }

    [Fact]
    public void Reversal_of_a_reversal_restores_the_original_effect()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 400));
        ledger.Reverse("e1", "r1", Day(2));
        ledger.Reverse("r1", "rr1", Day(3));
        Assert.Equal(Usdm(400), ledger.BalanceOf(Cash));
        Assert.Equal(Usdm(400), ledger.BalanceOf(Revenue));
    }

    [Fact]
    public void Unknown_entry_and_duplicate_reversal_id_are_rejected()
    {
        var ledger = new Ledger(Chart());
        var ex = Assert.Throws<EntryNotFoundException>(() => ledger.Reverse("nope", "r1", Day(1)));
        Assert.Equal("nope", ex.EntryId);
        ledger.Post(Sale("e1", 1, 400));
        ledger.Post(Sale("e2", 1, 400));
        Assert.Throws<DuplicateEntryException>(() => ledger.Reverse("e1", "e2", Day(2)));
        Assert.Equal(Usdm(800), ledger.BalanceOf(Cash));
    }

    [Fact]
    public void Reversal_preserves_trial_balance_invariant()
    {
        var ledger = new Ledger(Chart());
        ledger.Post(Sale("e1", 1, 400));
        ledger.Reverse("e1", "r1", Day(2));
        var tb = ledger.TrialBalance();
        Assert.True(tb.IsBalanced);
        Assert.Equal(Usdm(800), tb.TotalFor("USD").Debits);
        Assert.Equal(Usdm(800), tb.TotalFor("USD").Credits);
    }
}
