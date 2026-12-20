# Perform a rolling database change with expand and contract

Expand the product schema, keep old and new readers working, then retire the legacy column in a later stage.

Build from `step/38-02-rabbitmq-event-schema-evolution`. The finished checkpoint for this workshop is `step/38-03-expand-contract-postgres`. The local exercise source is `/tests/architecture/ExpandContract.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Add display_name alongside legacy name.
2. Backfill and verify overlapping old and new compatibility.
3. Switch the new reader, verify it, then drop the legacy column.

## Run and verify

```powershell
node tests/architecture/run.cjs 38-03
```

Both versions read the same name during overlap. The new reader still works after the legacy column is dropped.

Verify the backfill and retiring version first. Plan rollbacks before a destructive migration.

## Recorded checkpoint

```text
Before expand and initial backfill: Canyon Mug
During overlap after an old-app write: both readers see Canyon Mug XL
After contract: display_name = Canyon Mug XL
PASS 38-03
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Perform a rolling database change with expand and contract" in tests/architecture/ExpandContract.cs.

Goal

Expand the product schema, keep old and new readers working, then retire the legacy column in a later stage.

1. Add display_name alongside legacy name.
2. Backfill and verify overlapping old and new compatibility.
3. Switch the new reader, verify it, then drop the legacy column.

Run `node tests/architecture/run.cjs 38-03` and report the changed files, the observed result, and the design trade-off. Verify that both versions read the same name during overlap. The new reader still works after the legacy column is dropped. Keep the workshop dependencies isolated from the normal storefront.
