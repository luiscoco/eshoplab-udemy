# Handle a RabbitMQ backlog with competing consumers

Use two consumers and bounded prefetch to drain a queue while deduplicating business effects.

Build from `step/36-03-bulkhead-checkout-capacity`. The finished checkpoint for this workshop is `step/36-04-rabbitmq-competing-consumers`. The local exercise source is `/tests/architecture/RabbitBacklog.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Publish a fixed backlog with one duplicated business ID.
2. Attach two RabbitMQ consumers with bounded prefetch and manual acknowledgments.
3. Count deliveries, worker participation and unique effects.

## Run and verify

```powershell
node tests/architecture/run.cjs 36-04
```

Both consumers receive work, all twelve messages are acknowledged and eleven business effects are counted.

Use separate consumer channels and distinguish message delivery attempts from durable business effects.

## Recorded checkpoint

```text
Worker A: 6 deliveries | Worker B: 6 deliveries | prefetch: 2
Acknowledged: 12 | unique effects: 11 | ready queue: 0
PASS 36-04
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Handle a RabbitMQ backlog with competing consumers" in tests/architecture/RabbitBacklog.cs.

Goal

Use two consumers and bounded prefetch to drain a queue while deduplicating business effects.

1. Publish a fixed backlog with one duplicated business ID.
2. Attach two RabbitMQ consumers with bounded prefetch and manual acknowledgments.
3. Count deliveries, worker participation and unique effects.

Run `node tests/architecture/run.cjs 36-04` and report the changed files, the observed result, and the design trade-off. Verify that both consumers receive work, all twelve messages are acknowledged and eleven business effects are counted. Keep the workshop dependencies isolated from the normal storefront.
