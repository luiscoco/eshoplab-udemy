# Reserve stock and simulate payment

Consume the confirmed event, reserve available stock, and finalize each order once.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/10-rabbitmq-outbox) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/12-public-storefront)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

The `orders` process starts the local fulfillment worker. Approved simulated payments reach `Paid`; a decline releases the stock reservation. A successful order clears its purchased basket version.

![Reserve stock and simulate payment running locally](docs/screenshots/keycloak-signin.png)

The course companion runs the stock and payment exercise in one worker. Checkpoint 14 joins the worker results to the storefront.
