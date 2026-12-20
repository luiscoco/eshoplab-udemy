# Evolve a RabbitMQ event with mixed consumer versions

Deliver a compatible order.paid addition to running v1 and v2 consumers.

Build from `step/38-01-catalog-consumer-contract`. The finished checkpoint for this workshop is `step/38-02-rabbitmq-event-schema-evolution`. The local exercise source is `/tests/architecture/EventEvolution.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Bind a queue for each consumer version to the same event topic.
2. Publish old and new messages with an optional currency field.
3. Verify both versions handle both messages and the v2 consumer tolerates omission.

## Run and verify

```powershell
node tests/architecture/run.cjs 38-02
```

The v1 and v2 readers each consume two messages. The older message has no currency and the new one carries EUR.

Leave existing field meanings intact and verify that missing optional values are explicitly supported.

## Recorded checkpoint

```text
RabbitMQ order.paid: 2 messages delivered to each version
V1 reader: original identifiers and numeric amounts agree
V2 reader: old currency = absent; new currency = EUR
PASS 38-02
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Evolve a RabbitMQ event with mixed consumer versions" in tests/architecture/EventEvolution.cs.

Goal

Deliver a compatible order.paid addition to running v1 and v2 consumers.

1. Bind a queue for each consumer version to the same event topic.
2. Publish old and new messages with an optional currency field.
3. Verify both versions handle both messages and the v2 consumer tolerates omission.

Run `node tests/architecture/run.cjs 38-02` and report the changed files, the observed result, and the design trade-off. Verify that the v1 and v2 readers each consume two messages. The older message has no currency and the new one carries EUR. Keep the workshop dependencies isolated from the normal storefront.
