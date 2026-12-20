# Protect the storefront with a circuit breaker

Stop sending Catalog requests during an outage and verify a recovery probe restores service.

Build from `step/36-01-http-timeout-retry-budget`. The finished checkpoint for this workshop is `step/36-02-storefront-circuit-breaker`. The local exercise source is `/tests/architecture/CatalogBreaker.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Make the Catalog fixture return service unavailable.
2. Open the breaker after repeated failures and count suppressed calls.
3. Restore Catalog and let a probe close the circuit.

## Run and verify

```powershell
node tests/architecture/run.cjs 36-02
```

The open circuit skips the upstream request, then the recovery probe and the following request both succeed.

Check which failures the breaker observes and allow enough time for the configured probe window.

## Recorded checkpoint

```text
Outage: 2 upstream calls returned HTTP 503
Open circuit: 1 request skipped; upstream count stayed at 2
Recovery probe and next request: HTTP 200
PASS 36-02
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Protect the storefront with a circuit breaker" in tests/architecture/CatalogBreaker.cs.

Goal

Stop sending Catalog requests during an outage and verify a recovery probe restores service.

1. Make the Catalog fixture return service unavailable.
2. Open the breaker after repeated failures and count suppressed calls.
3. Restore Catalog and let a probe close the circuit.

Run `node tests/architecture/run.cjs 36-02` and report the changed files, the observed result, and the design trade-off. Verify that the open circuit skips the upstream request, then the recovery probe and the following request both succeed. Keep the workshop dependencies isolated from the normal storefront.
