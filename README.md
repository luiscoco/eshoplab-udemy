# Connect the account and versioned shopping bag

Use the signed-in shopper’s access token when adding and replacing Redis basket items.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/12-public-storefront) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/14-checkout-and-order-history)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Sign in through Account, open the catalog, select Canyon Mug, and choose **Add to bag**. The basket shows the mug and its current catalog price. Change or remove the quantity from the basket.

![Connect the account and versioned shopping bag running locally](docs/screenshots/basket.png)
