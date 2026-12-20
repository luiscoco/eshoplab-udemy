# Rebuild an order projection from retained events

Replay retained events into a shadow projection, compare it and switch after it catches up.

Build from `step/37-02-projection-ordering-idempotency`. The finished checkpoint for this workshop is `step/37-03-rebuild-order-projection`. The local exercise source is `/tests/architecture/ProjectionRebuild.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Build the shadow from a bounded replay watermark.
2. Append a new event and catch up to the final checkpoint.
3. Compare all result rows before switching the demo reader.

## Run and verify

```powershell
node tests/architecture/run.cjs 37-03
```

The shadow catches up to the late event and matches the live projection before the reader selects it.

Compare equivalent checkpoints. Use a short write pause or an atomic handoff protocol during a real cutover.

## Recorded checkpoint

```text
Shadow replay watermark: 2 | final watermark: 3
Compare before catch up: different | after catch up: equal
Shadow selected: Paid, version 3
PASS 37-03
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Rebuild an order projection from retained events" in tests/architecture/ProjectionRebuild.cs.

Goal

Replay retained events into a shadow projection, compare it and switch after it catches up.

1. Build the shadow from a bounded replay watermark.
2. Append a new event and catch up to the final checkpoint.
3. Compare all result rows before switching the demo reader.

Run `node tests/architecture/run.cjs 37-03` and report the changed files, the observed result, and the design trade-off. Verify that the shadow catches up to the late event and matches the live projection before the reader selects it. Keep the workshop dependencies isolated from the normal storefront.
