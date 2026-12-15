# Deliver a signed order webhook

Enable an owner-scoped local subscription, sign the exact callback bytes, and reject tampered or repeated deliveries.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/14-checkout-and-order-history) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/16-responsive-shop)

## Run this checkpoint

```powershell
$env:Parameters__callbackKey = [guid]::NewGuid().ToString('N')
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Sign in, open **Orders**, and enable the local webhook. Place a paid demo order and open <http://localhost:5185>. The receiver displays the number of verified callbacks.

![Deliver a signed order webhook running locally](docs/screenshots/webhook-receiver.png)
