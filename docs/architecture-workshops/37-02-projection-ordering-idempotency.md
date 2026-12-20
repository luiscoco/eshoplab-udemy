# Handle duplicate and out-of-order projection events

Apply monotonic snapshot events so a late message cannot move a paid order backward.

Build from `step/37-01-cqrs-order-history`. The finished checkpoint for this workshop is `step/37-02-projection-ordering-idempotency`. The local exercise source is `/tests/architecture/ProjectionOrdering.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Deliver Paid at version three.
2. Deliver the same event again and send an older Submitted snapshot.
3. Check the persisted row still shows Paid at version three.

## Run and verify

```powershell
node tests/architecture/run.cjs 37-02
```

The duplicate and stale snapshots affect zero rows. The order remains Paid at version three.

Verify the comparison uses the producer order version. Delta events need gap recovery before advancing.

## Recorded checkpoint

```text
Rows affected: Paid v3 = 1; duplicate v3 = 0; stale v1 = 0
Stored order summary: Paid, version 3
PASS 37-02
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Handle duplicate and out-of-order projection events" in tests/architecture/ProjectionOrdering.cs.

Goal

Apply monotonic snapshot events so a late message cannot move a paid order backward.

1. Deliver Paid at version three.
2. Deliver the same event again and send an older Submitted snapshot.
3. Check the persisted row still shows Paid at version three.

Run `node tests/architecture/run.cjs 37-02` and report the changed files, the observed result, and the design trade-off. Verify that the duplicate and stale snapshots affect zero rows. The order remains Paid at version three. Keep the workshop dependencies isolated from the normal storefront.
