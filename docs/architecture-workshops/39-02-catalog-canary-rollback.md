# Canary the new Catalog implementation and roll it back

Route a small stable cohort to the replacement, compare the outcomes and revert on failure.

Build from `step/39-01-strangler-catalog-yarp`. The finished checkpoint for this workshop is `step/39-02-catalog-canary-rollback`. The local exercise source is `/tests/architecture/CatalogCanary.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Send a fixed cohort through the gateway at ten percent exposure.
2. Measure status and latency for each implementation.
3. Switch exposure to zero and confirm the candidate receives no new traffic.

## Run and verify

```powershell
node tests/architecture/run.cjs 39-02
```

Ten of one hundred requests reach the candidate. A failing cohort triggers rollback and the next sample goes entirely to legacy.

Check that the gateway controls cohort assignment and that rollback is observable from the routed requests.

## Recorded checkpoint

```text
Healthy routing: candidate 10/100 | legacy 90/100
Healthy means: candidate 3.7 ms | legacy 1.7 ms
Failing cohort: candidate errors 10 | legacy errors 0
Rollback sample: candidate 0 | legacy 100
PASS 39-02
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Canary the new Catalog implementation and roll it back" in tests/architecture/CatalogCanary.cs.

Goal

Route a small stable cohort to the replacement, compare the outcomes and revert on failure.

1. Send a fixed cohort through the gateway at ten percent exposure.
2. Measure status and latency for each implementation.
3. Switch exposure to zero and confirm the candidate receives no new traffic.

Run `node tests/architecture/run.cjs 39-02` and report the changed files, the observed result, and the design trade-off. Verify that ten of one hundred requests reach the candidate. A failing cohort triggers rollback and the next sample goes entirely to legacy. Keep the workshop dependencies isolated from the normal storefront.
