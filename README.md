# eShopLab

**Build a working .NET shop from an empty folder.** This is the public companion for the forthcoming eShopLab Udemy course. Work through the checkpoints in order, or run the finished shop locally and follow a checkout from the basket to a paid or cancelled order.

[Start at the empty workspace](https://github.com/luiscoco/eshoplab-udemy/tree/step/00-start-here) · [Browse the checkpoints](#learning-path) · [Run the finished shop](#run-the-finished-shop)

![The running eShopLab catalog with four original starter products](docs/screenshots/catalog.png)

## What you’ll build

- A Blazor storefront with real starter photos, URL-based filters, and responsive product pages.
- A Keycloak sign-in flow and a versioned gRPC basket backed by Redis.
- PostgreSQL order snapshots, idempotent checkout, and a RabbitMQ outbox that drives stock reservation and simulated payment.
- Signed local callbacks, browser smoke tests, and an Aspire trace for the checkout journey.

## Run the finished shop

Install [.NET SDK 11.0.101](https://dotnet.microsoft.com/en-us/download/dotnet/11.0), the course’s Aspire 17.0.1 CLI, and Docker Desktop in Linux container mode. See the [toolchain commands](docs/toolchain.md) for Windows. Run the following in PowerShell with Docker running.

```powershell
git clone https://github.com/luiscoco/eshoplab-udemy.git
cd eshoplab-udemy
$env:Parameters__callbackKey = [guid]::NewGuid().ToString('N')
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

Open the [storefront](http://localhost:5180/products), browse the four products, then open Account and sign in as `student` using the local password you chose. Add Canyon Mug and place an order with fictional shipping data. Use `ES` for the country code. The payment is simulated, and order history displays the final result.

![A paid Canyon Mug demo order in the storefront](docs/screenshots/order-paid.png)

## Learning path

Each branch has its own `README.md` with the run commands, expected result, and a browser or native preview where the checkpoint has a graphical output. Clone a checkpoint with `git clone --branch step/00-start-here https://github.com/luiscoco/eshoplab-udemy.git` or start your own work with `git switch -c my-catalog origin/step/06-catalog-api`.

| Checkpoint | What you build |
|---|---|
| [`00-start-here`](https://github.com/luiscoco/eshoplab-udemy/tree/step/00-start-here) | Start eShopLab from zero |
| [`01-toolchain`](https://github.com/luiscoco/eshoplab-udemy/tree/step/01-toolchain) | Verify the development machine |
| [`02-02-pin-the-sdk`](https://github.com/luiscoco/eshoplab-udemy/tree/step/02-02-pin-the-sdk) | Pin the SDK and create the solution |
| [`02-03-scaffold-storefront`](https://github.com/luiscoco/eshoplab-udemy/tree/step/02-03-scaffold-storefront) | Scaffold the .NET solution and Blazor storefront |
| [`02-04-run-with-aspire`](https://github.com/luiscoco/eshoplab-udemy/tree/step/02-04-run-with-aspire) | Run the storefront through Aspire |
| [`03-local-data-services`](https://github.com/luiscoco/eshoplab-udemy/tree/step/03-local-data-services) | Add PostgreSQL, Redis, and RabbitMQ |
| [`04-catalog-schema`](https://github.com/luiscoco/eshoplab-udemy/tree/step/04-catalog-schema) | Create the EF Core catalog schema |
| [`05-starter-catalog`](https://github.com/luiscoco/eshoplab-udemy/tree/step/05-starter-catalog) | Seed and validate the starter catalog |
| [`06-catalog-api`](https://github.com/luiscoco/eshoplab-udemy/tree/step/06-catalog-api) | Expose product listing, details, and photos |
| [`07-shopper-identity`](https://github.com/luiscoco/eshoplab-udemy/tree/step/07-shopper-identity) | Sign in with Keycloak and OpenID Connect |
| [`08-versioned-basket`](https://github.com/luiscoco/eshoplab-udemy/tree/step/08-versioned-basket) | Isolate shopper baskets in Redis |
| [`09-durable-orders`](https://github.com/luiscoco/eshoplab-udemy/tree/step/09-durable-orders) | Persist checkout and the outbox in one transaction |
| [`10-rabbitmq-outbox`](https://github.com/luiscoco/eshoplab-udemy/tree/step/10-rabbitmq-outbox) | Publish committed order events to RabbitMQ |
| [`11-stock-and-payment`](https://github.com/luiscoco/eshoplab-udemy/tree/step/11-stock-and-payment) | Reserve stock and simulate payment |
| [`12-public-storefront`](https://github.com/luiscoco/eshoplab-udemy/tree/step/12-public-storefront) | Browse the Blazor catalog |
| [`13-account-and-bag`](https://github.com/luiscoco/eshoplab-udemy/tree/step/13-account-and-bag) | Connect the account and versioned shopping bag |
| [`14-checkout-and-order-history`](https://github.com/luiscoco/eshoplab-udemy/tree/step/14-checkout-and-order-history) | Submit and follow a simulated order |
| [`15-signed-webhooks`](https://github.com/luiscoco/eshoplab-udemy/tree/step/15-signed-webhooks) | Deliver a signed order webhook |
| [`16-responsive-shop`](https://github.com/luiscoco/eshoplab-udemy/tree/step/16-responsive-shop) | Make the shop work on a phone |
| [`17-mobile-gateway`](https://github.com/luiscoco/eshoplab-udemy/tree/step/17-mobile-gateway) | Read catalog data from a Windows MAUI app |
| [`18-test-the-shop`](https://github.com/luiscoco/eshoplab-udemy/tree/step/18-test-the-shop) | Test the checkout rules and browser journey |
| [`19-trace-checkout`](https://github.com/luiscoco/eshoplab-udemy/tree/step/19-trace-checkout) | Trace a checkout through delivery and fulfillment |
| [`20-fixture-search`](https://github.com/luiscoco/eshoplab-udemy/tree/step/20-fixture-search) | Explore deterministic product search |
| [`21-azure-publish`](https://github.com/luiscoco/eshoplab-udemy/tree/step/21-azure-publish) | Review a local Azure Container Apps publish model |

## Architecture extension

Continue through these optional lessons after the core course. Each branch includes its run instructions and expected results.

| Checkpoint | Lesson |
|---|---|
| [22-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/22-checkout-recovery-ci) | Prove checkout survives replay |
| [23-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/23-order-lifecycle) | Model the order lifecycle |
| [24-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/24-service-owned-fulfillment) | Split fulfillment by service ownership |
| [25-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/25-webhook-subscriptions) | Manage and audit webhook subscriptions |

## eShop reference architecture lessons

Continue after checkpoint 25 with Catalog management, durable order validation, a native shopping client, webhook routing, and a full Azure Container Apps deployment model.

| Checkpoint | Lesson |
|---|---|
| [26-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/26-catalog-contracts) | Expand the Catalog API |
| [27-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/27-order-operations) | Finish the order operations |
| [28-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/28-mobile-shopping) | Take checkout to the mobile client |
| [29-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/29-webhook-destinations) | Deliver webhooks to multiple destinations |
| [30-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/30-full-azure-model) | Publish the full shop deployment model |

[Run the complete extension](https://github.com/luiscoco/eshoplab-udemy/tree/step/30-full-azure-model) from the final checkpoint.

[Architecture extension checks](https://github.com/luiscoco/eshoplab-udemy/actions/workflows/validate-architecture-extension.yml) runs the recovery and browser tests separately for every extension branch.

## Storefront and visual design

Continue after checkpoint 30 to build a photo-led storefront, improve product browsing, and carry the visual design through checkout and order history.

| Checkpoint | Lesson |
|---|---|
| [31-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/31-storefront-home) | Build the storefront landing page |
| [32-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/32-catalog-visuals) | Improve product browsing and imagery |
| [33-01](https://github.com/luiscoco/eshoplab-udemy/tree/step/33-checkout-ui) | Unify basket checkout and order screens |

[Run the redesigned storefront](https://github.com/luiscoco/eshoplab-udemy/tree/step/33-checkout-ui) from the final visual checkpoint.

## How the local shop fits together

```mermaid
flowchart LR
    Browser --> Storefront[Blazor Storefront]
    Storefront --> Keycloak
    Storefront --> Catalog
    Storefront --> Basket[gRPC Basket]
    Storefront --> Orders
    Catalog --> CatalogDb[(PostgreSQL Catalog)]
    Basket --> Redis
    Orders --> OrdersDb[(PostgreSQL Orders and outbox)]
    Orders --> RabbitMQ
    RabbitMQ --> Fulfillment[Local stock and payment worker]
    Fulfillment --> CatalogDb
    Fulfillment --> Redis
    RabbitMQ --> Callbacks[Signed callback worker]
    Callbacks --> Receiver[Local receiver]
```

AppHost coordinates the development projects and containers. The companion keeps stock reservation and simulated payment together in one local worker so students can follow the full workflow on one machine. The optional labs add a Windows MAUI client, deterministic fixture search, and a local Azure publish model for the read-only catalog gateway.

## Check your work

Use the branch-specific checks while learning. On `main`, run `dotnet test tests/Shop.Tests/Shop.Tests.csproj` for the checkout rules. The [browser checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/18-test-the-shop) explains how to test the running shop and save screenshots of both payment outcomes.

eShopLab is an original teaching project. The course uses [Microsoft’s eShop repository](https://github.com/dotnet/eShop) as an architecture reference.
