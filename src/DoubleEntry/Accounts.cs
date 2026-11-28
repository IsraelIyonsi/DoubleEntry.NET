using System.Diagnostics.CodeAnalysis;
using DoubleEntry.Internal;

namespace DoubleEntry;

/// <summary>The side of an account that increases its balance.</summary>
public enum NormalBalance
{
    /// <summary>Debits increase the balance (assets, expenses).</summary>
    Debit,

    /// <summary>Credits increase the balance (liabilities, equity, revenue).</summary>
    Credit,
}

/// <summary>Which side of the ledger a posting hits.</summary>
public enum EntryDirection
{
    /// <summary>Left side.</summary>
    Debit,

    /// <summary>Right side.</summary>
    Credit,
}

/// <summary>A ledger account.</summary>
public sealed record Account
{
    /// <summary>Creates an account.</summary>
    /// <param name="accountId">Unique, case-sensitive id.</param>
    /// <param name="name">Display name.</param>
    /// <param name="normalBalance">Side that increases the balance.</param>
    /// <param name="currency">Three-letter currency code; every posting to the account must match it.</param>
    public Account(string accountId, string name, NormalBalance normalBalance, string currency)
    {
        AccountId = Guard.RequireId(accountId);
        Name = Guard.RequireText(name);
        NormalBalance = Guard.RequireDefined(normalBalance);
        Currency = CurrencyCode.Normalize(currency);
    }

    /// <summary>Unique, case-sensitive id.</summary>
    public string AccountId { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Side that increases the balance.</summary>
    public NormalBalance NormalBalance { get; }

    /// <summary>Uppercase currency code.</summary>
    public string Currency { get; }
}

/// <summary>Registry of accounts. Not thread-safe.</summary>
public sealed class ChartOfAccounts
{
    private readonly List<Account> _ordered = new();
    private readonly Dictionary<string, Account> _byId = new(StringComparer.Ordinal);

    /// <summary>Accounts in registration order.</summary>
    public IReadOnlyList<Account> Accounts => _ordered;

    /// <summary>Number of registered accounts.</summary>
    public int Count => _ordered.Count;

    /// <summary>Registers an account.</summary>
    /// <param name="account">The account.</param>
    /// <exception cref="DuplicateAccountException">The id is already registered.</exception>
    public void Add(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (!_byId.TryAdd(account.AccountId, account))
        {
            throw new DuplicateAccountException(account.AccountId);
        }

        _ordered.Add(account);
    }

    /// <summary>Tests whether an id is registered.</summary>
    /// <param name="accountId">Account id.</param>
    /// <returns>True when registered.</returns>
    public bool Contains(string accountId) => _byId.ContainsKey(accountId);

    /// <summary>Looks up an account.</summary>
    /// <param name="accountId">Account id.</param>
    /// <param name="account">The account when found.</param>
    /// <returns>True when found.</returns>
    public bool TryGet(string accountId, [NotNullWhen(true)] out Account? account) =>
        _byId.TryGetValue(accountId, out account);

    /// <summary>Gets an account or throws.</summary>
    /// <param name="accountId">Account id.</param>
    /// <returns>The account.</returns>
    /// <exception cref="UnknownAccountException">The id is not registered.</exception>
    public Account Get(string accountId) =>
        _byId.TryGetValue(accountId, out var account) ? account : throw new UnknownAccountException(accountId);
}
