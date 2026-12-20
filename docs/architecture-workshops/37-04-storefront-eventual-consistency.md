# Show eventual consistency in the storefront

Return an honest pending state immediately after checkout until the history projection catches up.

Build from `step/37-03-rebuild-order-projection`. The finished checkpoint for this workshop is `step/37-04-storefront-eventual-consistency`. The local exercise source is `/tests/architecture/ProjectionPending.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Record a checkout receipt with the required order version.
2. Read history while the projector is behind.
3. Apply the event and check the response advances to Paid.

## Run and verify

```powershell
node tests/architecture/run.cjs 37-04
```

A real local HTTP read returns 202 while projection is pending, then 200 with Paid after replay.

Check that the read receipt is scoped to the shopper and the UI has a bounded refresh policy.

## Recorded checkpoint

```text
Receipt asks for version 2; no duplicate checkout sent
Before projection: HTTP 202 Processing
After projection:  HTTP 200 Paid
PASS 37-04
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Show eventual consistency in the storefront" in tests/architecture/ProjectionPending.cs.

Goal

Return an honest pending state immediately after checkout until the history projection catches up.

1. Record a checkout receipt with the required order version.
2. Read history while the projector is behind.
3. Apply the event and check the response advances to Paid.

Run `node tests/architecture/run.cjs 37-04` and report the changed files, the observed result, and the design trade-off. Verify that a real local HTTP read returns 202 while projection is pending, then 200 with Paid after replay. Keep the workshop dependencies isolated from the normal storefront.
