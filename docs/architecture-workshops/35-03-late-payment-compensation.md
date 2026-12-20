# Compensate a late payment without a second refund

Handle a late PaymentSucceeded event after cancellation with a deduplicated refund request.

Build from `step/35-02-durable-reservation-timeout`. The finished checkpoint for this workshop is `step/35-03-late-payment-compensation`. The local exercise source is `/tests/architecture/SagaCompensation.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Start with a cancelled checkout that receives a successful payment.
2. Record a refund intent keyed by the original payment ID.
3. Replay the event and verify one committed refund intent.

## Run and verify

```powershell
node tests/architecture/run.cjs 35-03
```

Two deliveries produce one durable refund intent, and the cancelled order stays cancelled.

Use the stable payment ID as the refund key even when envelope IDs are different.

## Recorded checkpoint

```text
Payment payment-101: first delivery inserts 1; replay inserts 0.
Persisted refund intents: 1 | checkout: Cancelled
PASS 35-03
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Compensate a late payment without a second refund" in tests/architecture/SagaCompensation.cs.

Goal

Handle a late PaymentSucceeded event after cancellation with a deduplicated refund request.

1. Start with a cancelled checkout that receives a successful payment.
2. Record a refund intent keyed by the original payment ID.
3. Replay the event and verify one committed refund intent.

Run `node tests/architecture/run.cjs 35-03` and report the changed files, the observed result, and the design trade-off. Verify that two deliveries produce one durable refund intent, and the cancelled order stays cancelled. Keep the workshop dependencies isolated from the normal storefront.
