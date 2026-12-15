# Model the order lifecycle

Give ordering explicit states and preserve the history behind each status.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/22-checkout-recovery-ci) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/24-service-owned-fulfillment)

## Run this checkpoint

With Docker running, execute the unit checks and the reproducible browser journey.

```powershell
dotnet test eShopLab.slnx
npm ci
npx playwright install chromium
npm run test:browser:local
```

To explore manually, use the [standard launch commands](https://github.com/luiscoco/eshoplab-udemy#run-the-finished-shop). Before running Aspire, set a short cancellation window if you want to exercise that part of the workflow.

```powershell
$env:OrderWorkflow__GraceSeconds = '15'
```

## Walk through the changes

1. Read `OrderLifecycle.cs` and map the order states from Submitted through validation, stock confirmation, payment, and shipment.
2. Follow `CheckoutStorage.Move`. It changes the order and records its timeline entry in one transaction. An existing order receives a baseline entry for its current status.
3. Place a paid checkout and inspect **Order timeline**. Use **Simulate shipment** to reach Shipped in the local development profile.
4. Place another order and use **Cancel order** while it is still Submitted. Once validation begins, the shopper can no longer cancel through this command.
5. Run `npm run test:recovery` to verify that the existing replay guarantees still hold.

## What to look for

The browser journey checks the paid and declined outcomes, shipment, the timeline, and cancellation during the configured grace period. Order details show the status history even after a refresh.

![Order fulfillment timeline in the local storefront](docs/screenshots/order-timeline.png)
