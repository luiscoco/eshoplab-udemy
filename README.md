# Trace a checkout through delivery and fulfillment

Use the order ID and trace context to find related activity and logs in Aspire.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/18-test-the-shop) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/20-fixture-search)

## Run this checkpoint

```powershell
$env:Parameters__callbackKey = [guid]::NewGuid().ToString('N')
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Place a demo order, keep its order ID, and open **Traces** in the Aspire dashboard. Look for `orders.fulfill`, `catalog.reserve_stock`, and `payment.simulate`. Orders logs carry the same order ID.

![Trace a checkout through delivery and fulfillment running locally](docs/screenshots/order-paid.png)
