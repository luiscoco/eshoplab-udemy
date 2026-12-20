# Compare choreography and orchestration

Follow one checkout through two coordination designs and identify who owns workflow state.

Build from `step/33-checkout-ui`. The finished checkpoint for this workshop is `step/35-01-saga-coordination`. The local exercise source is `/tests/architecture/SagaCoordination.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Trace stock and payment events through the choreographed handlers.
2. Run the same sequence through an Orders coordinator.
3. Compare the message flow, owner and final state.

## Run and verify

```powershell
node tests/architecture/run.cjs 35-01
```

Both example flows reach Paid. The orchestrated flow records an explicit Orders workflow state.

Check that inventory stays with Catalog and payment execution stays with Payment.

## Recorded checkpoint

```text
Choreography: Catalog reserves > Payment charges > Orders marks Paid
Orders commands: ReserveStock > RequestPayment > CompleteOrder
Choreography: Paid | Coordinator: Paid
PASS 35-01
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Compare choreography and orchestration" in tests/architecture/SagaCoordination.cs.

Goal

Follow one checkout through two coordination designs and identify who owns workflow state.

1. Trace stock and payment events through the choreographed handlers.
2. Run the same sequence through an Orders coordinator.
3. Compare the message flow, owner and final state.

Run `node tests/architecture/run.cjs 35-01` and report the changed files, the observed result, and the design trade-off. Verify that both example flows reach Paid. The orchestrated flow records an explicit Orders workflow state. Keep the workshop dependencies isolated from the normal storefront.
