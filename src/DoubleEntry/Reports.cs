namespace DoubleEntry;

/// <summary>One line of an account statement.</summary>
/// <param name="EntryId">Journal entry id.</param>
/// <param name="Date">Entry date.</param>
/// <param name="Description">Entry description.</param>
/// <param name="Direction">Direction of the posting on this account.</param>
/// <param name="Amount">Posting amount.</param>
/// <param name="RunningBalance">Balance after this line, signed per the account's normal balance.</param>
public sealed record StatementLine(
    string EntryId,
    DateTimeOffset Date,
    string Description,
    EntryDirection Direction,
    Money Amount,
    Money RunningBalance);

/// <summary>Trial balance row for one account.</summary>
/// <param name="AccountId">Account id.</param>
/// <param name="Name">Account name.</param>
/// <param name="NormalBalance">Account normal balance.</param>
/// <param name="Debits">Total debits posted.</param>
/// <param name="Credits">Total credits posted.</param>
/// <param name="Balance">Net balance signed per the normal balance.</param>
public sealed record TrialBalanceLine(
    string AccountId,
    string Name,
    NormalBalance NormalBalance,
    Money Debits,
    Money Credits,
    Money Balance);

/// <summary>Debit and credit totals for one currency.</summary>
/// <param name="Currency">Currency code.</param>
/// <param name="Debits">Total debits.</param>
/// <param name="Credits">Total credits.</param>
public sealed record CurrencyTotal(string Currency, Money Debits, Money Credits)
{
    /// <summary>True when total debits equal total credits.</summary>
    public bool IsBalanced => Debits == Credits;
}

/// <summary>Per-account debit and credit totals with per-currency grand totals.</summary>
/// <remarks>
/// Per-account and per-currency aggregates use checked arithmetic and throw <see cref="OverflowException"/>
/// (fail-loud) if cumulative totals exceed the <see cref="long"/> range.
/// </remarks>
public sealed class TrialBalance
{
    internal TrialBalance(IReadOnlyList<TrialBalanceLine> lines, IReadOnlyList<CurrencyTotal> totals)
    {
        Lines = lines;
        Totals = totals;
    }

    /// <summary>One line per chart account, in chart order.</summary>
    public IReadOnlyList<TrialBalanceLine> Lines { get; }

    /// <summary>Grand totals per currency, ordered by currency code.</summary>
    public IReadOnlyList<CurrencyTotal> Totals { get; }

    /// <summary>True when every currency has debits equal to credits (the ledger invariant).</summary>
    public bool IsBalanced => Totals.All(t => t.IsBalanced);

    /// <summary>Gets the grand total for a currency.</summary>
    /// <param name="currency">Currency code.</param>
    /// <returns>The totals.</returns>
    /// <exception cref="ArgumentException">No account uses the currency.</exception>
    public CurrencyTotal TotalFor(string currency)
    {
        var code = Internal.CurrencyCode.Normalize(currency);
        return Totals.FirstOrDefault(t => t.Currency == code)
            ?? throw new ArgumentException($"No accounts use currency {code}.", nameof(currency));
    }
}
