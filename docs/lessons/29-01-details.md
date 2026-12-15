# Run the webhook destinations checkpoint

Use the [Catalog checkpoint setup](26-01-details.md). To reproduce the controlled failure in the walkthrough, set this environment variable before launching Aspire.

```powershell
$env:ReferenceDemo__FailSecondary = "true"
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

Sign in as `student` and open [Webhooks](http://localhost:5180/webhooks). Subscribe both receivers to **Order paid** and subscribe the primary receiver to **Order shipped**. Place a demo order and ship it from the operator account. The primary should show the signed events as delivered. With the controlled failure enabled, the secondary should show four attempts with HTTP 503 for the payment event.

Unset `ReferenceDemo__FailSecondary` and restart the AppHost to let both receivers accept callbacks. Register destinations from the provided list. Each subscription keeps its own history, and removing one leaves the others active.
