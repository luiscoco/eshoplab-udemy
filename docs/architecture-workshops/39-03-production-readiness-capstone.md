# Run a production-readiness incident exercise

Use traces and durable evidence to choose rollback, retry, compensation, or operator review.

Build from `step/39-02-catalog-canary-rollback`. The finished checkpoint for this workshop is `step/39-03-production-readiness-capstone`. The local exercise source is `/tests/architecture/ProductionReadiness.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Collect evidence from a failing canary, a transient delivery, and two payment cases.
2. Record a decision and explain which evidence supports it.
3. Verify rollback, a bounded retry, one refund intent and one review case.

## Run and verify

```powershell
node tests/architecture/run.cjs 39-03
```

The incident checklist verifies all four decisions against gateway, queue and PostgreSQL evidence.

Explain what evidence would change the decision before invoking any compensating action.

## Recorded checkpoint

```text
Incident trace: 9f4828a753c857051ec9ecafb1b0aa4c
Rollback: 10 candidate errors > all 100 requests served by legacy
Retry: one requeued RabbitMQ delivery, then acknowledged
Compensate: 1 confirmed late-payment refund intent; duplicate 0
Escalate: 1 case for unknown-demo, payment outcome unknown
PASS 39-03
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Run a production-readiness incident exercise" in tests/architecture/ProductionReadiness.cs.

Goal

Use traces and durable evidence to choose rollback, retry, compensation, or operator review.

1. Collect evidence from a failing canary, a transient delivery, and two payment cases.
2. Record a decision and explain which evidence supports it.
3. Verify rollback, a bounded retry, one refund intent and one review case.

Run `node tests/architecture/run.cjs 39-03` and report the changed files, the observed result, and the design trade-off. Verify that the incident checklist verifies all four decisions against gateway, queue and PostgreSQL evidence. Keep the workshop dependencies isolated from the normal storefront.
