using DoubleEntry.Internal;

namespace DoubleEntry;

/// <summary>One leg of a journal entry.</summary>
public sealed record Posting
{
    /// <summary>Creates a posting.</summary>
    /// <param name="accountId">Target account id.</param>
    /// <param name="direction">Debit or credit.</param>
    /// <param name="amount">Strictly positive amount.</param>
    /// <exception cref="InvalidPostingException">The amount is zero or negative.</exception>
    public Posting(string accountId, EntryDirection direction, Money amount)
    {
        AccountId = Guard.RequireId(accountId);
        Direction = Guard.RequireDefined(direction);
        if (!amount.IsPositive)
        {
            throw new InvalidPostingException($"Posting to '{accountId}' must be positive but was {amount}.");
        }

        Amount = amount;
    }

    /// <summary>Target account id.</summary>
    public string AccountId { get; }

    /// <summary>Debit or credit.</summary>
    public EntryDirection Direction { get; }

    /// <summary>Strictly positive amount.</summary>
    public Money Amount { get; }

    /// <summary>Creates a debit posting.</summary>
    /// <param name="accountId">Target account id.</param>
    /// <param name="amount">Positive amount.</param>
    /// <returns>The posting.</returns>
    public static Posting Debit(string accountId, Money amount) => new(accountId, EntryDirection.Debit, amount);

    /// <summary>Creates a credit posting.</summary>
    /// <param name="accountId">Target account id.</param>
    /// <param name="amount">Positive amount.</param>
    /// <returns>The posting.</returns>
    public static Posting Credit(string accountId, Money amount) => new(accountId, EntryDirection.Credit, amount);
}

/// <summary>An immutable, balanced, single-currency transaction.</summary>
public sealed class JournalEntry
{
    private readonly Posting[] _postings;

    /// <summary>Creates an entry and enforces its structural invariants.</summary>
    /// <param name="entryId">Unique id; at most 128 characters, no control characters.</param>
    /// <param name="date">Effective date.</param>
    /// <param name="description">Free text.</param>
    /// <param name="postings">At least two postings, one currency, debits equal to credits.</param>
    /// <param name="idempotencyKey">Optional key making repeated posts safe.</param>
    /// <param name="reversesEntryId">Set on compensating entries created by <see cref="Ledger.Reverse"/>.</param>
    /// <exception cref="InvalidEntryException">Fewer than two postings.</exception>
    /// <exception cref="CurrencyMismatchException">Postings use more than one currency.</exception>
    /// <exception cref="UnbalancedEntryException">Debits differ from credits.</exception>
    /// <exception cref="OverflowException">A side total exceeds the long range.</exception>
    public JournalEntry(
        string entryId,
        DateTimeOffset date,
        string description,
        IEnumerable<Posting> postings,
        string? idempotencyKey = null,
        string? reversesEntryId = null)
    {
        EntryId = Guard.RequireId(entryId);
        Description = description ?? throw new ArgumentNullException(nameof(description));
        ArgumentNullException.ThrowIfNull(postings);
        if (idempotencyKey is not null)
        {
            Guard.RequireId(idempotencyKey);
        }

        if (reversesEntryId is not null)
        {
            Guard.RequireId(reversesEntryId);
        }

        _postings = postings.ToArray();
        foreach (var posting in _postings)
        {
            ArgumentNullException.ThrowIfNull(posting, nameof(postings));
        }

        if (_postings.Length < Constants.MinPostingsPerEntry)
        {
            throw new InvalidEntryException($"Entry '{entryId}' needs at least {Constants.MinPostingsPerEntry} postings.");
        }

        var currency = _postings[0].Amount.Currency;
        foreach (var posting in _postings)
        {
            if (!string.Equals(posting.Amount.Currency, currency, StringComparison.Ordinal))
            {
                throw new CurrencyMismatchException(currency, posting.Amount.Currency);
            }
        }

        var debits = Money.Zero(currency);
        var credits = Money.Zero(currency);
        foreach (var posting in _postings)
        {
            if (posting.Direction == EntryDirection.Debit)
            {
                debits += posting.Amount;
            }
            else
            {
                credits += posting.Amount;
            }
        }

        if (debits != credits)
        {
            throw new UnbalancedEntryException(debits, credits);
        }

        Date = date;
        IdempotencyKey = idempotencyKey;
        ReversesEntryId = reversesEntryId;
        Currency = currency;
        TotalDebits = debits;
        TotalCredits = credits;
    }

    /// <summary>Unique id.</summary>
    public string EntryId { get; }

    /// <summary>Effective date.</summary>
    public DateTimeOffset Date { get; }

    /// <summary>Free text.</summary>
    public string Description { get; }

    /// <summary>Optional idempotency key.</summary>
    public string? IdempotencyKey { get; }

    /// <summary>Id of the entry this one compensates, when it is a reversal.</summary>
    public string? ReversesEntryId { get; }

    /// <summary>The single currency of every posting.</summary>
    public string Currency { get; }

    /// <summary>Sum of debit postings.</summary>
    public Money TotalDebits { get; }

    /// <summary>Sum of credit postings; always equal to <see cref="TotalDebits"/>.</summary>
    public Money TotalCredits { get; }

    /// <summary>The postings in submission order.</summary>
    public IReadOnlyList<Posting> Postings => _postings;

    internal bool HasSamePostings(JournalEntry other) =>
        Canonical().SequenceEqual(other.Canonical());

    private IEnumerable<(string, EntryDirection, long, string)> Canonical() =>
        _postings
            .Select(p => (p.AccountId, p.Direction, p.Amount.MinorUnits, p.Amount.Currency))
            .OrderBy(t => t.AccountId, StringComparer.Ordinal)
            .ThenBy(t => t.Direction)
            .ThenBy(t => t.MinorUnits);
}
