# Add consumer-driven contract tests for Catalog

Test the Catalog response fields the storefront uses and reject a breaking provider candidate.

Build from `step/37-04-storefront-eventual-consistency`. The finished checkpoint for this workshop is `step/38-01-catalog-consumer-contract`. The local exercise source is `/tests/architecture/CatalogContract.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Write a consumer contract from the Product detail requirements.
2. Verify a compatible local provider response.
3. Apply a breaking candidate and observe the failed contract assertion.

## Run and verify

```powershell
node tests/architecture/run.cjs 38-01
```

The extra field is accepted. A candidate that renames price fails the storefront contract check.

Assert only the fields and types the consumer actually requires.

## Recorded checkpoint

```text
Current provider: PASS | additive provider: PASS
Breaking provider blocked: price must be a JSON number
PASS 38-01
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Add consumer-driven contract tests for Catalog" in tests/architecture/CatalogContract.cs.

Goal

Test the Catalog response fields the storefront uses and reject a breaking provider candidate.

1. Write a consumer contract from the Product detail requirements.
2. Verify a compatible local provider response.
3. Apply a breaking candidate and observe the failed contract assertion.

Run `node tests/architecture/run.cjs 38-01` and report the changed files, the observed result, and the design trade-off. Verify that the extra field is accepted. A candidate that renames price fails the storefront contract check. Keep the workshop dependencies isolated from the normal storefront.
