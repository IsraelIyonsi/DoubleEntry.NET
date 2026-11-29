# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 0.2.0

### Added

- .NET 10 support: the package now multi-targets `net8.0` and `net10.0`. Existing .NET 8 consumers are unaffected.

## 0.1.0

### Added

- `Money`: minor-unit value type with a validated 3-letter currency, overflow-checked same-currency arithmetic and comparisons, `CurrencyMismatchException` on cross-currency use, exact `ToDecimal(decimalPlaces)`.
- `ChartOfAccounts` and `Account` with normal balance and per-account currency; duplicate and unknown account detection.
- `Posting` and `JournalEntry`: immutable, at least two postings, single currency, no zero or negative legs, debits equal credits.
- `Ledger`: append-only posting, idempotent posting by key with conflict detection, compensating `Reverse`, `BalanceOf` (current and as-of), `TrialBalance` with per-currency totals, `Statement` with running balance.
- `IJournalStore` persistence seam and `InMemoryJournalStore`. v0.1 is single-writer; durable and concurrent stores arrive in v0.2.
- Typed exceptions deriving from `DoubleEntryException`.
- Hardening: `Reverse` rejects a reversal dated before the original entry (`BackdatedReversalException`); account ids, entry ids and idempotency keys reject control characters and lengths over 128; `Ledger(chart, store)` reconciles a non-empty store against the chart at construction; idempotency conflict scope (postings only) documented and pinned by tests; `default(Money).ToString()` no longer emits a trailing space.
