# Prove checkout survives replay

In this lesson you will run the same checks from a terminal and a pull request. The recovery exercise restarts the fulfillment path after a committed stock hold and then replays the original RabbitMQ event.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/21-azure-publish) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/23-order-lifecycle)

## Run this checkpoint

Start Docker, then run these commands from this branch. See the [toolchain guide](docs/toolchain.md) for .NET, Aspire and Node.js setup.

```powershell
dotnet test eShopLab.slnx
npm ci
npm run test:recovery
npx playwright install chromium
npm run test:browser:local
```

The recovery runner creates an isolated Compose project and removes its containers and volumes when finished. The browser runner starts its own Aspire AppHost and writes screenshots and a startup log under `artifacts/`.

## Follow the recovery path

1. Open `tests/recovery/Program.cs`. Follow the repeated checkout key and verify that it produces one order and one outbox event.
2. Follow the fixture stock hold. Inventory starts at five units. The exercise commits a hold of two units and disposes that inventory component before changing the order.
3. Start the new worker instances. The original delivery moves the order to Paid and leaves three units in stock.
4. Replay the same outbox event after the shopper has changed the basket. The delivery must leave the new basket version and inventory intact.
5. Review `.github/workflows/course-ci.yml`. Match its build, recovery, and browser steps to the local commands.

## What to look for

The recovery command prints four checkpoints for the repeated key, persisted hold, resumed fulfillment, and replay. The browser run reports Paid and Cancelled orders in order history.

![Paid order from the eShopLab storefront](docs/screenshots/order-paid.png)
