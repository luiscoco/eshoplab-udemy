# Run the order operations checkpoint

Follow the [Catalog checkpoint setup](26-01-details.md). Before you start Aspire, set a delay so there is time to demonstrate cancellation.

```powershell
$env:OrderWorkflow__GraceSeconds = "30"
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

In the [storefront](http://localhost:5180/products), sign in as `student` and add a product. Review the quoted basket, enter a demo shipping address, and submit. The timeline displays the submitted, validation, stock, and payment stages. Submit another order and use **Cancel order** before the deadline.

In a separate browser profile, sign in as `operator` and open [Order operations](http://localhost:5180/operator/orders). Select a paid order, mark it shipped, then refresh it as the shopper to see the final timeline entry.

`npm run test:recovery` exercises overdue validation and replay using Docker. `npm run test:browser:local` runs the full shopper and operator walkthrough after the manual instance is stopped.
