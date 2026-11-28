namespace DoubleEntry;

/// <summary>Base type for every invariant violation raised by DoubleEntry.</summary>
public class DoubleEntryException : Exception
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">Description of the violation.</param>
    public DoubleEntryException(string message) : base(message)
    {
    }
}

/// <summary>Total debits differ from total credits in a journal entry.</summary>
public sealed class UnbalancedEntryException : DoubleEntryException
{
    /// <summary>Creates the exception with the offending totals.</summary>
    /// <param name="totalDebits">Sum of debit postings.</param>
    /// <param name="totalCredits">Sum of credit postings.</param>
    public UnbalancedEntryException(Money totalDebits, Money totalCredits)
        : base($"Entry is unbalanced: debits {totalDebits} but credits {totalCredits}.")
    {
        TotalDebits = totalDebits;
        TotalCredits = totalCredits;
    }

    /// <summary>Sum of debit postings.</summary>
    public Money TotalDebits { get; }

    /// <summary>Sum of credit postings.</summary>
    public Money TotalCredits { get; }
}

/// <summary>Two currencies were mixed where one was required.</summary>
public sealed class CurrencyMismatchException : DoubleEntryException
{
    /// <summary>Creates the exception with the expected and actual currency codes.</summary>
    /// <param name="expected">Currency that was required.</param>
    /// <param name="actual">Currency that was supplied.</param>
    public CurrencyMismatchException(string expected, string actual)
        : base($"Currency mismatch: expected {expected} but got {actual}.")
    {
        Expected = expected;
        Actual = actual;
    }

    /// <summary>Currency that was required.</summary>
    public string Expected { get; }

    /// <summary>Currency that was supplied.</summary>
    public string Actual { get; }
}

/// <summary>A referenced account is not in the chart of accounts.</summary>
public sealed class UnknownAccountException : DoubleEntryException
{
    /// <summary>Creates the exception for an account id.</summary>
    /// <param name="accountId">The unknown account id.</param>
    public UnknownAccountException(string accountId) : base($"Unknown account '{accountId}'.")
    {
        AccountId = accountId;
    }

    /// <summary>The unknown account id.</summary>
    public string AccountId { get; }
}

/// <summary>An account id is already registered in the chart.</summary>
public sealed class DuplicateAccountException : DoubleEntryException
{
    /// <summary>Creates the exception for an account id.</summary>
    /// <param name="accountId">The duplicated account id.</param>
    public DuplicateAccountException(string accountId) : base($"Account '{accountId}' is already registered.")
    {
        AccountId = accountId;
    }

    /// <summary>The duplicated account id.</summary>
    public string AccountId { get; }
}

/// <summary>An entry id (or an idempotency key at the store level) was already used.</summary>
public sealed class DuplicateEntryException : DoubleEntryException
{
    /// <summary>Creates the exception for an entry id.</summary>
    /// <param name="entryId">The duplicated entry id.</param>
    public DuplicateEntryException(string entryId) : this(entryId, $"Entry '{entryId}' already exists.")
    {
    }

    /// <summary>Creates the exception with a custom message.</summary>
    /// <param name="entryId">The offending entry id.</param>
    /// <param name="message">Description of the violation.</param>
    public DuplicateEntryException(string entryId, string message) : base(message)
    {
        EntryId = entryId;
    }

    /// <summary>The offending entry id.</summary>
    public string EntryId { get; }
}

/// <summary>An idempotency key was reused with different postings.</summary>
public sealed class IdempotencyConflictException : DoubleEntryException
{
    /// <summary>Creates the exception for a key.</summary>
    /// <param name="idempotencyKey">The reused key.</param>
    public IdempotencyConflictException(string idempotencyKey)
        : base($"Idempotency key '{idempotencyKey}' was already used with different postings.")
    {
        IdempotencyKey = idempotencyKey;
    }

    /// <summary>The reused key.</summary>
    public string IdempotencyKey { get; }
}

/// <summary>A journal entry id was not found.</summary>
public sealed class EntryNotFoundException : DoubleEntryException
{
    /// <summary>Creates the exception for an entry id.</summary>
    /// <param name="entryId">The missing entry id.</param>
    public EntryNotFoundException(string entryId) : base($"Entry '{entryId}' was not found.")
    {
        EntryId = entryId;
    }

    /// <summary>The missing entry id.</summary>
    public string EntryId { get; }
}

/// <summary>An entry already has a compensating reversal.</summary>
public sealed class AlreadyReversedException : DoubleEntryException
{
    /// <summary>Creates the exception for an entry id.</summary>
    /// <param name="entryId">The entry that was already reversed.</param>
    public AlreadyReversedException(string entryId) : base($"Entry '{entryId}' has already been reversed.")
    {
        EntryId = entryId;
    }

    /// <summary>The entry that was already reversed.</summary>
    public string EntryId { get; }
}

/// <summary>A reversal was dated earlier than the entry it compensates.</summary>
public sealed class BackdatedReversalException : DoubleEntryException
{
    /// <summary>Creates the exception with the original and attempted reversal dates.</summary>
    /// <param name="originalDate">Effective date of the original entry.</param>
    /// <param name="reversalDate">The rejected reversal date.</param>
    public BackdatedReversalException(DateTimeOffset originalDate, DateTimeOffset reversalDate)
        : base($"Reversal dated {reversalDate:o} is earlier than the original entry dated {originalDate:o}.")
    {
        OriginalDate = originalDate;
        ReversalDate = reversalDate;
    }

    /// <summary>Effective date of the original entry.</summary>
    public DateTimeOffset OriginalDate { get; }

    /// <summary>The rejected reversal date.</summary>
    public DateTimeOffset ReversalDate { get; }
}

/// <summary>A journal entry is structurally invalid,for example fewer than two postings.</summary>
public sealed class InvalidEntryException : DoubleEntryException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">Description of the violation.</param>
    public InvalidEntryException(string message) : base(message)
    {
    }
}

/// <summary>A posting is invalid, for example a zero or negative amount.</summary>
public sealed class InvalidPostingException : DoubleEntryException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">Description of the violation.</param>
    public InvalidPostingException(string message) : base(message)
    {
    }
}
