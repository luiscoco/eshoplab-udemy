# Isolate checkout capacity with a bulkhead

Reserve capacity for checkout while browsing consumes its own concurrency slots.

Build from `step/36-02-storefront-circuit-breaker`. The finished checkpoint for this workshop is `step/36-03-bulkhead-checkout-capacity`. The local exercise source is `/tests/architecture/CheckoutBulkhead.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Set a bounded Catalog concurrency limit.
2. Occupy both browse slots and send another browse request.
3. Submit a checkout fixture request during the saturation.

## Run and verify

```powershell
node tests/architecture/run.cjs 36-03
```

Catalog rejects excess work while checkout succeeds and both browse slots are occupied.

Check that the Catalog and Checkout admission limits use different permit pools.

## Recorded checkpoint

```text
Catalog: both browse permits occupied
Extra browse: HTTP 429 | checkout: HTTP 200
PASS 36-03
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Isolate checkout capacity with a bulkhead" in tests/architecture/CheckoutBulkhead.cs.

Goal

Reserve capacity for checkout while browsing consumes its own concurrency slots.

1. Set a bounded Catalog concurrency limit.
2. Occupy both browse slots and send another browse request.
3. Submit a checkout fixture request during the saturation.

Run `node tests/architecture/run.cjs 36-03` and report the changed files, the observed result, and the design trade-off. Verify that catalog rejects excess work while checkout succeeds and both browse slots are occupied. Keep the workshop dependencies isolated from the normal storefront.
