# LedgerPair · Order reconciliation

Turn two CSV exports into a review queue. LedgerPair compares order and payment references and keeps ambiguous records out of the matched set.

![Sample run with synthetic input](ledgerpair-report-white.png)

## Run locally

.NET 10 SDK. No external packages. The sample intentionally exits with code 1 because it contains exceptions.

```sh
dotnet build
dotnet run --no-build -- --test
dotnet run --no-build -- orders.csv payments.csv
```

## How it works

Both exports use the header `reference,currency,amount`. References are case sensitive. Use three uppercase letters for currency and a decimal point with up to two fractional digits for amounts. Negative values support credit records. Quoted CSV fields are accepted.

Duplicate references take precedence over missing records. The tool then checks currency before subtracting order amount from payment amount using decimal arithmetic. The JSON report includes record counts per side, differences where meaningful, and a sorted list of matched IDs.

The sample has ten distinct references. Five match. The others cover a duplicate, a missing payment, an unknown payment, a currency mismatch and a €10 shortfall. Exit codes are `0` for all matched, `1` for review and `2` for usage or input errors.

## Scope and next steps

Designed for one payment per order, with in-memory indexes. Split payments and configurable matching rules are planned.

Independent portfolio project in development. Built with AI assistance and synthetic examples. No client data or production credentials are included.
