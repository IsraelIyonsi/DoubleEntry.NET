using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class StatementTests
{
    [Fact]
    public void Running_balance_is_exact_for_a_debit_normal_account()
    {
        var l = new Ledger(Chart());
        l.Post(Entry("a", 1, null, Dr(Cash, 1000), Cr(Equity, 1000)));
        l.Post(Entry("b", 2, null, Dr(Receivable, 300), Cr(Cash, 300)));
        l.Post(Entry("c", 3, null, Dr(Cash, 50), Cr(Revenue, 50)));
        var s = l.Statement(Cash);
        Assert.Equal(new[] { "a", "b", "c" }, s.Select(x => x.EntryId));
        Assert.Equal(new long[] { 1000, 700, 750 }, s.Select(x => x.RunningBalance.MinorUnits));
        Assert.Equal(new[] { EntryDirection.Debit, EntryDirection.Credit, EntryDirection.Debit }, s.Select(x => x.Direction));
        Assert.Equal(new long[] { 1000, 300, 50 }, s.Select(x => x.Amount.MinorUnits));
        Assert.Equal(l.BalanceOf(Cash), s[^1].RunningBalance);
        Assert.Equal("entry b", s[1].Description);
        Assert.Equal(Day(2), s[1].Date);
    }

    [Fact]
    public void Running_balance_for_a_credit_normal_account_is_signed_by_normal_balance()
    {
        var l = new Ledger(Chart());
        l.Post(Entry("a", 1, null, Dr(Cash, 100), Cr(Revenue, 100)));
        l.Post(Entry("b", 2, null, Dr(Revenue, 130), Cr(Cash, 130)));
        var s = l.Statement(Revenue);
        Assert.Equal(new long[] { 100, -30 }, s.Select(x => x.RunningBalance.MinorUnits));
        Assert.Equal(l.BalanceOf(Revenue), s[^1].RunningBalance);
    }

    [Fact]
    public void Backdated_entries_are_ordered_by_date_then_posting_sequence()
    {
        var l = new Ledger(Chart());
        l.Post(Sale("late", 5, 10));
        l.Post(Sale("early", 1, 20));
        l.Post(Sale("early2", 1, 30));
        var s = l.Statement(Cash);
        Assert.Equal(new[] { "early", "early2", "late" }, s.Select(x => x.EntryId));
        Assert.Equal(new long[] { 20, 50, 60 }, s.Select(x => x.RunningBalance.MinorUnits));
    }

    [Fact]
    public void Account_with_no_activity_has_empty_statement_and_unknown_throws()
    {
        var l = new Ledger(Chart());
        Assert.Empty(l.Statement(Cash));
        Assert.Throws<UnknownAccountException>(() => l.Statement("ghost"));
    }

    [Fact]
    public void Two_legs_on_the_same_account_in_one_entry_produce_two_lines()
    {
        var l = new Ledger(Chart());
        l.Post(Entry("x", 1, null, Dr(Cash, 10), Cr(Cash, 4), Cr(Revenue, 6)));
        var s = l.Statement(Cash);
        Assert.Equal(new long[] { 10, 6 }, s.Select(x => x.RunningBalance.MinorUnits));
    }
}
