# Submit and follow a simulated order

Keep a checkout key across form retries and follow the same order ID until it reaches its final state.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/13-account-and-bag) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/15-signed-webhooks)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Sign in through Account, add Canyon Mug, and choose **Checkout**. Use fictional shipping data with country `ES`. After placing the demo order, the details update from Submitted to Paid. Try the decline option with another order to see Cancelled.

![Submit and follow a simulated order running locally](docs/screenshots/order-paid.png)
