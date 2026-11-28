namespace DoubleEntry.Tests;

internal static class Fixtures
{
    public const string Usd = "USD";
    public const string Eur = "EUR";
    public const string Cash = "cash";
    public const string Receivable = "receivable";
    public const string Revenue = "revenue";
    public const string Loan = "loan";
    public const string Equity = "equity";
    public const string EurCash = "eur-cash";

    public static readonly DateTimeOffset Day1 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset Day(int offset) => Day1.AddDays(offset - 1);

    public static Money Usdm(long minor) => new(minor, Usd);

    public static ChartOfAccounts Chart()
    {
        var chart = new ChartOfAccounts();
        chart.Add(new Account(Cash, "Cash", NormalBalance.Debit, Usd));
        chart.Add(new Account(Receivable, "Receivable", NormalBalance.Debit, Usd));
        chart.Add(new Account(Revenue, "Revenue", NormalBalance.Credit, Usd));
        chart.Add(new Account(Loan, "Loan", NormalBalance.Credit, Usd));
        chart.Add(new Account(Equity, "Equity", NormalBalance.Credit, Usd));
        chart.Add(new Account(EurCash, "EUR Cash", NormalBalance.Debit, Eur));
        return chart;
    }

    public static Posting Dr(string account, long minor, string currency = Usd) =>
        new(account, EntryDirection.Debit, new Money(minor, currency));

    public static Posting Cr(string account, long minor, string currency = Usd) =>
        new(account, EntryDirection.Credit, new Money(minor, currency));

    public static JournalEntry Entry(string id, int day, string? key, params Posting[] postings) =>
        new(id, Day(day), "entry " + id, postings, key);

    public static JournalEntry Sale(string id, int day, long minor, string? key = null) =>
        Entry(id, day, key, Dr(Cash, minor), Cr(Revenue, minor));
}
