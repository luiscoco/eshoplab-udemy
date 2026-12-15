# Split fulfillment by service ownership

Orders keeps the order state machine, while Catalog owns inventory, Payment simulates authorization, and Basket owns Redis updates. They exchange messages through RabbitMQ.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/23-order-lifecycle) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/25-webhook-subscriptions)

## Run this checkpoint

Start Docker and use the course's pinned .NET and Aspire versions. From this branch, run the focused recovery exercise and the browser journey.

```powershell
dotnet test eShopLab.slnx
npm ci
npm run test:recovery
npx playwright install chromium
npm run test:browser:local
```

To explore the application manually, use the [standard launch commands](https://github.com/luiscoco/eshoplab-udemy#run-the-finished-shop). Open the Aspire dashboard and find **catalog**, **orders**, **payment-processor**, and **basket**.

## Follow one checkout

1. Orders records the order and publishes a request for stock. Read `OrderWorkflow.cs` and follow the state and outbox write in the same transaction.
2. Catalog holds inventory in its own database and replies with the result. Inspect the reservation ledger and the rule that rolls back a partially applied hold.
3. Payment responds with a deterministic simulated result. Orders moves to Paid or Cancelled and tells Catalog to commit or release the hold.
4. Basket reads the paid event and clears Redis only if the purchased version still matches. Orders has no direct Redis or Catalog database connection.
5. The recovery exercise pre-seeds a stock hold and then replays recorded messages. Check that the duplicate cannot reserve stock again or clear a newer basket. It also checks that a decline releases the held stock.

## What to look for

A paid order still appears in the storefront timeline. A decline leaves the basket intact and restores the reserved units. Inspect the confirmed messages and their order IDs to follow the same order between services.

![A shipped order after service-owned fulfillment](docs/screenshots/service-owned-checkout.png)
