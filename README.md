# Manage and audit webhook subscriptions

Move webhook subscriptions and delivery records into their own API and database. Orders emits a paid event and can complete independently of callbacks.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/24-service-owned-fulfillment)

## Run this checkpoint

Start Docker, then run the checks from this branch.

```powershell
dotnet test eShopLab.slnx
npm ci
npm run test:recovery
npx playwright install chromium
npm run test:browser:local
```

For manual exploration, use the [standard launch commands](https://github.com/luiscoco/eshoplab-udemy#run-the-finished-shop). Sign in as `student`. From **Orders**, open **Manage webhooks**.

## Walk through the lesson

1. Select **Register local receiver**. The API checks the callback receiver configured by Aspire and saves the subscription for the signed-in shopper.
2. Place a paid checkout. Return to the subscriptions page and refresh the delivery history. The entry correlates the order, signed callback, HTTP response, and attempt count.
3. Open the [callback receiver](http://localhost:5185/) to see its verified receipts. The receiver checks the body signature and the timestamp and records each event once.
4. Remove the subscription and verify that the registration button returns. Future orders can still complete, and the inactive subscription is excluded from delivery.
5. Inspect `src/Shop.Webhooks`. The course uses a verified, fixed local callback destination and keeps its signing secret in the AppHost’s local configuration.

## What to look for

A signed callback produces a **Delivered** row with its order ID, HTTP status, and attempt count. A removed subscription can be re-registered. Previous delivery records remain in the service database.

![Delivered webhook in the running storefront](docs/screenshots/webhook-management.png)
