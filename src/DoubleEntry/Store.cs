namespace DoubleEntry;

/// <summary>
/// Minimal append-only persistence seam used by <see cref="Ledger"/>.
/// </summary>
/// <remarks>
/// Implementations must preserve append order and reject duplicate entry ids and duplicate idempotency keys
/// with <see cref="DuplicateEntryException"/>. The v0.1 contract is synchronous and single-writer; durable and
/// concurrent stores arrive in v0.2 without changing this interface for existing callers.
/// </remarks>
public interface IJournalStore
{
    /// <summary>Appends an entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <exception cref="DuplicateEntryException">The id or idempotency key already exists.</exception>
    void Append(JournalEntry entry);

    /// <summary>Enumerates entries in append order.</summary>
    /// <returns>A snapshot of the entries.</returns>
    IEnumerable<JournalEntry> Enumerate();

    /// <summary>Finds an entry by id.</summary>
    /// <param name="entryId">Entry id.</param>
    /// <returns>The entry, or null.</returns>
    JournalEntry? Find(string entryId);

    /// <summary>Finds an entry by idempotency key.</summary>
    /// <param name="idempotencyKey">The key.</param>
    /// <returns>The entry, or null.</returns>
    JournalEntry? FindByIdempotencyKey(string idempotencyKey);
}

/// <summary>Heap-backed <see cref="IJournalStore"/>.</summary>
/// <remarks>
/// Single-writer only: it is not thread-safe across writers and does no locking. Durable and concurrent stores
/// arrive in v0.2.
/// </remarks>
public sealed class InMemoryJournalStore : IJournalStore
{
    private readonly List<JournalEntry> _entries = new();
    private readonly Dictionary<string, JournalEntry> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, JournalEntry> _byKey = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public void Append(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (_byId.ContainsKey(entry.EntryId))
        {
            throw new DuplicateEntryException(entry.EntryId);
        }

        if (entry.IdempotencyKey is not null && _byKey.ContainsKey(entry.IdempotencyKey))
        {
            throw new DuplicateEntryException(
                entry.EntryId, $"Idempotency key '{entry.IdempotencyKey}' already exists.");
        }

        _entries.Add(entry);
        _byId.Add(entry.EntryId, entry);
        if (entry.IdempotencyKey is not null)
        {
            _byKey.Add(entry.IdempotencyKey, entry);
        }
    }

    /// <inheritdoc />
    /// <remarks>Returns a copied snapshot, so each call is O(n); this is to be optimized in v0.2.</remarks>
    public IEnumerable<JournalEntry> Enumerate() => _entries.ToArray();

    /// <inheritdoc />
    public JournalEntry? Find(string entryId) => _byId.GetValueOrDefault(entryId);

    /// <inheritdoc />
    public JournalEntry? FindByIdempotencyKey(string idempotencyKey) => _byKey.GetValueOrDefault(idempotencyKey);
}
