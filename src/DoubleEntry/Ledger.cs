using DoubleEntry.Internal;

namespace DoubleEntry;

/// <summary>
/// The append-only ledger aggregate: validates entries against a chart, posts them idempotently, reverses by
/// compensation and answers balance queries.
/// </summary>
/// <remarks>
/// v0.1 is single-writer and not thread-safe across writers; it performs no locking. Durable and concurrent
/// stores arrive in v0.2 behind <see cref="IJournalStore"/>. Queries scan the store, so they are O(entries).
/// Per-account and per-currency aggregates (<see cref="BalanceOf(string)"/>, <see cref="TrialBalance()"/>,
/// <see cref="Statement"/>) use checked arithmetic and throw <see cref="OverflowException"/> (fail-loud) if
/// cumulative totals exceed the <see cref="long"/> range.
/// </remarks>
public sealed class Ledger
{
    private readonly IJournalStore _store;

    /// <summary>Creates a ledger over a new <see cref="InMemoryJournalStore"/>.</summary>
    /// <param name="chart">The chart of accounts.</param>
    public Ledger(ChartOfAccounts chart) : this(chart, new InMemoryJournalStore())
    {
    }

    /// <summary>Creates a ledger over a supplied store.</summary>
    /// <param name="chart">The chart of accounts.</param>
    /// <param name="store">Persistence seam; may already contain entries.</param>
    /// <remarks>
    /// The chart must be a superset of the store: when the store is non-empty, every stored posting must reference
    /// an account in the chart whose currency matches. An empty store skips this check.
    /// </remarks>
    /// <exception cref="UnknownAccountException">A stored posting references an account absent from the chart.</exception>
    /// <exception cref="CurrencyMismatchException">A stored posting currency differs from its account currency.</exception>
    public Ledger(ChartOfAccounts chart, IJournalStore store)
    {
        Chart = chart ?? throw new ArgumentNullException(nameof(chart));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        foreach (var entry in _store.Enumerate())
        {
            EnsurePostable(entry);
        }
    }

    /// <summary>The chart of accounts.</summary>
    public ChartOfAccounts Chart { get; }

    /// <summary>The persistence seam.</summary>
    public IJournalStore Store => _store;

    /// <summary>All posted entries in append order.</summary>
    public IEnumerable<JournalEntry> Entries => _store.Enumerate();

    /// <summary>Posts an entry, or returns the existing entry when its idempotency key was already posted.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The posted entry, or the previously posted entry for a replayed key.</returns>
    /// <remarks>
    /// Idempotency conflict is detected by comparing postings only (account, direction, minor units and currency;
    /// order-independent). A replay with the same key and the same postings returns the stored entry and
    /// intentionally ignores the date, description and entry id of the replayed entry; nothing is appended.
    /// </remarks>
    /// <exception cref="IdempotencyConflictException">The key was used with different postings.</exception>
    /// <exception cref="DuplicateEntryException">The entry id already exists.</exception>
    /// <exception cref="UnknownAccountException">A posting references an unknown account.</exception>
    /// <exception cref="CurrencyMismatchException">A posting currency differs from its account currency.</exception>
    public JournalEntry Post(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.IdempotencyKey is not null && _store.FindByIdempotencyKey(entry.IdempotencyKey) is { } existing)
        {
            return existing.HasSamePostings(entry)
                ? existing
                : throw new IdempotencyConflictException(entry.IdempotencyKey);
        }

        if (_store.Find(entry.EntryId) is not null)
        {
            throw new DuplicateEntryException(entry.EntryId);
        }

