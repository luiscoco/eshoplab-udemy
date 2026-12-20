# Production microservices workshops

Each checkpoint adds one executable workshop to eShopLab. Start at the first branch and follow the workshops in order.

| Workshop | Finished branch | Local run |
|---|---|---|
| [Compare choreography and orchestration](35-01-saga-coordination.md) | `step/35-01-saga-coordination` | `node tests/architecture/run.cjs 35-01` |
| [Expire a reservation with a durable timer](35-02-durable-reservation-timeout.md) | `step/35-02-durable-reservation-timeout` | `node tests/architecture/run.cjs 35-02` |
| [Compensate a late payment without a second refund](35-03-late-payment-compensation.md) | `step/35-03-late-payment-compensation` | `node tests/architecture/run.cjs 35-03` |
| [Reconcile orders that get stuck](35-04-stuck-order-reconciliation.md) | `step/35-04-stuck-order-reconciliation` | `node tests/architecture/run.cjs 35-04` |
| [Set timeouts and retry budgets across services](36-01-http-timeout-retry-budget.md) | `step/36-01-http-timeout-retry-budget` | `node tests/architecture/run.cjs 36-01` |
| [Protect the storefront with a circuit breaker](36-02-storefront-circuit-breaker.md) | `step/36-02-storefront-circuit-breaker` | `node tests/architecture/run.cjs 36-02` |
| [Isolate checkout capacity with a bulkhead](36-03-bulkhead-checkout-capacity.md) | `step/36-03-bulkhead-checkout-capacity` | `node tests/architecture/run.cjs 36-03` |
| [Handle a RabbitMQ backlog with competing consumers](36-04-rabbitmq-competing-consumers.md) | `step/36-04-rabbitmq-competing-consumers` | `node tests/architecture/run.cjs 36-04` |
| [Build a CQRS read model for order history](37-01-cqrs-order-history.md) | `step/37-01-cqrs-order-history` | `node tests/architecture/run.cjs 37-01` |
| [Handle duplicate and out-of-order projection events](37-02-projection-ordering-idempotency.md) | `step/37-02-projection-ordering-idempotency` | `node tests/architecture/run.cjs 37-02` |
| [Rebuild an order projection from retained events](37-03-rebuild-order-projection.md) | `step/37-03-rebuild-order-projection` | `node tests/architecture/run.cjs 37-03` |
| [Show eventual consistency in the storefront](37-04-storefront-eventual-consistency.md) | `step/37-04-storefront-eventual-consistency` | `node tests/architecture/run.cjs 37-04` |
| [Add consumer-driven contract tests for Catalog](38-01-catalog-consumer-contract.md) | `step/38-01-catalog-consumer-contract` | `node tests/architecture/run.cjs 38-01` |
| [Evolve a RabbitMQ event with mixed consumer versions](38-02-rabbitmq-event-schema-evolution.md) | `step/38-02-rabbitmq-event-schema-evolution` | `node tests/architecture/run.cjs 38-02` |
| [Perform a rolling database change with expand and contract](38-03-expand-contract-postgres.md) | `step/38-03-expand-contract-postgres` | `node tests/architecture/run.cjs 38-03` |
| [Replace a Catalog endpoint with Strangler Fig](39-01-strangler-catalog-yarp.md) | `step/39-01-strangler-catalog-yarp` | `node tests/architecture/run.cjs 39-01` |
| [Canary the new Catalog implementation and roll it back](39-02-catalog-canary-rollback.md) | `step/39-02-catalog-canary-rollback` | `node tests/architecture/run.cjs 39-02` |
| [Run a production-readiness incident exercise](39-03-production-readiness-capstone.md) | `step/39-03-production-readiness-capstone` | `node tests/architecture/run.cjs 39-03` |
