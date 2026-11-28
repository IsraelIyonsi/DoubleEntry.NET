# DoubleEntry.NET

Double-entry bookkeeping and ledger primitives for .NET. A pure in-memory core that makes unbalanced books impossible to post: minor-unit money, a chart of accounts, immutable balanced journal entries, an append-only ledger with idempotent posting and compensating reversals, balances, trial balance, and running-balance statements. Zero external dependencies.

What it gives you:

- `Money`: `long` minor units plus a 3-letter currency, overflow-checked same-currency arithmetic, loud failure on cross-currency operations, no floating point
- `ChartOfAccounts` and `Account` with a normal balance (debit or credit) and a fixed currency per account
- `JournalEntry`: immutable, at least two postings, one currency, no zero or negative legs, total debits equal total credits, enforced at construction
- `Ledger`: append-only, no update, no delete. Idempotent `Post` by key, `Reverse` creates a new mirrored entry and never mutates the original
- Queries: `BalanceOf` (signed per normal balance, optionally as of a date), `TrialBalance` (per account and per currency, with the global invariant exposed as `IsBalanced`), `Statement` (ordered lines with running balance)
- Precise exceptions for every violation: `UnbalancedEntryException`, `CurrencyMismatchException`, `UnknownAccountException`, `DuplicateEntryException`, and more, all deriving from `DoubleEntryException`
- Culture-invariant and AOT compatible

## Install

```
dotnet add package DoubleEntry
```

## Quickstart

```csharp
using DoubleEntry;

// 1. Define a chart of accounts
var chart = new ChartOfAccounts();
chart.Add(new Account("cash", "Cash", NormalBalance.Debit, "USD"));
chart.Add(new Account("revenue", "Sales revenue", NormalBalance.Credit, "USD"));
chart.Add(new Account("receivable", "Accounts receivable", NormalBalance.Debit, "USD"));

var ledger = new Ledger(chart);

// 2. Post a balanced entry (amounts are minor units: 12_500 = USD 125.00)
var sale = new JournalEntry(
    entryId: "sale-1001",
    date: new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero),
    description: "Invoice 1001, part paid",
    postings: new[]
    {
        Posting.Debit("cash", new Money(5_000, "USD")),
        Posting.Debit("receivable", new Money(7_500, "USD")),
        Posting.Credit("revenue", new Money(12_500, "USD")),
    },
    idempotencyKey: "invoice-1001");

ledger.Post(sale);
ledger.Post(sale); // same key: returns the existing entry, nothing is double-posted

// 3. Read a balance
Money cash = ledger.BalanceOf("cash");          // 5000 USD
Money revenue = ledger.BalanceOf("revenue");    // 12500 USD (credit-normal, so positive)
Console.WriteLine(cash.ToDecimal(2));           // 50.00

// 4. Print a trial balance
var tb = ledger.TrialBalance();
foreach (var line in tb.Lines)
{
    Console.WriteLine($"{line.AccountId,-12} Dr {line.Debits,12} Cr {line.Credits,12}");
}
Console.WriteLine(tb.IsBalanced);               // True: total debits == total credits

// 5. Reverse an entry (posts a new compensating entry; the original is untouched)
ledger.Reverse("sale-1001", "sale-1001-rev", new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero));
Console.WriteLine(ledger.BalanceOf("revenue")); // 0 USD
```

A posting for an unknown account, a leg whose currency differs from its account, an unbalanced entry, or a zero amount throws a typed exception and posts nothing.

## Idempotency

Posting an entry whose `IdempotencyKey` was already posted returns the existing entry. If the same key arrives with different postings (accounts, directions, or amounts), `IdempotencyConflictException` is thrown, because that is a client bug, not a retry. The retry may carry a different `EntryId` or date; only the postings are compared.

## Pure core now, persistence in v0.2

v0.1 ships the domain model, its invariants, posting rules, and an in-memory store behind a minimal `IJournalStore` seam. It is single-writer and not thread-safe across writers, and queries scan the store. There is no database, async I/O, or locking in the core by design: durable and concurrent stores arrive in v0.2 behind the same interface, without breaking the public API.

## License

MIT. Copyright (c) 2026 Israel Iyonsi.
