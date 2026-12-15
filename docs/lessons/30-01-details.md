# Generate the full Azure deployment

The full AppHost is separate from the [read-only Azure preview](../../infra/Shop.AzurePreview). Use the pinned [toolchain](../toolchain.md), then generate the infrastructure from the repository root.

```powershell
aspire publish --apphost infra/Shop.AzureFull/Shop.AzureFull.csproj --output-path artifacts/azure-full --non-interactive
node tests/azure/check-publish.cjs artifacts/azure-full
```

Inspect the generated Container Apps for the storefront, identity, mobile gateway, catalog, basket, orders, payment, webhook worker, and two demo receivers. The storefront, identity, and mobile gateway are public. The other services are reachable inside the Container Apps environment. The Basket ingress uses HTTP/2 for gRPC.

| Parameter | Value to provide when deploying |
|---|---|
| `identityOrigin`, `storefrontOrigin` | HTTPS origins with DNS configured for identity and storefront ingress. Use no trailing slash. |
| `catalogConnection`, `ordersConnection`, `webhooksConnection` | Separate PostgreSQL database connection strings with TLS. |
| `identityJdbc`, `identityDbUser`, `identityDbPassword` | A dedicated Keycloak database, JDBC URL with TLS, and database credentials. |
| `redisConnection`, `rabbitConnection` | A TLS Redis connection string and an AMQPS RabbitMQ URI with quorum queue support. |
| `storefrontSecret`, `shopperPassword`, `operatorPassword`, `callbackKey` | Unique secrets for this demo environment. |

Use the local AppHost for the complete Docker-based smoke test. Deployment requires an Azure subscription, working DNS, reachable managed dependencies, and a private way to supply the parameters. After deployment, open the storefront, sign in, create and review an order, and check signed delivery on the Webhooks page. The webhook service keeps delivery history in PostgreSQL. The two example receivers use local SQLite and may lose their receipt lists on replacement.
