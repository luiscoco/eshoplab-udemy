# Build a CQRS read model for order history

Project order events into a PostgreSQL table that directly serves the order history query.

Build from `step/36-04-rabbitmq-competing-consumers`. The finished checkpoint for this workshop is `step/37-01-cqrs-order-history`. The local exercise source is `/tests/architecture/OrderHistory.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Write submitted and paid events to the retained event fixture.
2. Project the events into one order summary row.
3. Query the row by shopper and compare its version and status.

## Run and verify

```powershell
node tests/architecture/run.cjs 37-01
```

The read query returns one Paid order with the current event version and shopper identity.

Check the projection query and keep the order write model authoritative for checkout.

## Recorded checkpoint

```text
Retained events through position 2; projected history rows: 1
Shopper student | order-history | Paid | version 2
Another shopper: no matching history row
PASS 37-01
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Build a CQRS read model for order history" in tests/architecture/OrderHistory.cs.

Goal

Project order events into a PostgreSQL table that directly serves the order history query.

1. Write submitted and paid events to the retained event fixture.
2. Project the events into one order summary row.
3. Query the row by shopper and compare its version and status.

Run `node tests/architecture/run.cjs 37-01` and report the changed files, the observed result, and the design trade-off. Verify that the read query returns one Paid order with the current event version and shopper identity. Keep the workshop dependencies isolated from the normal storefront.