        EnsurePostable(entry);
        _store.Append(entry);
        return entry;
    }

    private void EnsurePostable(JournalEntry entry)
    {
        foreach (var posting in entry.Postings)
        {
            var account = Chart.Get(posting.AccountId);
            if (!string.Equals(account.Currency, posting.Amount.Currency, StringComparison.Ordinal))
            {
                throw new CurrencyMismatchException(account.Currency, posting.Amount.Currency);
            }
        }
    }

    /// <summary>Posts a new compensating entry with every direction mirrored; the original is never touched.</summary>
    /// <param name="entryId">Entry to reverse.</param>
    /// <param name="reversalEntryId">Id for the new compensating entry.</param>
    /// <param name="date">Effective date of the reversal.</param>
    /// <param name="description">Optional description; defaults to "Reversal of {entryId}".</param>
    /// <param name="idempotencyKey">Optional key making repeated reversals safe.</param>
    /// <returns>The compensating entry.</returns>
    /// <remarks>
    /// The reversal date must be equal to or later than the original entry's date; an earlier date is rejected
    /// with <see cref="BackdatedReversalException"/>.
    /// </remarks>
    /// <exception cref="EntryNotFoundException">The entry does not exist.</exception>
    /// <exception cref="BackdatedReversalException">The date is earlier than the original entry's date.</exception>
    /// <exception cref="AlreadyReversedException">The entry already has a reversal.</exception>
    public JournalEntry Reverse(
        string entryId,
        string reversalEntryId,
        DateTimeOffset date,
        string? description = null,
        string? idempotencyKey = null)
    {
        var original = _store.Find(entryId) ?? throw new EntryNotFoundException(entryId);
        if (date < original.Date)
        {
            throw new BackdatedReversalException(original.Date, date);
        }

        var mirrored = original.Postings.Select(p => new Posting(
            p.AccountId,
            p.Direction == EntryDirection.Debit ? EntryDirection.Credit : EntryDirection.Debit,
            p.Amount));
        var reversal = new JournalEntry(
            reversalEntryId,
            date,
            description ?? Constants.ReversalDescriptionPrefix + entryId,
            mirrored,
            idempotencyKey,
            entryId);

        var replay = idempotencyKey is not null && _store.FindByIdempotencyKey(idempotencyKey) is not null;
        if (!replay && _store.Enumerate().Any(e => string.Equals(e.ReversesEntryId, entryId, StringComparison.Ordinal)))
        {
            throw new AlreadyReversedException(entryId);
        }

        return Post(reversal);
    }

    /// <summary>Current balance of an account, signed per its normal balance.</summary>
    /// <param name="accountId">Account id.</param>
    /// <returns>The balance in the account currency.</returns>
    /// <exception cref="UnknownAccountException">The account is unknown.</exception>
    public Money BalanceOf(string accountId) => BalanceCore(accountId, null);

    /// <summary>Balance including entries dated on or before a cutoff.</summary>
    /// <param name="accountId">Account id.</param>
    /// <param name="asOf">Inclusive cutoff.</param>
    /// <returns>The balance in the account currency.</returns>
    /// <exception cref="UnknownAccountException">The account is unknown.</exception>
    public Money BalanceOf(string accountId, DateTimeOffset asOf) => BalanceCore(accountId, asOf);

    /// <summary>Builds the trial balance over all entries.</summary>
    /// <returns>The trial balance.</returns>
    public TrialBalance TrialBalance() => TrialBalanceCore(null);

    /// <summary>Builds the trial balance over entries dated on or before a cutoff.</summary>
    /// <param name="asOf">Inclusive cutoff.</param>
    /// <returns>The trial balance.</returns>
    public TrialBalance TrialBalance(DateTimeOffset asOf) => TrialBalanceCore(asOf);

    /// <summary>Lists an account's postings ordered by entry date then posting sequence, with running balances.</summary>
    /// <param name="accountId">Account id.</param>
    /// <returns>Statement lines; empty when the account has no activity.</returns>
    /// <exception cref="UnknownAccountException">The account is unknown.</exception>
    public IReadOnlyList<StatementLine> Statement(string accountId)
    {
        var account = Chart.Get(accountId);
        var running = Money.Zero(account.Currency);
        var lines = new List<StatementLine>();
        foreach (var entry in _store.Enumerate().OrderBy(e => e.Date))
        {
            foreach (var posting in entry.Postings)
            {
                if (!string.Equals(posting.AccountId, accountId, StringComparison.Ordinal))
                {
                    continue;
                }

                running = Guard.Matches(account.NormalBalance, posting.Direction)
                    ? running + posting.Amount
                    : running - posting.Amount;
                lines.Add(new StatementLine(
                    entry.EntryId, entry.Date, entry.Description, posting.Direction, posting.Amount, running));
            }
        }

        return lines;
    }

    private Money BalanceCore(string accountId, DateTimeOffset? asOf)
    {
        var account = Chart.Get(accountId);
        var (debits, credits) = Sum(asOf).GetValueOrDefault(accountId, (Money.Zero(account.Currency), Money.Zero(account.Currency)));
        return Signed(account, debits, credits);
    }

    private TrialBalance TrialBalanceCore(DateTimeOffset? asOf)
    {
        var sums = Sum(asOf);
        var lines = new List<TrialBalanceLine>(Chart.Count);
        var totals = new SortedDictionary<string, (Money Debits, Money Credits)>(StringComparer.Ordinal);
        foreach (var account in Chart.Accounts)
        {
            var zero = Money.Zero(account.Currency);
            var (debits, credits) = sums.GetValueOrDefault(account.AccountId, (zero, zero));
            lines.Add(new TrialBalanceLine(
                account.AccountId, account.Name, account.NormalBalance, debits, credits, Signed(account, debits, credits)));
            var (totalDebits, totalCredits) = totals.GetValueOrDefault(account.Currency, (zero, zero));
            totals[account.Currency] = (totalDebits + debits, totalCredits + credits);
        }

        return new TrialBalance(
            lines,
            totals.Select(t => new CurrencyTotal(t.Key, t.Value.Debits, t.Value.Credits)).ToList());
    }

    private Dictionary<string, (Money Debits, Money Credits)> Sum(DateTimeOffset? asOf)
    {
        var sums = new Dictionary<string, (Money Debits, Money Credits)>(StringComparer.Ordinal);
        foreach (var entry in _store.Enumerate())
        {
            if (asOf is { } cutoff && entry.Date > cutoff)
            {
                continue;
            }

            foreach (var posting in entry.Postings)
            {
                var zero = Money.Zero(posting.Amount.Currency);
                var (debits, credits) = sums.GetValueOrDefault(posting.AccountId, (zero, zero));
                sums[posting.AccountId] = posting.Direction == EntryDirection.Debit
                    ? (debits + posting.Amount, credits)
                    : (debits, credits + posting.Amount);
            }
        }

        return sums;
    }

    private static Money Signed(Account account, Money debits, Money credits) =>
        account.NormalBalance == NormalBalance.Debit ? debits - credits : credits - debits;
}
