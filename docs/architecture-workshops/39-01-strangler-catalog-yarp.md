# Replace a Catalog endpoint with Strangler Fig

Move product details through YARP to a new implementation while the listing route stays on Catalog.

Build from `step/38-03-expand-contract-postgres`. The finished checkpoint for this workshop is `step/39-01-strangler-catalog-yarp`. The local exercise source is `/tests/architecture/CatalogStrangler.cs`. Use the course .NET SDK, Node.js and PowerShell. Docker Desktop is needed for lessons that start PostgreSQL or RabbitMQ.

## Implement

1. Run legacy and replacement Catalog HTTP fixtures.
2. Proxy the detail route to the replacement service.
3. Compare both routes and verify the external product response.

## Run and verify

```powershell
node tests/architecture/run.cjs 39-01
```

YARP routes product details to the replacement. The list still reaches the legacy service.

Check route precedence and test both routes before pointing clients at the gateway.

## Recorded checkpoint

```text
GET /catalog/items -> legacy, HTTP 200
GET /catalog/items/canyon-mug -> replacement, HTTP 200
Same external product contract: Canyon Mug, 14.90 EUR
PASS 39-01
```

## Copyable coding-agent prompt

Implement the eShopLab workshop "Replace a Catalog endpoint with Strangler Fig" in tests/architecture/CatalogStrangler.cs.

Goal

Move product details through YARP to a new implementation while the listing route stays on Catalog.

1. Run legacy and replacement Catalog HTTP fixtures.
2. Proxy the detail route to the replacement service.
3. Compare both routes and verify the external product response.

Run `node tests/architecture/run.cjs 39-01` and report the changed files, the observed result, and the design trade-off. Verify that yARP routes product details to the replacement. The list still reaches the legacy service. Keep the workshop dependencies isolated from the normal storefront.
