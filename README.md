# Isolate shopper baskets in Redis

Use an authenticated gRPC contract and compare the expected version in an atomic Redis operation.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/07-shopper-identity) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/09-durable-orders)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Aspire lists `basket` and `basket-cache`. Sign in through `/account` to verify the shopper session. The shopping bag browser controls arrive at checkpoint 13.

![Isolate shopper baskets in Redis running locally](docs/screenshots/keycloak-signin.png)

Review `contracts/basket/v1/basket.proto` and the Lua compare-and-set script.
