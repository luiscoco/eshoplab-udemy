# Reconcile orders that get stuck

Open one review case when a payment outcome remains unknown past its deadline.

Build from `step/35-03-late-payment-compensation`. The finished checkpoint for this workshop is `step/35-04-stuck-order-reconciliation`. The local exercise source is `/tests/architecture/SagaReconciliation.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Seed an overdue order, a recent order and a completed order.
2. Create a review case for overdue pending payment.
3. Rerun the sweep and check the case is deduplicated.

## Run and verify

```powershell
node tests/architecture/run.cjs 35-04
```

One overdue order receives one review case. Recent and completed orders stay out of the review queue.

Check the review cutoff and the unique key before deciding a repeated case is required.

## Recorded checkpoint

```text
First sweep: 1 case | second sweep: 0 cases
Review: order-overdue | state: PendingPayment | reason: outcome unknown
Recent and completed orders: no case
PASS 35-04
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Reconcile orders that get stuck" in tests/architecture/SagaReconciliation.cs.

Goal

Open one review case when a payment outcome remains unknown past its deadline.

1. Seed an overdue order, a recent order and a completed order.
2. Create a review case for overdue pending payment.
3. Rerun the sweep and check the case is deduplicated.

Run `node tests/architecture/run.cjs 35-04` and report the changed files, the observed result, and the design trade-off. Verify that one overdue order receives one review case. Recent and completed orders stay out of the review queue. Keep the workshop dependencies isolated from the normal storefront.
