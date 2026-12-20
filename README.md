# eShopLab · Build a .NET shop with Aspire and Blazor

Build a working online shop from an empty folder, then follow a checkout through inventory reservation, simulated payment, and order history. This is the public companion to the eShopLab Udemy course. Follow the build in small steps with Git checkpoints, copyable coding-agent prompts, and checks that show when each step works.

**[Watch the opening lessons][opening]** · [Build from scratch](#build-along-with-the-course) · [Run the finished shop](#run-the-finished-shop) · [Browse the checkpoints](#learning-path)

[![The running eShopLab storefront with its category links and Shop the catalog button](docs/screenshots/finished-shop/storefront.webp)](docs/screenshots/finished-shop/storefront.webp)

## What you’ll build

- **A responsive Blazor storefront** with a 14-product demo catalog, filters, product details, a basket, and order history.
- **A sign-in and checkout flow** with Keycloak, a versioned gRPC basket backed by Redis, and orders stored in PostgreSQL.
- **An event-driven order workflow** with a PostgreSQL outbox, RabbitMQ, stock reservation, and simulated payment. Trace the purchase in Aspire and test how checkout behaves when a request is repeated.
- **Optional extensions** for signed webhooks, a .NET MAUI client, and a local Azure Container Apps deployment model. Verify the shop with xUnit and Playwright.

The walkthroughs use **Windows and PowerShell**. Basic C# and Git will help you follow the code. The setup lessons walk you through the tools, and the course introduces Aspire and RabbitMQ as you add them to the application.

## Build along with the course

1. Watch [Welcome and Overview and eShop Application Architecture][opening]. The public preview includes captions, slides, and student notes.
2. Follow the [Windows setup guide](docs/toolchain.md) and open the [first checkpoint][start]. Each checkpoint README gives the commands for that stage and the result you should see.
3. In Udemy, download the student instructions from the matching lecture’s **Resources**. For an implementation exercise, copy the text between `BEGIN AGENT PROMPT` and `END AGENT PROMPT` into your coding agent. Review the diff, run the checks in the handout, and compare the result with the checkpoint. See the [checkout prompt and verification guide][checkout-prompt] for an example.

To start with the empty workspace, run this from a parent folder in PowerShell.

```powershell
git clone --branch step/00-start-here https://github.com/luiscoco/eshoplab-udemy.git
Set-Location eshoplab-udemy
git status --short --branch
```

If you get stuck, you can start a new local branch from the last checkpoint that worked. For example, to continue after the Catalog API checkpoint, run these commands from your clone with a clean working tree.

```powershell
git fetch origin
git switch -c my-catalog origin/step/06-catalog-api
```

## Run the finished shop

Install the pinned [.NET SDK and Aspire CLI](docs/toolchain.md), then start Docker Desktop in Linux container mode. These PowerShell commands clone the final visual checkpoint into a separate folder so you can keep your course exercise beside it.

```powershell
git clone --branch step/33-checkout-ui https://github.com/luiscoco/eshoplab-udemy.git eshoplab-demo
Set-Location eshoplab-demo
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__callbackKey = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Choose a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

1. In Aspire, wait for the storefront to start. Open the [storefront](http://localhost:5180/) and check that the [catalog](http://localhost:5180/products) reports 14 products.
2. Open **Account**, sign in as `student` with the local password you chose, and add a Canyon Mug to the basket.
3. Place a demo order using a fictional shipping address and `ES` as the country code. Open **Orders** to watch the payment result. The application simulates payment.

If startup fails, run `dotnet --version` from the clone to check SDK selection, `aspire --version` to check the CLI, and `docker info --format '{{.OSType}}'` to verify that Docker reports `linux`. If the storefront still fails to start, open the failing resource’s logs in Aspire. The [checkpoint walkthrough][checkout-run] covers checkout and order verification.

<details>
<summary>See screenshots from the running app</summary>

**Browse the 14-product catalog and apply a filter**

[![Blazor catalog with category and brand filters and the first page of the seeded products](docs/screenshots/finished-shop/catalog.webp)](docs/screenshots/finished-shop/catalog.webp)

**Review server-calculated totals at checkout**

[![Checkout with demo address fields and a server-quoted total for Canyon Mug](docs/screenshots/finished-shop/checkout.webp)](docs/screenshots/finished-shop/checkout.webp)

**Follow a demo order to shipment**

[![Order Shipped page with the Canyon Mug order and fulfillment timeline](docs/screenshots/finished-shop/order-shipped.webp)](docs/screenshots/finished-shop/order-shipped.webp)

</details>

## Tech stack in the finished checkpoint

| What you use | Version in the course |
|---|---|
| .NET SDK | **11.0.101**, with latest patch roll-forward in [`global.json`][sdk] |
| ASP.NET Core and Blazor | **11.0** shared framework with [Interactive Server rendering][blazor] |
| Aspire | **17.0.1** for the [AppHost packages][hosting] and [CLI and templates](docs/toolchain.md) |
| PostgreSQL, Redis, RabbitMQ, Keycloak | [AppHost container tags][containers] `18-alpine`, `8.10`, `4.4`, and `26.8.2` |
| Entity Framework Core and Npgsql provider | **11.0.1** and **11.0.0** in the [Catalog project][catalog-project] |
| Mobile and gateway | [.NET MAUI Controls **11.0.20**][maui], [YARP **2.3.0** and gRPC **2.83.0**][gateway] |
| Browser and unit tests | [Playwright **1.62.1**][browser-package] and [xUnit **2.9.3**][unit-project]. CI uses [Node.js **24**][ci]. |

## Learning path

Checkpoint codes identify Git branches. Use the code shown in your lecture or handout to find the corresponding starting point or completed work. Several lectures can share a checkpoint.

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

## Check your work

Run the checks listed in the README of the checkpoint you’re following. In the finished shop clone, run `dotnet test tests/Shop.Tests/Shop.Tests.csproj` for unit tests. To let the browser runner start its own instance, stop the manually running shop with Ctrl+C, leave Docker running, and use the following commands.

```powershell
npm ci
npx playwright install chromium
npm run test:browser:local
```

The browser check saves screenshots in `artifacts/`. If you ask for help in Udemy Q&A, include the lecture title, checkpoint, the command you ran, and the first relevant error. Use demo data and omit passwords or local secrets.

## How the local shop fits together

Aspire starts the projects and infrastructure for local development. The browser uses Blazor, Keycloak handles sign-in, and checkout uses the Catalog and Basket services. The Orders service records the order and an outbox message in PostgreSQL. RabbitMQ carries stock and payment messages between services. The Webhooks service can deliver order events to subscribed receivers. Follow the [architecture lesson][opening] for the full map and a card-by-card walkthrough.

eShopLab is an original teaching project. The course uses [Microsoft’s eShop repository](https://github.com/dotnet/eShop) as an architecture reference.

[opening]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/docs/course-opening/README.md
[start]: https://github.com/luiscoco/eshoplab-udemy/tree/step/00-start-here
[checkout-prompt]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/docs/lessons/33-01.md
[checkout-run]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/docs/lessons/33-01-details.md
[sdk]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/global.json
[blazor]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/src/Shop.Storefront/Program.cs
[hosting]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/src/Shop.AppHost/Shop.AppHost.csproj
[containers]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/src/Shop.AppHost/Program.cs
[catalog-project]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/src/Shop.Catalog/Shop.Catalog.csproj
[maui]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/src/Shop.Mobile/Shop.Mobile.csproj
[gateway]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/src/Shop.MobileGateway/Shop.MobileGateway.csproj
[browser-package]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/package.json
[unit-project]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/tests/Shop.Tests/Shop.Tests.csproj
[ci]: https://github.com/luiscoco/eshoplab-udemy/blob/step/33-checkout-ui/.github/workflows/course-ci.yml
