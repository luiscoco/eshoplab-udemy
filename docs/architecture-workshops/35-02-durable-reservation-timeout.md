# Expire a reservation with a durable timer

Persist a reservation deadline and recover expired work after a worker restarts.

Build from `step/35-01-saga-coordination`. The finished checkpoint for this workshop is `step/35-02-durable-reservation-timeout`. The local exercise source is `/tests/architecture/SagaTimeout.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Persist the expiry with the reservation.
2. Restart the worker after the due time.
3. Expire the due reservation with one conditional update.

## Run and verify

```powershell
node tests/architecture/run.cjs 35-02
```

The restarted worker expires the due reservation exactly once and leaves the future reservation active.

Inspect the stored UTC deadline and ensure the transition checks the current state.

## Recorded checkpoint

```text
Original worker connection closed; replacement opened Postgres.
Due reservations expired: first poll 1, next poll 0
Future reservation: Reserved
PASS 35-02
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Expire a reservation with a durable timer" in tests/architecture/SagaTimeout.cs.

Goal

Persist a reservation deadline and recover expired work after a worker restarts.

1. Persist the expiry with the reservation.
2. Restart the worker after the due time.
3. Expire the due reservation with one conditional update.

Run `node tests/architecture/run.cjs 35-02` and report the changed files, the observed result, and the design trade-off. Verify that the restarted worker expires the due reservation exactly once and leaves the future reservation active. Keep the workshop dependencies isolated from the normal storefront.
