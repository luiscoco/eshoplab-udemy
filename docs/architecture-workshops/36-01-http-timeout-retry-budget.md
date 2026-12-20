# Set timeouts and retry budgets across services

Bound a slow Catalog read with a total deadline, a per-attempt limit and a single retry.

Build from `step/35-04-stuck-order-reconciliation`. The finished checkpoint for this workshop is `step/36-01-http-timeout-retry-budget`. The local exercise source is `/tests/architecture/HttpBudget.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Start a slow local Catalog HTTP endpoint.
2. Apply a per-attempt timeout and a maximum of one retry.
3. Verify elapsed time and request count under a shared deadline.

## Run and verify

```powershell
node tests/architecture/run.cjs 36-01
```

The slow read stops within the total budget. The upstream receives exactly two attempts.

Place the total budget outside the retry and keep write retries tied to business idempotency.

## Recorded checkpoint

```text
Catalog GET: 2 upstream attempts; one retry maximum
Outcome: timed out after 1427 ms (total budget 1400 ms)
PASS 36-01
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Set timeouts and retry budgets across services" in tests/architecture/HttpBudget.cs.

Goal

Bound a slow Catalog read with a total deadline, a per-attempt limit and a single retry.

1. Start a slow local Catalog HTTP endpoint.
2. Apply a per-attempt timeout and a maximum of one retry.
3. Verify elapsed time and request count under a shared deadline.

Run `node tests/architecture/run.cjs 36-01` and report the changed files, the observed result, and the design trade-off. Verify that the slow read stops within the total budget. The upstream receives exactly two attempts. Keep the workshop dependencies isolated from the normal storefront.
